using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Finalized overhead DRPG controller driving exploration, underfoot-only auto-mapping,
    /// classic 3-stage encounter radar, and live patrolling FOE turns:
    /// - [W/A/S/D] or Arrows: immediately turn toward screen direction and step 1 tile (1 turn; blocked still turns & opens vision at 0 turn cost)
    /// - [Shift + WASD]: lock current facing and strafe / backstep 1 tile (1 turn)
    /// - [Q / E]: turn hero head left/right in place (0 turns, sweeps directional FOV)
    /// - [Shift + Q / E]: rotate camera orbit in 90-degree steps (0 turns)
    /// - [Space] or [R]: Wait 1 turn in place (advances patrolling FOEs without triggering random encounters)
    /// - [F] or [Enter]: interact with prop or one-way shortcut in front / underfoot (auto-refreshes interacted map tile!)
    /// - [Tab]: switch to the next configured floor
    /// - [F9]: cycle fixed-origin pixel canvas presets live
    /// </summary>
    public class DungeonPlayerController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private DungeonScenePresenter presenter;
        [SerializeField] private Transform heroTransform;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;

        [Header("Optional Lead Hero 3D Swap Prefabs")]
        [SerializeField] private GameObject leadChu2uPrefab;
        [SerializeField] private GameObject leadCatGreenPrefab;
        [SerializeField] private GameObject leadCatBluePrefab;
        [SerializeField] private GameObject leadCatYellowPrefab;
        [SerializeField] private GameObject leadKomatsuPrefab;
        [SerializeField] private ChibiMorphPrefabBank morphPrefabs = new ChibiMorphPrefabBank();
        private GameObject _activeLeadVisualInstance;
        private FanMascotSpecies _activeLeadSpecies = FanMascotSpecies.Chu2u;
        private FanMorphVariant _activeLeadVariant = FanMorphVariant.StreamerChu2u;
        private bool _usingKomatsuLeadShowcase;

        [Header("Movement & Vision Tuning")]
        [SerializeField] private int fovRange = 5;
        [SerializeField] private float fovHalfConeDegrees = 108f;
        [SerializeField] private float stepDuration = 0.13f;
        [SerializeField] private float stepHopHeight = 0.16f;
        [SerializeField] private float turnSpeedDegPerSec = 900f;
        [SerializeField] private float holdStepRepeatDelay = 0.04f;
        [SerializeField] private float holdStrafeRepeatDelay = 0.08f;

        private sealed class FloorState
        {
            public DungeonFloorModel Model;
            public MapDrawingModel Map;
            public EncounterRadarModel Radar;
            public DungeonFoeModel Foe;
            public DungeonWanderingEnemyManager Wandering;
        }

        private readonly Dictionary<int, FloorState> _floorStates = new Dictionary<int, FloorState>();
        private DungeonFloorModel _model;
        private MapDrawingModel _mapModel;
        private EncounterRadarModel _radarModel;
        private DungeonFoeModel _foeModel;
        private DungeonWanderingEnemyManager _wanderingEnemies;

        private bool _isStepping;
        private float _stepTimer;
        private Vector3 _stepStartPos;
        private Vector3 _stepEndPos;
        private float _bumpTimer;
        private Vector3 _bumpDir;
        private float _waitPulseTimer;
        private float _targetYaw;
        private float _displayedHeroYaw;
        private float _stepHopVisualY;
        private float _waitPulseVisualY;
        private Vector3 _waitPulseVisualScale = Vector3.one;
        private readonly ActorAnimationClock _heroAnimClock = new ActorAnimationClock();

        // Key-hold & 1-slot input buffer state
        private bool _hasHeldDir;
        private CardinalDirection _heldDir;
        private float _holdTimer;

        private bool _hasBufferedDir;
        private CardinalDirection _bufferedDir;
        private bool _bufferedStrafeLock;

        // Left-Click BFS auto-pathfinding (RMB camera drag is intentionally disabled; use Shift+Q/E to rotate camera)
        private readonly Queue<CardinalDirection> _autoPathQueue = new Queue<CardinalDirection>();
        private GridCoord? _autoPathGoal;

        private string _lastToast = "0F 羽啾卧室 -> 1F 公司异常走廊";

        public event Action<string> OnStateChanged;
        public event Action<int> OnTurnAdvanced;
        public event Action<int> OnRandomEncounterTriggered;
        public event Action<WanderingEnemyState> OnWanderingEnemySpawned;
        public event Action<WanderingEnemyState> OnWanderingEnemyContactTriggered;
        public event Action<DungeonFoeModel> OnFoeContactTriggered;

        public DungeonFloorModel Model => _model;
        public MapDrawingModel MapModel => _mapModel;
        public EncounterRadarModel RadarModel => _radarModel;
        public DungeonFoeModel FoeModel => _foeModel;
        public DungeonWanderingEnemyManager WanderingEnemies => _wanderingEnemies;
        public int ActiveFloorIndex { get; private set; }
        public bool CanSwitchFloors => _model != null && presenter != null && presenter.FloorCount > 1;
        public DungeonFloorAsset ActiveFloorAsset => presenter != null ? presenter.FloorAsset : null;
        public bool IsCurrentFloorSafe => _model != null ? _model.IsSafeFloor : (ActiveFloorAsset != null && ActiveFloorAsset.IsSafeFloor);
        public ChibiMorphPrefabBank MorphPrefabs => morphPrefabs;
        public event Action<int> OnFloorChanged;
        public event Action<int> OnQuickLeadSlotRequested;
        public string LastToast => _lastToast;

        /// <summary>
        /// Separate suppression flags so Map Memo InputField, Party Menu Modal, and Battle Mode never overwrite each other.
        /// </summary>
        public bool SuppressKeyboardInput { get; set; }
        public bool SuppressForPartyMenu { get; set; }
        public bool SuppressForBattle { get; set; }
        public bool SuppressExploreZoomForMap { get; set; }
        public bool IsInputSuppressed => SuppressKeyboardInput || SuppressForPartyMenu || SuppressForBattle;

        public void Configure(DungeonScenePresenter scenePresenter, Transform hero, FixedOriginPixelCamera cam)
        {
            presenter = scenePresenter;
            heroTransform = hero;
            pixelCamera = cam;
        }

        public void ConfigureLeadHeroPrefabs(GameObject chu2u, GameObject catGreen, GameObject catBlue, GameObject catYellow, GameObject komatsu = null)
        {
            leadChu2uPrefab = chu2u;
            leadCatGreenPrefab = catGreen;
            leadCatBluePrefab = catBlue;
            leadCatYellowPrefab = catYellow;
            if (komatsu != null) leadKomatsuPrefab = komatsu;
            morphPrefabs ??= new ChibiMorphPrefabBank();
            if (chu2u != null) morphPrefabs.chu2u = chu2u;
            if (catGreen != null) morphPrefabs.cosmicCatGreen = catGreen;
            if (catBlue != null) morphPrefabs.cosmicCatBlue = catBlue;
            if (catYellow != null) morphPrefabs.cosmicCatYellow = catYellow;
            if (komatsu != null) morphPrefabs.komatsuMidori = komatsu;
        }

        public void ConfigureMorphPrefabBank(ChibiMorphPrefabBank bank)
        {
            if (bank == null) return;
            morphPrefabs = bank;
            if (bank.chu2u != null) leadChu2uPrefab = bank.chu2u;
            if (bank.cosmicCatGreen != null) leadCatGreenPrefab = bank.cosmicCatGreen;
            if (bank.cosmicCatBlue != null) leadCatBluePrefab = bank.cosmicCatBlue;
            if (bank.cosmicCatYellow != null) leadCatYellowPrefab = bank.cosmicCatYellow;
            if (bank.komatsuMidori != null) leadKomatsuPrefab = bank.komatsuMidori;
        }

        public void ShowExternalNotice(string notice)
        {
            if (!string.IsNullOrEmpty(notice)) NotifyState(notice);
        }

        public void ToggleKomatsuLeadShowcase()
        {
            if (heroTransform == null || leadKomatsuPrefab == null) return;
            if (_usingKomatsuLeadShowcase)
            {
                _usingKomatsuLeadShowcase = false;
                _activeLeadSpecies = FanMascotSpecies.CosmicCatYellow; // Force refresh back to Chu2u
                SetLeadHeroSpecies(FanMascotSpecies.Chu2u);
                NotifyState("已切回带队角色：羽啾（按 [F8] 切换小松绿试模）");
                return;
            }

            _usingKomatsuLeadShowcase = true;
            for (int i = heroTransform.childCount - 1; i >= 0; i--)
            {
                var child = heroTransform.GetChild(i);
                if (child == null) continue;
                if (child.gameObject == _activeLeadVisualInstance)
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                    _activeLeadVisualInstance = null;
                }
                else
                {
                    child.gameObject.SetActive(false);
                }
            }

            _activeLeadVisualInstance = Instantiate(leadKomatsuPrefab, heroTransform);
            _activeLeadVisualInstance.name = "LeadVisual_KomatsuMidori";
            _activeLeadVisualInstance.transform.localPosition = Vector3.zero;
            _activeLeadVisualInstance.transform.localRotation = Quaternion.identity;
            _activeLeadVisualInstance.transform.localScale = Vector3.one;
            NotifyState("已切换带队角色：小松绿（程序化分件+调色板UV+前置表情贴片 · 按 [F7] 切表情 / [F8] 切回羽啾）");
        }

        public void CycleActiveChibiExpression()
        {
            ChibiExpression? next = null;
            if (_activeLeadVisualInstance != null)
            {
                var rig = _activeLeadVisualInstance.GetComponent<ChibiArticulatedRig>();
                if (rig != null) next = rig.CycleExpression();
            }
            if (presenter != null)
            {
                var npcExpr = presenter.CycleKomatsuNpcExpression();
                if (!next.HasValue) next = npcExpr;
            }
            if (next.HasValue)
            {
                NotifyState($"小松绿面部贴片表情切换 → [{(int)next.Value}] {next.Value}（Eyes-Over-Hair 生效中）");
            }
        }

        /// <summary>
        /// Swaps the visible 3D hero model walking through the dungeon during Exploration without changing any stats or turn order.
        /// </summary>
        public void SetLeadHeroSpecies(FanMascotSpecies species)
        {
            FanMorphVariant mapped = species switch
            {
                FanMascotSpecies.Chu2u              => FanMorphVariant.StreamerChu2u,
                FanMascotSpecies.KomatsuMidori      => FanMorphVariant.StreamerKomatsuMidori,
                FanMascotSpecies.Sumire             => FanMorphVariant.StreamerSumire,
                FanMascotSpecies.CosmicCatGreen     => FanMorphVariant.CosmicCatGreen,
                FanMascotSpecies.CosmicCatBlue      => FanMorphVariant.CosmicCatBlue,
                FanMascotSpecies.CosmicCatPurple    => FanMorphVariant.CosmicCatPurple,
                FanMascotSpecies.CosmicCatRed       => FanMorphVariant.CosmicCatRed,
                FanMascotSpecies.CosmicCatYellow    => FanMorphVariant.CosmicCatYellow,
                FanMascotSpecies.CosmicCatGhostWave => FanMorphVariant.CosmicCatGhostWave,
                FanMascotSpecies.ChlorophyllChicken => FanMorphVariant.ChlorophyllStandard,
                FanMascotSpecies.PinkAxolotl        => FanMorphVariant.PinkAxolotlAdultSakura,
                _                                   => FanMorphVariant.StreamerChu2u
            };
            SetLeadMorphVariant(mapped, species);
        }

        public void SetLeadMorphVariant(FanMorphVariant variant, FanMascotSpecies fallbackSpecies = FanMascotSpecies.Chu2u)
        {
            if (heroTransform == null) return;
            GameObject targetPrefab = morphPrefabs != null ? morphPrefabs.ResolvePrefab(variant, fallbackSpecies) : null;
            if (targetPrefab == null)
            {
                targetPrefab = fallbackSpecies switch
                {
                    FanMascotSpecies.CosmicCatGreen  => leadCatGreenPrefab,
                    FanMascotSpecies.CosmicCatBlue   => leadCatBluePrefab,
                    FanMascotSpecies.CosmicCatYellow => leadCatYellowPrefab,
                    FanMascotSpecies.KomatsuMidori   => leadKomatsuPrefab != null ? leadKomatsuPrefab : leadChu2uPrefab,
                    _                                => leadChu2uPrefab
                };
            }
            if (targetPrefab == null) return;

            if (_activeLeadVisualInstance != null && _activeLeadVariant == variant && _activeLeadSpecies == fallbackSpecies && !_usingKomatsuLeadShowcase) return;
            _usingKomatsuLeadShowcase = false;

            // Hide original static child visuals baked into heroTransform when switching away, or destroy prior dynamic swap
            for (int i = heroTransform.childCount - 1; i >= 0; i--)
            {
                var child = heroTransform.GetChild(i);
                if (child == null || child.name == "FacingChevron") continue;
                if (child.gameObject == _activeLeadVisualInstance)
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                    _activeLeadVisualInstance = null;
                }
                else
                {
                    child.gameObject.SetActive(false);
                }
            }

            _activeLeadSpecies = fallbackSpecies;
            _activeLeadVariant = variant;
            _activeLeadVisualInstance = Instantiate(targetPrefab, heroTransform);
            _activeLeadVisualInstance.name = $"LeadVisual_{variant}";
            _activeLeadVisualInstance.transform.localPosition = Vector3.zero;
            _activeLeadVisualInstance.transform.localRotation = Quaternion.identity;
            bool isHumanoid = variant == FanMorphVariant.StreamerChu2u
                || variant == FanMorphVariant.StreamerKomatsuMidori
                || variant == FanMorphVariant.StreamerSumire;
            _activeLeadVisualInstance.transform.localScale = Vector3.one * (isHumanoid ? 1f : 1.15f);
        }

        private void Start()
        {
            InitializeRuntime();
        }

        public void InitializeRuntime()
        {
            if (_model != null || presenter == null || presenter.GetFloorAsset(0) == null) return;
            ActivateFloor(0, null);
        }

        public bool SwitchFloor(int index) => TrySwitchFloor(index, null);

        public bool ToggleNextFloor()
        {
            return CanSwitchFloors && SwitchFloor((ActiveFloorIndex + 1) % presenter.FloorCount);
        }

        private bool TrySwitchFloor(int index, DungeonPropKind? arrivalStairs)
        {
            if (_model == null || presenter == null || IsInputSuppressed || index == ActiveFloorIndex) return false;
            if (EventSystem.current?.currentSelectedGameObject?.GetComponent<UnityEngine.UI.InputField>()?.isFocused == true) return false;
            var destination = presenter.GetFloorAsset(index);
            if (destination == null) return false;

            GridCoord? arrival = null;
            if (arrivalStairs.HasValue)
            {
                if (!destination.TryFindProp(arrivalStairs.Value, out GridCoord stairs)) return false;
                arrival = stairs;
            }
            if (arrivalStairs.HasValue)
                _mapModel.ApplyInteractionRefresh(_model, _model.PlayerCoord, _model.GetCell(_model.PlayerCoord).Prop);
            ActivateFloor(index, arrival);
            return true;
        }

        private void ActivateFloor(int index, GridCoord? arrival)
        {
            if (!_floorStates.TryGetValue(index, out var state))
            {
                DungeonFloorAsset asset = presenter.GetFloorAsset(index);
                var model = asset.CreateRuntimeModel();
                var radar = EncounterRadarModel.ForDangerLevel(asset.DangerLevel);
                radar.OnEncounterTriggered += count =>
                {
                    if (ActiveFloorIndex == index) OnRandomEncounterTriggered?.Invoke(count);
                };
                var waypoints = asset.FoePatrolWaypoints;
                DungeonFoeModel foe = waypoints != null && waypoints.Count > 0
                    ? new DungeonFoeModel("巨型暴走宇宙猫 FOE", waypoints, waypoints[0])
                    : null;
                var wandering = new DungeonWanderingEnemyManager();
                if (asset.InitialWanderingEnemyCoords != null)
                {
                    foreach (GridCoord patrol in asset.InitialWanderingEnemyCoords)
                        wandering.AddInitialPatrol(model, patrol, foe?.Coord);
                }
                state = new FloorState
                {
                    Model = model,
                    Map = new MapDrawingModel(model.Width, model.Height, AutoMapMode.UnderfootFloorAndWalls),
                    Radar = radar,
                    Foe = foe,
                    Wandering = wandering
                };
                _floorStates.Add(index, state);
            }

            CancelAutoPath();
            _isStepping = false;
            _hasHeldDir = false;
            _hasBufferedDir = false;
            _bumpTimer = 0f;
            _waitPulseTimer = 0f;
            _stepHopVisualY = 0f;
            _waitPulseVisualY = 0f;
            _waitPulseVisualScale = Vector3.one;

            ActiveFloorIndex = index;
            _model = state.Model;
            _mapModel = state.Map;
            _radarModel = state.Radar;
            _foeModel = state.Foe;
            _wanderingEnemies = state.Wandering;
            if (arrival.HasValue) _model.TryPlacePlayer(arrival.Value);
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            _mapModel.ApplyAutoMapUnderfoot(_model);
            if (arrival.HasValue)
                _mapModel.ApplyInteractionRefresh(_model, arrival.Value, _model.GetCell(arrival.Value).Prop);

            if (heroTransform != null)
            {
                _targetYaw = _model.PlayerFacing.ToYawDegrees();
                _displayedHeroYaw = _targetYaw;
                heroTransform.SetPositionAndRotation(presenter.GridToWorld(_model.PlayerCoord), Quaternion.Euler(0f, _displayedHeroYaw, 0f));
                heroTransform.localScale = Vector3.one;
            }
            if (pixelCamera != null)
            {
                presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
                presenter.ConfigureSphereDitherTrackers(heroTransform, pixelCamera.transform);
            }

            presenter.ShowFloor(index, _model);
            if (_foeModel != null) presenter.SyncLiveFoe(_foeModel.Coord, _foeModel.Facing, instant: true);
            presenter.SyncWanderingEnemies(_wanderingEnemies.Enemies, instant: true);

            if (pixelCamera != null)
            {
                pixelCamera.SnapCameraNow(instant: true);
                presenter.PushGlobalSphereDitherUniforms();
            }

            OnFloorChanged?.Invoke(index);
            NotifyState(ActiveFloorAsset.FloorDisplayName);
        }

        private void Update()
        {
            if (_model == null) return;

            if (Keyboard.current?.f9Key.wasPressedThisFrame == true) pixelCamera?.CycleResolution();
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true && !IsInputSuppressed) ToggleKomatsuLeadShowcase();
            if (Keyboard.current?.f7Key.wasPressedThisFrame == true && !IsInputSuppressed) CycleActiveChibiExpression();
            if (Keyboard.current != null && !IsInputSuppressed)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) OnQuickLeadSlotRequested?.Invoke(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) OnQuickLeadSlotRequested?.Invoke(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) OnQuickLeadSlotRequested?.Invoke(2);
                else if (Keyboard.current.digit4Key.wasPressedThisFrame) OnQuickLeadSlotRequested?.Invoke(3);
            }
            UpdateHeroMotion();
            HandleMouseOrbitAndClickPath();
            HandleInput();
        }

        public void CancelAutoPath()
        {
            if (_autoPathQueue.Count > 0 || _autoPathGoal.HasValue)
            {
                _autoPathQueue.Clear();
                _autoPathGoal = null;
                presenter?.SetPathTargetMarker(null);
            }
        }

        private void HandleMouseOrbitAndClickPath()
        {
            if (IsInputSuppressed || pixelCamera == null || presenter == null)
            {
                if (SuppressForBattle) CancelAutoPath();
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 mousePos = mouse.position.ReadValue();
            if (!pointerOverUi && !SuppressExploreZoomForMap)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY != 0f) pixelCamera.AdjustExploreZoom(scrollY);
            }

            // Left-Click on Explored 3D Floor Tile -> BFS Auto-Pathfinding (RMB exploration camera drag intentionally disabled!)
            if (mouse.leftButton.wasPressedThisFrame && !pointerOverUi)
            {
                if (pixelCamera.TryScreenPointToWorldRay(mousePos, out Ray worldRay))
                {
                    Plane floorPlane = new Plane(Vector3.up, Vector3.zero);
                    if (floorPlane.Raycast(worldRay, out float enter) && enter > 0f)
                    {
                        Vector3 hit = worldRay.GetPoint(enter);
                        int gx = Mathf.RoundToInt(hit.x / DungeonScenePresenter.CellSize);
                        int gy = Mathf.RoundToInt(hit.z / DungeonScenePresenter.CellSize);
                        var target = new GridCoord(gx, gy);

                        if (_model.InBounds(target) && target != _model.PlayerCoord)
                        {
                            if (!_model.IsExplored(gx, gy))
                            {
                                NotifyState("未探索区域无法直接自动寻路，请先靠近照亮视野。");
                            }
                            else if (!_model.GetCell(target).IsWalkable)
                            {
                                NotifyState("目标地块无法通行。");
                            }
                            else
                            {
                                var path = DungeonPathfinder.FindPath(_model, _model.PlayerCoord, target, requireExplored: true);
                                if (path.Count > 0)
                                {
                                    _autoPathQueue.Clear();
                                    for (int i = 0; i < path.Count; i++) _autoPathQueue.Enqueue(path[i]);
                                    _autoPathGoal = target;
                                    presenter.SetPathTargetMarker(target);
                                    NotifyState($"自动寻路前往 ({target.X},{target.Y})（共 {path.Count} 步 · 按方向键随时打断）");
                                }
                                else
                                {
                                    NotifyState("当前已探索路线无法抵达该地块。");
                                }
                            }
                        }
                    }
                }
            }
        }

        private CardinalDirection RotateForCameraOrbit(CardinalDirection screenDir)
        {
            int q = pixelCamera != null ? pixelCamera.ScreenQuarterTurns : 0;
            CardinalDirection result = screenDir;
            for (int i = 0; i < q; i++) result = result.TurnRight();
            return result;
        }

        private void HandleInput()
        {
            if (IsInputSuppressed)
            {
                _hasHeldDir = false;
                _hasBufferedDir = false;
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame && CanSwitchFloors)
            {
                ToggleNextFloor();
                return;
            }

            // Shift + WASD strictly locks current facing while moving (WebGL & Unity Editor safe!)
            bool strafeLockHeld = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

            // Buffer a fresh directional tap during the 0.13s hop so rapid cornering never drops inputs
            if (_isStepping)
            {
                if (kb != null && TryGetPressedDirection(kb, out CardinalDirection queuedDir))
                {
                    CancelAutoPath();
                    _hasBufferedDir = true;
                    _bufferedDir = RotateForCameraOrbit(queuedDir);
                    _bufferedStrafeLock = strafeLockHeld;
                }
                return;
            }

            // Execute buffered tap immediately upon landing
            if (_hasBufferedDir)
            {
                CardinalDirection execDir = _bufferedDir;
                bool execStrafeLock = _bufferedStrafeLock;
                _hasBufferedDir = false;
                ExecuteDirectionalPress(execDir, execStrafeLock);
                return;
            }

            if (kb != null)
            {
                // Q/E: Turn hero head left/right in place (0 turns); Shift+Q/E: Rotate camera 90°!
                if (kb.qKey.wasPressedThisFrame)
                {
                    CancelAutoPath();
                    _hasHeldDir = false;
                    if (strafeLockHeld)
                    {
                        pixelCamera?.RotateQuarterTurn(-1);
                        int slot = pixelCamera != null ? pixelCamera.QuarterTurnIndex + 1 : 1;
                        NotifyState($"视角向左旋转 90°（第 {slot} 档）");
                    }
                    else
                    {
                        TurnLeft();
                    }
                    return;
                }
                if (kb.eKey.wasPressedThisFrame)
                {
                    CancelAutoPath();
                    _hasHeldDir = false;
                    if (strafeLockHeld)
                    {
                        pixelCamera?.RotateQuarterTurn(1);
                        int slot = pixelCamera != null ? pixelCamera.QuarterTurnIndex + 1 : 1;
                        NotifyState($"视角向右旋转 90°（第 {slot} 档）");
                    }
                    else
                    {
                        TurnRight();
                    }
                    return;
                }

                // Wait 1 turn in place (for dodging / timing patrolling FOEs)
                if (kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame)
                {
                    CancelAutoPath();
                    _hasHeldDir = false;
                    WaitOneTurn();
                    return;
                }

                // Interact with chests, beacons, switches, or one-way shortcuts
                if (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    CancelAutoPath();
                    _hasHeldDir = false;
                    Interact();
                    return;
                }

                // 1. Fresh directional press (automatically rotated to match 90° camera orbit!)
                if (TryGetPressedDirection(kb, out CardinalDirection pressedDir))
                {
                    CancelAutoPath();
                    ExecuteDirectionalPress(RotateForCameraOrbit(pressedDir), strafeLockHeld);
                    return;
                }

                // 2. Smooth key-hold continuation
                if (_hasHeldDir && IsWorldDirectionHeld(kb, _heldDir))
                {
                    _holdTimer += Time.deltaTime;
                    float requiredDelay = strafeLockHeld ? holdStrafeRepeatDelay : holdStepRepeatDelay;
                    if (_holdTimer >= requiredDelay)
                    {
                        _holdTimer = 0f;
                        bool moved = strafeLockHeld ? StepDirection(_heldDir) : TurnAndStep(_heldDir);
                        if (!moved) _hasHeldDir = false;
                    }
                    return;
                }

                // 3. Key rollover: smooth transition when rolling from one held direction onto another
                if (TryGetAnyHeldDirection(kb, out CardinalDirection rolloverScreenDir))
                {
                    CardinalDirection rolloverWorldDir = RotateForCameraOrbit(rolloverScreenDir);
                    if (!_hasHeldDir || rolloverWorldDir != _heldDir)
                    {
                        CancelAutoPath();
                        ExecuteDirectionalPress(rolloverWorldDir, strafeLockHeld);
                    }
                    return;
                }
                else
                {
                    _hasHeldDir = false;
                    _holdTimer = 0f;
                }
            }

            // 4. Advance click-to-move auto-pathfinding 1 step at a time when idle!
            if (_autoPathQueue.Count > 0)
            {
                CardinalDirection nextStep = _autoPathQueue.Dequeue();
                bool ok = TurnAndStep(nextStep);
                if (!ok || _autoPathQueue.Count == 0 || SuppressForBattle)
                {
                    CancelAutoPath();
                }
            }
        }

        private bool IsWorldDirectionHeld(Keyboard kb, CardinalDirection worldDir)
        {
            if (TryGetAnyHeldDirection(kb, out CardinalDirection heldScreen))
            {
                return RotateForCameraOrbit(heldScreen) == worldDir;
            }
            return false;
        }

        private void ExecuteDirectionalPress(CardinalDirection targetDir, bool strafeLockHeld)
        {
            _hasHeldDir = true;
            _heldDir = targetDir;
            _holdTimer = 0f;

            bool moved = strafeLockHeld ? StepDirection(targetDir) : TurnAndStep(targetDir);
            if (!moved) _hasHeldDir = false;
        }

        /// <summary>
        /// Turns toward moveDir immediately (sweeping directional vision even if blocked!), then steps 1 tile.
        /// </summary>
        public bool TurnAndStep(CardinalDirection moveDir)
        {
            if (_model == null || presenter == null) return false;

            if (_model.PlayerFacing != moveDir)
            {
                _model.SetFacing(moveDir);
                _targetYaw = _model.PlayerFacing.ToYawDegrees();
                DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
                if (pixelCamera != null)
            {
                presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
            }

            presenter.RefreshVisibility();
            }

            return StepDirection(moveDir);
        }

        /// <summary>
        /// Steps 1 tile in moveDir WITHOUT changing facing direction (used by Shift+WASD strafe/backstep).
        /// Advances underfoot-only auto-map, live FOE patrol, and the 3-stage encounter radar.
        /// </summary>
        public bool StepDirection(CardinalDirection moveDir)
        {
            if (_model == null || presenter == null) return false;

            GridCoord destination = _model.PlayerCoord.Step(moveDir);
            int nextTurn = _model.TurnCount + 1;
            if ((_foeModel != null && _foeModel.IsOccupying(destination) && _foeModel.HasEscapeGrace(nextTurn)) ||
                _wanderingEnemies?.GetEnemyAt(destination)?.HasEscapeGrace(nextTurn) == true)
            {
                NotifyState("敌人仍在撤退喘息范围内，请绕开。");
                return false;
            }

            if (!_model.TryMove(moveDir, out string blockReason))
            {
                moveDir.ToDelta(out int bdx, out int bdy);
                _bumpDir = new Vector3(bdx, 0f, bdy);
                _bumpTimer = 0.14f;
                string hint = blockReason == "Chasm"
                    ? "前方是无法跨越的电波裂隙（但视线可以穿透观察对面！试着用右侧地图手动标记吧）。"
                    : blockReason == "LockedShortcutBackside"
                        ? "看起来像单向捷径的背面，需要绕到另一侧打通。"
                        : "前方有墙壁阻挡。";
                NotifyState(hint);
                return false;
            }

            _stepStartPos = heroTransform != null ? heroTransform.position : presenter.GridToWorld(_model.PlayerCoord);
            _stepEndPos = presenter.GridToWorld(_model.PlayerCoord);
            _stepTimer = 0f;
            _isStepping = true;

            // 1. Recompute directional FOV
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);

            // 2. Underfoot-only Auto-Map (STRICTLY only the tile stepped on, NEVER distant visible tiles!)
            _mapModel?.ApplyAutoMapUnderfoot(_model);

            // 3. Advance patrolling FOE & check contact
            bool foeHit = false;
            if (_foeModel != null)
            {
                bool walkedIntoFoe = _foeModel.IsOccupying(_model.PlayerCoord);
                bool foeSteppedOntoPlayer = !walkedIntoFoe && _foeModel.StepOneTurn(_model);
                presenter.SyncLiveFoe(_foeModel.Coord, _foeModel.Facing, instant: false);
                foeHit = walkedIntoFoe || foeSteppedOntoPlayer;
            }

            // 4. Check & advance Refrain-style wandering enemies
            WanderingEnemyState wanderingHit = null;
            if (!foeHit && _wanderingEnemies != null)
            {
                wanderingHit = _wanderingEnemies.GetEnemyAt(_model.PlayerCoord);
                if (wanderingHit == null)
                {
                    wanderingHit = _wanderingEnemies.StepAllOneTurn(_model, _foeModel?.Coord);
                }
                presenter.SyncWanderingEnemies(_wanderingEnemies.Enemies, instant: false);
            }

            // 5. Advance 3-stage encounter radar -> when full (100%), spawn a visible wandering enemy nearby instead of ambushing on face!
            WanderingEnemyState newlySpawned = null;
            if (!foeHit && wanderingHit == null && _radarModel != null && _radarModel.AdvanceStep())
            {
                newlySpawned = _wanderingEnemies?.TrySpawnNearPlayer(_model, _foeModel?.Coord);
                if (newlySpawned != null)
                {
                    presenter.SyncWanderingEnemies(_wanderingEnemies.Enemies, instant: true);
                    OnWanderingEnemySpawned?.Invoke(newlySpawned);
                }
            }

            if (pixelCamera != null)
            {
                presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
            }

            presenter.RefreshVisibility();
            OnTurnAdvanced?.Invoke(_model.TurnCount);

            if (foeHit)
            {
                CancelAutoPath();
                _hasHeldDir = false;
                OnFoeContactTriggered?.Invoke(_foeModel);
                NotifyState($"[警报] 遭遇强敌【{_foeModel.DisplayName}】！");
            }
            else if (wanderingHit != null)
            {
                CancelAutoPath();
                _hasHeldDir = false;
                OnWanderingEnemyContactTriggered?.Invoke(wanderingHit);
                NotifyState($"[遭遇] 与【{wanderingHit.DisplayName}】接敌！战斗波次将根据附近敌情决定。");
            }
            else if (newlySpawned != null)
            {
                NotifyState("[雷达] 异常电波波动：迷宫深处出现了新的游荡反应……");
            }
            else
            {
                NotifyState($"移动至 {_model.PlayerCoord}，面朝 {_model.PlayerFacing.ToShortLabel()}（第 {_model.TurnCount} 回合）");
            }

            return true;
        }

        public bool TryRetreat(GridCoord? engagedEnemyCoord)
        {
            if (_model == null || presenter == null ||
                !DungeonFloorModel.TryFindFleeEscapeCoord(_model, engagedEnemyCoord, _foeModel?.Coord, _wanderingEnemies?.Enemies, out GridCoord escapeCoord) ||
                !_model.TryMove(DirectionTo(_model.PlayerCoord, escapeCoord), out _))
                return false;

            _foeModel?.GrantEscapeGrace(_model.TurnCount);
            _wanderingEnemies?.GrantEscapeGrace(_model.TurnCount);
            CancelAutoPath();
            _isStepping = false;
            _hasBufferedDir = false;
            _hasHeldDir = false;
            _bumpTimer = 0f;
            _waitPulseTimer = 0f;
            if (heroTransform != null)
            {
                heroTransform.position = presenter.GridToWorld(_model.PlayerCoord);
                heroTransform.localScale = Vector3.one;
            }

            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            _mapModel?.ApplyAutoMapUnderfoot(_model);
            presenter.RefreshVisibility();
            OnTurnAdvanced?.Invoke(_model.TurnCount);
            NotifyState("撤退成功！小队向安全格后撤 1 步。");
            return true;
        }

        private static CardinalDirection DirectionTo(GridCoord from, GridCoord to)
        {
            if (to.X > from.X) return CardinalDirection.East;
            if (to.X < from.X) return CardinalDirection.West;
            return to.Y > from.Y ? CardinalDirection.North : CardinalDirection.South;
        }

        public void RemoveDefeatedWanderingEnemy(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId) || _wanderingEnemies == null) return;
            if (_wanderingEnemies.RemoveEnemy(enemyId))
            {
                presenter?.SyncWanderingEnemies(_wanderingEnemies.Enemies, instant: true);
                presenter?.RefreshVisibility();
            }
        }

        /// <summary>
        /// Passes 1 dungeon turn in place without moving or rotating — advances patrolling FOEs & wandering enemies
        /// without increasing the random encounter radar (classic Etrian Odyssey / Refrain timing tactic!).
        /// </summary>
        public void WaitOneTurn()
        {
            if (_model == null || presenter == null) return;
            _model.WaitOneTurn();
            _waitPulseTimer = 0.16f;

            bool foeHit = false;
            if (_foeModel != null)
            {
                foeHit = _foeModel.StepOneTurn(_model);
                presenter.SyncLiveFoe(_foeModel.Coord, _foeModel.Facing, instant: false);
            }

            WanderingEnemyState wanderingHit = null;
            if (!foeHit && _wanderingEnemies != null)
            {
                wanderingHit = _wanderingEnemies.StepAllOneTurn(_model, _foeModel?.Coord);
                presenter.SyncWanderingEnemies(_wanderingEnemies.Enemies, instant: false);
            }

            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            if (pixelCamera != null)
            {
                presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
            }

            presenter.RefreshVisibility();
            OnTurnAdvanced?.Invoke(_model.TurnCount);

            if (foeHit)
            {
                OnFoeContactTriggered?.Invoke(_foeModel);
                NotifyState($"[警报] 【{_foeModel.DisplayName}】巡逻撞上来了！");
            }
            else if (wanderingHit != null)
            {
                OnWanderingEnemyContactTriggered?.Invoke(wanderingHit);
                NotifyState($"[遭遇] 【{wanderingHit.DisplayName}】追上来了！战斗波次将根据附近敌情决定。");
            }
            else
            {
                NotifyState($"原地待机 1 回合（第 {_model.TurnCount} 回合 · 场上怪物已推进 1 格，遇敌雷达不涨）");
            }
        }

        public void TurnLeft()
        {
            if (_model == null || presenter == null) return;
            _model.RotateLeft();
            _targetYaw = _model.PlayerFacing.ToYawDegrees();
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            if (pixelCamera != null)
            {
                presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
            }

            presenter.RefreshVisibility();
            NotifyState($"向左转身 → 面朝 {_model.PlayerFacing.ToShortLabel()}（0回合）");
        }

        public void TurnRight()
        {
            if (_model == null || presenter == null) return;
            _model.RotateRight();
            _targetYaw = _model.PlayerFacing.ToYawDegrees();
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            if (pixelCamera != null)
            {
                presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
            }

            presenter.RefreshVisibility();
            NotifyState($"向右转身 → 面朝 {_model.PlayerFacing.ToShortLabel()}（0回合）");
        }

        public bool Interact()
        {
            if (_model == null || presenter == null || IsInputSuppressed) return false;
            DungeonPropKind currentProp = _model.GetCell(_model.PlayerCoord).Prop;
            if (CanSwitchFloors)
            {
                if (currentProp == DungeonPropKind.StairsDown)
                    return TrySwitchFloor(ActiveFloorIndex + 1, DungeonPropKind.StairsUp);
                if (currentProp == DungeonPropKind.StairsUp)
                    return TrySwitchFloor(ActiveFloorIndex - 1, DungeonPropKind.StairsDown);
            }
            bool ok = _model.TryInteractInFrontOrUnderfoot(out GridCoord interactedCoord, out DungeonPropKind propKind, out string msg, allowFrontStairs: !CanSwitchFloors);
            if (ok)
            {
                // Auto-refresh the interacted tile on the map (e.g. closed chest -> opened chest, shortcut/beacon pin!)
                _mapModel?.ApplyInteractionRefresh(_model, interactedCoord, propKind);
                DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
                if (pixelCamera != null)
                {
                    presenter.SetExploreCameraYaw(pixelCamera.ExploreYawDegrees);
                }
                presenter.RefreshVisibility();
            }
            NotifyState(string.IsNullOrEmpty(msg) ? "眼前没有可交互的物体。" : msg);
            return ok;
        }

        private static bool TryGetPressedDirection(Keyboard kb, out CardinalDirection dir)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)    { dir = CardinalDirection.North; return true; }
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)  { dir = CardinalDirection.South; return true; }
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)  { dir = CardinalDirection.West;  return true; }
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) { dir = CardinalDirection.East;  return true; }
            dir = CardinalDirection.North;
            return false;
        }

        private static bool IsDirectionHeld(Keyboard kb, CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return kb.wKey.isPressed || kb.upArrowKey.isPressed;
                case CardinalDirection.South: return kb.sKey.isPressed || kb.downArrowKey.isPressed;
                case CardinalDirection.West:  return kb.aKey.isPressed || kb.leftArrowKey.isPressed;
                default:                      return kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            }
        }

        private static bool TryGetAnyHeldDirection(Keyboard kb, out CardinalDirection dir)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    { dir = CardinalDirection.North; return true; }
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  { dir = CardinalDirection.South; return true; }
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  { dir = CardinalDirection.West;  return true; }
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { dir = CardinalDirection.East;  return true; }
            dir = CardinalDirection.North;
            return false;
        }

        private void UpdateHeroMotion()
        {
            if (heroTransform == null) return;

            // Layer 1 (Programmatic Root Translation ONLY): smooth horizontal XZ grid glide & wall-bump displacement.
            Vector3 basePos = presenter != null && _model != null
                ? presenter.GridToWorld(_model.PlayerCoord)
                : heroTransform.position;
            Vector3 horizontalPos = basePos;

            float stepNorm = 0f;
            if (_isStepping)
            {
                _stepTimer += Time.deltaTime;
                stepNorm = Mathf.Clamp01(_stepTimer / Mathf.Max(0.01f, stepDuration));
                float smoothT = stepNorm * stepNorm * (3f - 2f * stepNorm);
                horizontalPos = Vector3.Lerp(_stepStartPos, _stepEndPos, smoothT);
                if (stepNorm >= 1f)
                {
                    horizontalPos = _stepEndPos;
                    _isStepping = false;
                    _stepHopVisualY = 0f;
                }
            }
            else if (_bumpTimer > 0f)
            {
                _bumpTimer = Mathf.Max(0f, _bumpTimer - Time.deltaTime);
                float bumpWave = Mathf.Sin((_bumpTimer / 0.14f) * Mathf.PI) * 0.14f;
                horizontalPos = basePos + _bumpDir * bumpWave;
            }
            else if (_waitPulseTimer > 0f)
            {
                _waitPulseTimer = Mathf.Max(0f, _waitPulseTimer - Time.deltaTime);
            }

            // Layer 2 (Unified 12 FPS Art/Pose Layer): facing rotation, hop arc & wait squash step STRICTLY on the shared 12 FPS beat!
            float animDt = _heroAnimClock.Advance(Time.time);
            if (animDt > 0f)
            {
                _displayedHeroYaw = Mathf.MoveTowardsAngle(_displayedHeroYaw, _targetYaw, turnSpeedDegPerSec * animDt);
                float snappedYaw = PixelGrid.Angle(_displayedHeroYaw, 22.5f);
                heroTransform.rotation = Quaternion.Euler(0f, snappedYaw, 0f);

                _stepHopVisualY = _isStepping ? Mathf.Sin(stepNorm * Mathf.PI) * stepHopHeight : 0f;

                if (_waitPulseTimer > 0f)
                {
                    float pulse = Mathf.Sin((_waitPulseTimer / 0.16f) * Mathf.PI);
                    _waitPulseVisualY = pulse * 0.08f;
                    _waitPulseVisualScale = new Vector3(1f + pulse * 0.06f, 1f - pulse * 0.06f, 1f + pulse * 0.06f);
                }
                else
                {
                    _waitPulseVisualY = 0f;
                    _waitPulseVisualScale = Vector3.one;
                }
                heroTransform.localScale = _waitPulseVisualScale;
            }

            heroTransform.position = new Vector3(horizontalPos.x, basePos.y + _stepHopVisualY + _waitPulseVisualY, horizontalPos.z);
        }

        private void NotifyState(string toast)
        {
            _lastToast = toast;
            OnStateChanged?.Invoke(toast);
        }
    }
}
