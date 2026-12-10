using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Presentation
{
    public enum BattleCommandPhase
    {
        PartyOverview = 0, // Default clean 4-card bottom view
        ActionSelect = 1,  // On-demand bottom action deck (Skills / Guard / Bag / Flee / Cancel)
        TargetPick = 2     // Skill chosen -> click 3D enemy/ally or confirm strip
    }

    /// <summary>
    /// Seamless Exploration <-> True CTB Turn-Based Battle orchestrator inside DungeonFloor01.
    /// Owns the persistent PartyInventoryModel (shared Roster, Lead Hero & Bag across Exploration and Battle),
    /// swoops FixedOriginPixelCamera into wide diagonal 3/4 battle framing, and drives 3-phase on-demand commands.
    /// </summary>
    public class BattleFlowController : MonoBehaviour
    {
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private DungeonScenePresenter dungeonPresenter;
        [SerializeField] private BattleStagePresenter stagePresenter;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;
        [SerializeField] private Transform explorationHeroTransform;

        private PartyInventoryModel _partyInventory;
        private BattleEngine _engine;
        private bool _inBattle;
        private float _actionPauseTimer;
        private const float AutoAttackInterval = 0.42f;
        private float _autoAttackTimer;
        private BattleCommandPhase _commandPhase = BattleCommandPhase.PartyOverview;
        private BattleSkillData _selectedSkill;
        private BattleSlotCoord _selectedTargetSlot;
        private string _latestBattleLog = string.Empty;
        private string _activeWanderingEnemyId;
        private GridCoord? _engagedEnemyCoord;
        private readonly List<string> _pulledReinforcementIds = new List<string>();
        private readonly List<Vector4> _battleCutawayBuffer = new List<Vector4>(16);
        private bool _battleEventsWired;
        private readonly List<string> _combatLogHistory = new List<string>();

        public PartyInventoryModel PartyInventory
        {
            get
            {
                if (_partyInventory == null) _partyInventory = new PartyInventoryModel();
                return _partyInventory;
            }
        }

        public bool InBattle => _inBattle;
        public BattleEngine Engine => _engine;
        public BattleCommandPhase CommandPhase => _commandPhase;
        public BattleSkillData SelectedSkill => _selectedSkill;
        public BattleSlotCoord SelectedTargetSlot => _selectedTargetSlot;
        public string LatestBattleLog => _latestBattleLog;
        public IReadOnlyList<string> CombatLogHistory => _combatLogHistory;
        public bool SuppressBattleInput { get; set; }
        public bool CanAcceptPlayerInput => _inBattle && !SuppressBattleInput && _actionPauseTimer <= 0f && _engine != null && _engine.IsWaitingForPlayerCommand;

        public event Action<bool> OnBattleModeChanged;
        public event Action OnBattleStateUpdated;
        public event Action<string> OnCombatLogPushed;

        public void Configure(
            DungeonPlayerController playerCtrl,
            DungeonScenePresenter dungeonPres,
            BattleStagePresenter stagePres,
            FixedOriginPixelCamera cam,
            Transform heroTr)
        {
            playerController = playerCtrl;
            dungeonPresenter = dungeonPres;
            stagePresenter = stagePres;
            pixelCamera = cam;
            explorationHeroTransform = heroTr;
        }

        private void Awake()
        {
            if (_partyInventory == null)
            {
                _partyInventory = new PartyInventoryModel();
            }
        }

        private void OnEnable()
        {
            WireExplorationTriggers();
        }

        private void OnDisable()
        {
            UnwireExplorationTriggers();
        }

        private void WireExplorationTriggers()
        {
            if (_battleEventsWired || playerController == null) return;
            _battleEventsWired = true;
            playerController.OnWanderingEnemyContactTriggered += HandleWanderingEnemyContact;
            playerController.OnFoeContactTriggered += HandleFoeContact;
            playerController.OnFloorChanged += HandleFloorChanged;
            playerController.OnQuickLeadSlotRequested += HandleQuickLeadSlot;
            SyncFloorEnvironmentLock(showNotice: false);
        }

        private void UnwireExplorationTriggers()
        {
            if (!_battleEventsWired || playerController == null) return;
            _battleEventsWired = false;
            playerController.OnWanderingEnemyContactTriggered -= HandleWanderingEnemyContact;
            playerController.OnFoeContactTriggered -= HandleFoeContact;
            playerController.OnFloorChanged -= HandleFloorChanged;
            playerController.OnQuickLeadSlotRequested -= HandleQuickLeadSlot;
        }

        private void HandleFloorChanged(int floorIndex)
        {
            SyncFloorEnvironmentLock(showNotice: true);
        }

        private void SyncFloorEnvironmentLock(bool showNotice)
        {
            bool safeFloor = playerController != null ? playerController.IsCurrentFloorSafe : true;
            if (PartyInventory.SyncEnvironmentState(safeFloor, _inBattle, out string notice) && showNotice && !string.IsNullOrEmpty(notice))
            {
                playerController?.ShowExternalNotice(notice);
            }
        }

        private void HandleQuickLeadSlot(int slotIndex)
        {
            if (_inBattle || playerController == null) return;
            if (PartyInventory.SetLeadHeroBySlot(slotIndex))
            {
                var lead = PartyInventory.LeadHero;
                if (lead != null)
                {
                    playerController.SetLeadMorphVariant(lead.MorphVariant, lead.Species);
                    playerController.ShowExternalNotice($"[{slotIndex + 1}] 切换探索领队 → 【{lead.DisplayName}】");
                }
            }
        }

        private void HandleWanderingEnemyContact(WanderingEnemyState enemy)
        {
            if (_inBattle || enemy == null) return;
            _activeWanderingEnemyId = enemy.Id;
            _engagedEnemyCoord = enemy.Coord;
            float approachYaw = ResolveApproachYaw(enemy.Coord);
            GridCoord playerCoord = playerController?.Model != null
                ? playerController.Model.PlayerCoord
                : enemy.Coord;
            var nearbyReinforcements = playerController?.WanderingEnemies?.GetNearbyReinforcements(
                playerCoord, enemy.Id, maxManhattanDist: 2);
            var foe = playerController?.FoeModel;
            bool nearbyFoe = foe != null &&
                Mathf.Abs(foe.Coord.X - playerCoord.X) + Mathf.Abs(foe.Coord.Y - playerCoord.Y) <= 2;

            PartyInventory.PrepareRosterForBattle();
            _pulledReinforcementIds.Clear();
            if (nearbyReinforcements != null && nearbyReinforcements.Count > 0)
            {
                for (int i = 0; i < nearbyReinforcements.Count; i++)
                    _pulledReinforcementIds.Add(nearbyReinforcements[i].Id);

                BeginBattle(BattleEncounterFactory.CreateFloor01RandomChainBattle(
                    PartyInventory.Roster, "夹击连战 · 附近敌群增援"),
                    instantCamera: false, encounterYawDegrees: approachYaw);
            }
            else if (enemy.IsSpecialChainPack)
            {
                BeginBattle(BattleEncounterFactory.CreateFloor01RandomChainBattle(
                    PartyInventory.Roster, "特殊怪群 · 暴走猫连战"),
                    instantCamera: false, encounterYawDegrees: approachYaw);
            }
            else if (nearbyFoe)
            {
                BeginBattle(BattleEncounterFactory.CreateFloor01RandomChainBattle(
                    PartyInventory.Roster, "夹击连战 · FOE 闻声增援"),
                    instantCamera: false, encounterYawDegrees: approachYaw);
            }
            else
            {
                BeginBattle(BattleEncounterFactory.CreateFloor01StandardSingleWaveBattle(
                    PartyInventory.Roster, "异常宇宙猫小队"),
                    instantCamera: false, encounterYawDegrees: approachYaw);
            }
        }

        private void HandleFoeContact(DungeonFoeModel foe)
        {
            if (!_inBattle)
            {
                _activeWanderingEnemyId = null;
                _engagedEnemyCoord = foe?.Coord;
                float approachYaw = foe != null ? ResolveApproachYaw(foe.Coord) : ResolvePlayerFacingYaw();
                PartyInventory.PrepareRosterForBattle();
                BeginBattle(BattleEncounterFactory.CreateFloor01FoeBossBattle(PartyInventory.Roster), instantCamera: false, encounterYawDegrees: approachYaw);
            }
        }

        public void StartRandomChainBattle()
        {
            if (_inBattle) return;
            _activeWanderingEnemyId = null;
            _engagedEnemyCoord = null;
            _pulledReinforcementIds.Clear();
            PartyInventory.PrepareRosterForBattle();
            BeginBattle(BattleEncounterFactory.CreateFloor01RandomChainBattle(
                PartyInventory.Roster, "夹击 / 精英两波连战测试"), instantCamera: false, encounterYawDegrees: ResolveCameraAlignedEncounterYaw());
        }

        public void StartStandardSingleWaveBattle()
        {
            if (_inBattle) return;
            _activeWanderingEnemyId = null;
            _engagedEnemyCoord = null;
            _pulledReinforcementIds.Clear();
            PartyInventory.PrepareRosterForBattle();
            BeginBattle(BattleEncounterFactory.CreateFloor01StandardSingleWaveBattle(
                PartyInventory.Roster, "异常宇宙猫小队"), instantCamera: false, encounterYawDegrees: ResolveCameraAlignedEncounterYaw());
        }

        public void StartFoeBossBattle()
        {
            if (_inBattle) return;
            _activeWanderingEnemyId = null;
            _pulledReinforcementIds.Clear();
            _engagedEnemyCoord = playerController?.FoeModel?.Coord;
            PartyInventory.PrepareRosterForBattle();
            BeginBattle(BattleEncounterFactory.CreateFloor01FoeBossBattle(PartyInventory.Roster), instantCamera: false, encounterYawDegrees: ResolveCameraAlignedEncounterYaw());
        }

        private float ResolveCameraAlignedEncounterYaw()
        {
            if (pixelCamera != null) return pixelCamera.QuarterTurnIndex * 90f;
            return ResolvePlayerFacingYaw();
        }

        private float ResolvePlayerFacingYaw()
        {
            if (playerController?.Model != null) return playerController.Model.PlayerFacing.ToYawDegrees();
            return 0f;
        }

        private float ResolveApproachYaw(GridCoord enemyCoord)
        {
            if (playerController?.Model == null) return 0f;
            GridCoord p = playerController.Model.PlayerCoord;
            int dx = enemyCoord.X - p.X;
            int dy = enemyCoord.Y - p.Y;
            if (dx == 0 && dy == 0) return playerController.Model.PlayerFacing.ToYawDegrees();
            if (Mathf.Abs(dx) >= Mathf.Abs(dy))
            {
                return dx > 0 ? CardinalDirection.East.ToYawDegrees() : CardinalDirection.West.ToYawDegrees();
            }
            return dy > 0 ? CardinalDirection.North.ToYawDegrees() : CardinalDirection.South.ToYawDegrees();
        }

        public void BeginBattle(BattleEngine engine, bool instantCamera = false, float? encounterYawDegrees = null)
        {
            if (engine == null || _inBattle) return;

            _engine = engine;
            _inBattle = true;
            _commandPhase = BattleCommandPhase.PartyOverview;
            _combatLogHistory.Clear();
            _actionPauseTimer = instantCamera ? 0f : 0.62f;
            _autoAttackTimer = 0f;
            float battleYaw = encounterYawDegrees ?? ResolveCameraAlignedEncounterYaw();
            CardinalDirection battleCardinal = BattleArenaExpansionSolver.YawToNearestCardinal(battleYaw);
            battleYaw = battleCardinal.ToYawDegrees();

            if (playerController != null) playerController.SuppressForBattle = true;
            if (explorationHeroTransform != null) explorationHeroTransform.gameObject.SetActive(false);

            DungeonFloorModel floor = playerController?.Model;
            BattleArenaExpansionPlan expansionPlan = floor != null
                ? BattleArenaExpansionSolver.Solve(floor, floor.PlayerCoord, battleCardinal)
                : null;
            Vector3 anchor = floor != null && dungeonPresenter != null
                ? dungeonPresenter.GridToWorld(floor.PlayerCoord)
                : (explorationHeroTransform != null ? explorationHeroTransform.position : Vector3.zero);
            Vector3 stageAnchor = anchor;
            if (expansionPlan != null)
            {
                Vector3 rightAxis = Quaternion.Euler(0f, battleYaw, 0f) * Vector3.right;
                stageAnchor += rightAxis * (expansionPlan.LateralCenterOffsetCells * DungeonScenePresenter.CellSize);
            }

            if (dungeonPresenter != null)
            {
                dungeonPresenter.SetBattleTerrainMode(true, stageAnchor, battleYaw, stagePresenter?.ResolveArenaFloor(floor), expansionPlan, instantCamera);
            }

            Vector3 cameraAnchor = stagePresenter != null
                ? stagePresenter.BuildBattleStage(stageAnchor, _engine, battleYaw, floor)
                : stageAnchor;

            if (stagePresenter != null && dungeonPresenter != null)
            {
                stagePresenter.CollectActiveCutawayTargets(_battleCutawayBuffer);
                dungeonPresenter.SetBattleCutawayTargets(_battleCutawayBuffer);
                dungeonPresenter.PushGlobalSphereDitherUniforms();
            }

            if (pixelCamera != null)
            {
                pixelCamera.SetBattleView(true, cameraAnchor, 38f, instant: instantCamera, arenaYawDegrees: battleYaw);
            }

            PartyInventory.SyncEnvironmentState(playerController != null && playerController.IsCurrentFloorSafe, true, out _);
            SyncDefaultSelectionForCurrentActor();
            Refresh3DSlotHighlights();
            OnBattleModeChanged?.Invoke(true);
            PushCombatLog($"[开战] 进入【{_engine.EncounterTitle}】· 阵型「{_engine.ActiveFormation.DisplayName}」生效（支援位 {_engine.ActiveFormation.ActiveSupportCount}/4）");
            OnBattleStateUpdated?.Invoke();
        }

        public void ExitBattleToDungeon()
        {
            if (!_inBattle) return;

            bool victory = _engine != null && _engine.Outcome == BattleOutcome.Victory;
            bool defeated = _engine != null && _engine.Outcome == BattleOutcome.Defeat;
            bool wonWanderingBattle = victory && !string.IsNullOrEmpty(_activeWanderingEnemyId);
            string clearedId = _activeWanderingEnemyId;
            var clearedReinforcementIds = new List<string>(_pulledReinforcementIds);
            _activeWanderingEnemyId = null;
            _engagedEnemyCoord = null;
            _pulledReinforcementIds.Clear();

            _inBattle = false;
            _engine = null;
            _selectedSkill = null;
            _commandPhase = BattleCommandPhase.PartyOverview;
            SuppressBattleInput = false;

            if (defeated)
            {
                PartyInventory.RecoverAfterDefeat();
            }
            else if (victory)
            {
                PartyInventory.SyncBackFromBattleResults();
                PartyInventory.NotifyChanged();
            }
            else
            {
                PartyInventory.NotifyChanged();
            }
            PartyInventory.SyncEnvironmentState(playerController != null && playerController.IsCurrentFloorSafe, false, out _);

            stagePresenter?.ClearStage();
            if (dungeonPresenter != null)
            {
                dungeonPresenter.SetBattleTerrainMode(false, Vector3.zero);
            }
            if (wonWanderingBattle)
            {
                playerController?.RemoveDefeatedWanderingEnemy(clearedId);
                for (int i = 0; i < clearedReinforcementIds.Count; i++)
                    playerController?.RemoveDefeatedWanderingEnemy(clearedReinforcementIds[i]);
            }
            if (explorationHeroTransform != null) explorationHeroTransform.gameObject.SetActive(true);
            if (pixelCamera != null) pixelCamera.SetBattleView(false, Vector3.zero);
            if (playerController != null) playerController.SuppressForBattle = false;

            OnBattleModeChanged?.Invoke(false);
            OnBattleStateUpdated?.Invoke();
        }

        public void OpenActionMenu()
        {
            if (!CanAcceptPlayerInput) return;
            _selectedSkill = null;
            _commandPhase = BattleCommandPhase.ActionSelect;
            Refresh3DSlotHighlights();
            OnBattleStateUpdated?.Invoke();
        }

        public void CancelToPartyOverview()
        {
            if (!_inBattle) return;
            _commandPhase = BattleCommandPhase.PartyOverview;
            Refresh3DSlotHighlights();
            OnBattleStateUpdated?.Invoke();
        }

        public void CancelTargetPickToActionMenu()
        {
            if (!_inBattle) return;
            _commandPhase = BattleCommandPhase.ActionSelect;
            Refresh3DSlotHighlights();
            OnBattleStateUpdated?.Invoke();
        }

        public void SelectSkillIndex(int skillIdx, bool enterTargetPick = true)
        {
            if (!CanAcceptPlayerInput) return;
            var skills = _engine.CurrentActor.Skills;
            if (skillIdx < 0 || skillIdx >= skills.Count) return;

            var chosen = skills[skillIdx];
            if (_engine.CurrentActor.Sp < chosen.SpCost) return;

            _selectedSkill = chosen;

            // Self-cast skills (e.g. Guard) execute cleanly right away without extra targeting step
            if (_selectedSkill.EffectKind == SkillEffectKind.Guard || _selectedSkill.Pattern == TargetPattern.Self)
            {
                _selectedTargetSlot = _engine.CurrentActor.Slot;
                ConfirmCurrentPlayerAction();
                return;
            }

            BattleSide targetSide = _selectedSkill.TargetsAllies ? BattleSide.Player : BattleSide.Enemy;
            if (_engine.GetActiveUnitAt(targetSide, _selectedTargetSlot) == null)
            {
                _selectedTargetSlot = _engine.GetDefaultTargetSlot(targetSide);
            }

            _commandPhase = enterTargetPick ? BattleCommandPhase.TargetPick : BattleCommandPhase.ActionSelect;
            Refresh3DSlotHighlights();
            OnBattleStateUpdated?.Invoke();
        }

        public void SelectTargetSlot(BattleSlotCoord slot)
        {
            if (!CanAcceptPlayerInput) return;
            _selectedTargetSlot = slot;
            Refresh3DSlotHighlights();
            OnBattleStateUpdated?.Invoke();
        }

        public void ConfirmCurrentPlayerAction()
        {
            if (!CanAcceptPlayerInput || _selectedSkill == null) return;

            var record = _engine.ExecutePlayerCommand(_selectedSkill, _selectedTargetSlot);
            HandleResolvedAction(record);
        }

        public void ExecuteGuardForCurrentActor()
        {
            if (!CanAcceptPlayerInput) return;
            var record = _engine.ExecutePlayerCommand(BattleSkillCatalog.GuardAction, _engine.CurrentActor.Slot);
            HandleResolvedAction(record);
        }

        public bool ExecutePlayerItem(PartyItemKind itemKind, BattleUnitState targetAlly = null)
        {
            if (!_inBattle || _actionPauseTimer > 0f || _engine == null || !_engine.IsWaitingForPlayerCommand) return false;
            var record = _engine.ExecutePlayerItem(PartyInventory, itemKind, targetAlly);
            if (record == null) return false;
            SuppressBattleInput = false;
            HandleResolvedAction(record);
            return true;
        }

        public void FleeBattle()
        {
            if (!CanAcceptPlayerInput) return;
            if (playerController == null || !playerController.TryRetreat(_engagedEnemyCoord))
            {
                PushCombatLog("退路被敌方夹击封死，无法撤退！");
                return;
            }

            _engine.TryFlee();
            ExitBattleToDungeon();
        }

        private void HandleResolvedAction(BattleActionRecord record)
        {
            if (record == null) return;
            _commandPhase = BattleCommandPhase.PartyOverview;
            _selectedSkill = null;
            PushCombatLog(record.SummaryLog);
            stagePresenter?.PlayActionVisuals(record);
            PartyInventory.NotifyChanged();

            if (record.TriggeredWaveAdvance)
            {
                stagePresenter?.AnimateWavePromotion(_engine);
                _actionPauseTimer = 0.70f;
            }
            else
            {
                _actionPauseTimer = 0.42f;
            }

            if (_engine.Outcome == BattleOutcome.Victory)
            {
                PushCombatLog($"★ 战斗胜利！全队及 {_engine.ActiveFormation.ActiveSupportCount} 名隐藏支援粉丝均获得 +{_engine.TotalExpEarned} EXP！");
            }
            else if (_engine.Outcome == BattleOutcome.Defeat)
            {
                PushCombatLog("小队信号中断……点击返回迷宫重整状态。");
            }

            SyncDefaultSelectionForCurrentActor();
            Refresh3DSlotHighlights();
            OnBattleStateUpdated?.Invoke();
        }

        private void PushCombatLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            _latestBattleLog = line;
            int actionIdx = _engine != null ? _engine.TotalActionsTaken : 0;
            _combatLogHistory.Add($"[#{actionIdx}] {line}");
            if (_combatLogHistory.Count > 50) _combatLogHistory.RemoveAt(0);
            OnCombatLogPushed?.Invoke(line);
        }

        private void SyncDefaultSelectionForCurrentActor()
        {
            if (_engine == null || !_engine.IsWaitingForPlayerCommand)
            {
                _selectedSkill = null;
                return;
            }

            var actor = _engine.CurrentActor;
            _selectedSkill = actor.Skills.Count > 0 ? actor.Skills[0] : BattleSkillCatalog.GuardAction;
            BattleSide side = _selectedSkill.TargetsAllies ? BattleSide.Player : BattleSide.Enemy;
            _selectedTargetSlot = _selectedSkill.Pattern == TargetPattern.Self
                ? actor.Slot
                : _engine.GetDefaultTargetSlot(side);
        }

        private void Refresh3DSlotHighlights()
        {
            if (stagePresenter == null || _engine == null) return;

            if (_engine.Outcome != BattleOutcome.InProgress)
            {
                stagePresenter.UpdateSlotHighlights(null, null, null);
                return;
            }

            // Show golden target grid preview cleanly during TargetPick phase; keep arena uncluttered in PartyOverview!
            if (_engine.IsWaitingForPlayerCommand && _commandPhase == BattleCommandPhase.TargetPick && _selectedSkill != null)
            {
                BattleSide side = _selectedSkill.TargetsAllies ? BattleSide.Player : BattleSide.Enemy;
                var slots = BattleGridTargeting.ResolveTargetSlots(side, _selectedSkill.Pattern, _selectedTargetSlot);
                stagePresenter.UpdateSlotHighlights(_engine.CurrentActor, side, slots);
            }
            else
            {
                stagePresenter.UpdateSlotHighlights(_engine.CurrentActor, null, null);
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;

            // Exploration convenience test hotkeys (ignored while typing map memos or Party menu open!)
            if (!_inBattle)
            {
                if (kb != null && (playerController == null || !playerController.IsInputSuppressed))
                {
                    if (kb.bKey.wasPressedThisFrame)
                    {
                        if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) StartFoeBossBattle();
                        else StartStandardSingleWaveBattle();
                    }
                    if (kb.nKey.wasPressedThisFrame) StartRandomChainBattle();
                }
                return;
            }

            if (_engine == null) return;

            if (stagePresenter != null && dungeonPresenter != null)
            {
                stagePresenter.CollectActiveCutawayTargets(_battleCutawayBuffer);
                dungeonPresenter.SetBattleCutawayTargets(_battleCutawayBuffer);
            }

            _autoAttackTimer = Mathf.Max(0f, _autoAttackTimer - Time.deltaTime);
            if (_actionPauseTimer > 0f)
            {
                _actionPauseTimer = Mathf.Max(0f, _actionPauseTimer - Time.deltaTime);
                if (_actionPauseTimer <= 0f)
                {
                    Refresh3DSlotHighlights();
                    OnBattleStateUpdated?.Invoke();
                }
                return;
            }

            if (_engine.Outcome != BattleOutcome.InProgress)
            {
                if (kb != null && !SuppressBattleInput && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame))
                {
                    ExitBattleToDungeon();
                }
                return;
            }

            if (SuppressBattleInput) return;

            // Enemy AI turn executes smoothly automatically after brief beat
            if (_engine.CurrentActor != null && _engine.CurrentActor.Side == BattleSide.Enemy)
            {
                var enemyRec = _engine.ExecuteCurrentEnemyTurn();
                HandleResolvedAction(enemyRec);
                return;
            }

            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.spaceKey.isPressed) && _autoAttackTimer <= 0f && CanAcceptPlayerInput)
            {
                var actor = _engine.CurrentActor;
                if (actor.Skills.Count > 0)
                {
                    var target = _engine.GetDefaultTargetSlot(BattleSide.Enemy);
                    var record = _engine.ExecutePlayerCommand(actor.Skills[0], target);
                    if (record != null)
                    {
                        _autoAttackTimer = AutoAttackInterval;
                        HandleResolvedAction(record);
                        return;
                    }
                }
            }

            // Direct 3D mouse hover & click-to-strike picking during TargetPick (and right-click cleanly steps back!)
            if (CanAcceptPlayerInput && stagePresenter != null && pixelCamera != null)
            {
                var mouse = Mouse.current;
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (mouse != null && !overUi)
                {
                    if (mouse.rightButton.wasPressedThisFrame)
                    {
                        if (_commandPhase == BattleCommandPhase.TargetPick) { CancelTargetPickToActionMenu(); return; }
                        if (_commandPhase == BattleCommandPhase.ActionSelect) { CancelToPartyOverview(); return; }
                    }

                    if (_commandPhase == BattleCommandPhase.TargetPick && _selectedSkill != null)
                    {
                        Vector2 screenPos = mouse.position.ReadValue();
                        BattleSide targetSide = _selectedSkill.TargetsAllies ? BattleSide.Player : BattleSide.Enemy;
                        if (pixelCamera.TryScreenPointToWorldRay(screenPos, out Ray worldRay) &&
                            stagePresenter.TryPickBattleSlot(worldRay, targetSide, out BattleSlotCoord hoveredSlot))
                        {
                            if (_selectedTargetSlot != hoveredSlot)
                            {
                                _selectedTargetSlot = hoveredSlot;
                                Refresh3DSlotHighlights();
                                OnBattleStateUpdated?.Invoke();
                            }

                            if (mouse.leftButton.wasPressedThisFrame)
                            {
                                ConfirmCurrentPlayerAction();
                                return;
                            }
                        }
                    }
                }
            }

            // Snappy keyboard shortcuts synced with the 3-phase on-demand bottom HUD!
            if (kb != null && CanAcceptPlayerInput)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectSkillIndex(0);
                if (kb.digit2Key.wasPressedThisFrame) SelectSkillIndex(1);
                if (kb.digit3Key.wasPressedThisFrame) SelectSkillIndex(2);
                if (kb.digit4Key.wasPressedThisFrame) SelectSkillIndex(3);
                if (kb.digit5Key.wasPressedThisFrame) SelectSkillIndex(4);
                if (kb.gKey.wasPressedThisFrame) ExecuteGuardForCurrentActor();

                if (_commandPhase == BattleCommandPhase.TargetPick)
                {
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)  CycleTargetColumn(-1);
                    if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) CycleTargetColumn(+1);
                    if (kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                    {
                        ToggleTargetRow();
                    }
                    if (kb.enterKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
                    {
                        ConfirmCurrentPlayerAction();
                    }
                    if (kb.escapeKey.wasPressedThisFrame) CancelTargetPickToActionMenu();
                }
                else if (_commandPhase == BattleCommandPhase.ActionSelect)
                {
                    if (kb.enterKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) ConfirmCurrentPlayerAction();
                    if (kb.escapeKey.wasPressedThisFrame) CancelToPartyOverview();
                }
                else
                {
                    if (kb.enterKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
                    {
                        OpenActionMenu();
                    }
                }
            }
        }

        private void CycleTargetColumn(int delta)
        {
            if (_selectedSkill == null) return;
            BattleSide side = _selectedSkill.TargetsAllies ? BattleSide.Player : BattleSide.Enemy;
            int cols = BattleGridTargeting.GetColumnCount(side);
            int nextCol = (_selectedTargetSlot.Column + delta + cols) % cols;
            SelectTargetSlot(new BattleSlotCoord(_selectedTargetSlot.Row, nextCol));
        }

        private void ToggleTargetRow()
        {
            BattleRowKind nextRow = _selectedTargetSlot.Row == BattleRowKind.Front
                ? BattleRowKind.Back
                : BattleRowKind.Front;
            SelectTargetSlot(new BattleSlotCoord(nextRow, _selectedTargetSlot.Column));
        }
    }
}
