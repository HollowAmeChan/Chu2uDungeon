using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    public enum PartyItemKind
    {
        MintCandy = 0,
        StardustSoda = 1,
        SmokeFlare = 2
    }

    [Serializable]
    public class PartyItemEntry
    {
        public PartyItemKind Kind;
        public string DisplayName;
        public string ShortEffect;
        public string Description;
        public int Quantity;
        public bool TargetsAllAllies;
    }

    /// <summary>
    /// Shared pure-C# Party Roster, Safe-Floor Lock State Machine, 4+4 Paired Squad,
    /// Character Library (Unique Streamers + Multi-Instance Fans), Fan Fusion, and Bag state.
    /// </summary>
    public class PartyInventoryModel
    {
        public const int SquadSlotCount = 4;

        public readonly List<BattleUnitState> Roster = new List<BattleUnitState>();
        public readonly List<PartyItemEntry> Items = new List<PartyItemEntry>();

        public readonly List<RosterCharacterEntry> AllCharacters = new List<RosterCharacterEntry>();
        public readonly RosterCharacterEntry[] ActiveSlots = new RosterCharacterEntry[SquadSlotCount];
        public readonly BattleRowKind[] ActiveRows = new BattleRowKind[SquadSlotCount];
        public readonly RosterCharacterEntry[] SupportSlots = new RosterCharacterEntry[SquadSlotCount];

        private int _leadHeroActiveIndex;
        private int _fusionSequence = 1001;

        public bool IsSafeFloor { get; private set; } = true;
        public bool IsExpeditionLocked => !IsSafeFloor;
        public bool IsInBattle { get; private set; }

        public event Action OnChanged;
        public event Action<bool> OnLockStateChanged; // arg: isExpeditionLocked

        public int LeadHeroActiveIndex => _leadHeroActiveIndex;

        public PartyInventoryModel(IEnumerable<BattleUnitState> initialRoster = null)
        {
            if (initialRoster != null)
            {
                Roster.AddRange(initialRoster);
                SeedCatalogFromLegacyRoster();
            }
            else
            {
                var catalog = BattleEncounterFactory.CreateStarterRosterCatalog(
                    out var active, out var rows, out var support);
                AllCharacters.AddRange(catalog);
                for (int i = 0; i < SquadSlotCount; i++)
                {
                    ActiveSlots[i] = active[i];
                    ActiveRows[i] = rows[i];
                    SupportSlots[i] = support[i];
                }
                SyncBattleRosterFromSlots(preserveHpSp: false);
            }

            Items.Add(new PartyItemEntry
            {
                Kind = PartyItemKind.MintCandy,
                DisplayName = "荧光薄荷糖",
                ShortEffect = "单体 +45 HP",
                Description = "清凉微甜的应援薄荷糖，回复一名队友 45 点生命值。",
                Quantity = 3,
                TargetsAllAllies = false
            });
            Items.Add(new PartyItemEntry
            {
                Kind = PartyItemKind.StardustSoda,
                DisplayName = "星尘电波水",
                ShortEffect = "单体 +15 SP",
                Description = "气泡十足的星尘汽水，回复一名队友 15 点电波能量 (SP)。",
                Quantity = 2,
                TargetsAllAllies = false
            });
            Items.Add(new PartyItemEntry
            {
                Kind = PartyItemKind.SmokeFlare,
                DisplayName = "烟雾信号弹",
                ShortEffect = "全队防+25%/加速",
                Description = "战斗中提升全队防御 25% 并推进 CTB 进度 +15%；探索中驱散雷达警报。",
                Quantity = 2,
                TargetsAllAllies = true
            });
        }

        private void SeedCatalogFromLegacyRoster()
        {
            for (int i = 0; i < SquadSlotCount; i++) ActiveRows[i] = i < 2 ? BattleRowKind.Front : BattleRowKind.Back;

            int activeIdx = 0;
            int supIdx = 0;
            for (int i = 0; i < Roster.Count; i++)
            {
                var u = Roster[i];
                var entry = new RosterCharacterEntry
                {
                    InstanceUid = string.IsNullOrEmpty(u.SourceInstanceUid) ? u.UnitId : u.SourceInstanceUid,
                    Category = u.Category,
                    StreamerArchetypeId = u.Category == CharacterCategory.Streamer ? u.Species.ToString().ToLowerInvariant() : string.Empty,
                    Faction = u.Faction,
                    SecondaryFaction = u.SecondaryFaction,
                    SpeciesFamily = u.Category == CharacterCategory.Streamer ? FanSpeciesFamily.None : FanSpeciesFamily.CosmicCat,
                    MorphVariant = u.MorphVariant,
                    BattleSpecies = u.Species,
                    Stage = u.Category == CharacterCategory.Streamer ? GrowthStage.Streamer : GrowthStage.Adult,
                    BaseTitle = u.DisplayName,
                    BaseMaxHp = u.BaseMaxHpRaw,
                    BaseMaxSp = u.MaxSp,
                    BaseAttack = u.BaseAttack,
                    BaseDefense = u.BaseDefense,
                    BaseSpeed = u.BaseSpeed,
                    OshiAffinity = u.OshiAffinity,
                    SupportTransferHpPct = u.SupportMaxHpBonusPct,
                    SupportTransferAtkPct = u.SupportAttackBonusPct,
                    SupportTransferDefPct = u.SupportDefenseBonusPct,
                    SupportTransferSpdPct = u.SupportSpeedBonusPct,
                    SupportGrantedSkill = u.SupportGrantedSkill
                };
                entry.CombatSkills.AddRange(u.Skills);
                AllCharacters.Add(entry);

                if (u.IsActiveOnField && activeIdx < SquadSlotCount)
                {
                    ActiveSlots[activeIdx] = entry;
                    ActiveRows[activeIdx] = u.Slot.Row;
                    u.PairSlotIndex = activeIdx;
                    activeIdx++;
                }
                else if (u.IsHiddenSupport && supIdx < SquadSlotCount)
                {
                    int targetPair = u.PairSlotIndex >= 0 && u.PairSlotIndex < SquadSlotCount ? u.PairSlotIndex : supIdx;
                    SupportSlots[targetPair] = entry;
                    u.PairSlotIndex = targetPair;
                    supIdx++;
                }
            }
        }

        public bool SyncEnvironmentState(bool isSafeFloor, bool inBattle, out string transitionNotice)
        {
            transitionNotice = string.Empty;
            bool lockChanged = IsSafeFloor != isSafeFloor;
            bool battleChanged = IsInBattle != inBattle;

            IsSafeFloor = isSafeFloor;
            IsInBattle = inBattle;

            if (lockChanged)
            {
                transitionNotice = isSafeFloor
                    ? "已抵达安全楼层：4+4 自由编队、角色替换、灵魂转生与粉丝融合已解锁！"
                    : "踏入异常迷宫楼层：当前 4+4 出战与助战小队已自动锁定（探索中仍可 1~4 切换领队与调整前后排）。";
                OnLockStateChanged?.Invoke(IsExpeditionLocked);
            }

            if (lockChanged || battleChanged)
            {
                OnChanged?.Invoke();
            }
            return lockChanged;
        }

        public RosterCharacterEntry FindCharacterByUid(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return null;
            for (int i = 0; i < AllCharacters.Count; i++)
            {
                if (AllCharacters[i].InstanceUid == uid) return AllCharacters[i];
            }
            return null;
        }

        public bool IsDeployed(string instanceUid)
        {
            return FindDeployedLocation(instanceUid, out _, out _);
        }

        public bool FindDeployedLocation(string instanceUid, out bool isSupport, out int slotIndex)
        {
            isSupport = false;
            slotIndex = -1;
            if (string.IsNullOrEmpty(instanceUid)) return false;

            for (int i = 0; i < SquadSlotCount; i++)
            {
                if (ActiveSlots[i] != null && ActiveSlots[i].InstanceUid == instanceUid)
                {
                    isSupport = false;
                    slotIndex = i;
                    return true;
                }
                if (SupportSlots[i] != null && SupportSlots[i].InstanceUid == instanceUid)
                {
                    isSupport = true;
                    slotIndex = i;
                    return true;
                }
            }
            return false;
        }

        public int CountActiveOccupiedSlots()
        {
            int count = 0;
            for (int i = 0; i < SquadSlotCount; i++)
            {
                if (ActiveSlots[i] != null) count++;
            }
            return count;
        }

        public int CountSupportOccupiedSlots()
        {
            int count = 0;
            for (int i = 0; i < SquadSlotCount; i++)
            {
                if (SupportSlots[i] != null) count++;
            }
            return count;
        }

        public bool IsStreamerArchetypeDeployedElsewhere(string archetypeId, bool targetIsSupport, int targetSlotIndex, string candidateUid)
        {
            if (string.IsNullOrEmpty(archetypeId)) return false;
            for (int i = 0; i < SquadSlotCount; i++)
            {
                var a = ActiveSlots[i];
                if (a != null && a.Category == CharacterCategory.Streamer && a.StreamerArchetypeId == archetypeId)
                {
                    if (!(!targetIsSupport && i == targetSlotIndex) && a.InstanceUid != candidateUid) return true;
                }
                var s = SupportSlots[i];
                if (s != null && s.Category == CharacterCategory.Streamer && s.StreamerArchetypeId == archetypeId)
                {
                    if (!(targetIsSupport && i == targetSlotIndex) && s.InstanceUid != candidateUid) return true;
                }
            }
            return false;
        }

        public bool TryAssignToActiveSlot(int slotIndex, string characterUid, out string message)
        {
            if (IsInBattle) { message = "战斗中无法调整出战阵容！"; return false; }
            if (IsExpeditionLocked) { message = "迷宫探索锁定中禁止替换出战角色，请返回安全楼层（如 0F 羽啾卧室）再编队。"; return false; }
            if (slotIndex < 0 || slotIndex >= SquadSlotCount) { message = "无效的出战槽位。"; return false; }

            var candidate = FindCharacterByUid(characterUid);
            if (candidate == null) { message = "未找到目标角色。"; return false; }

            if (ActiveSlots[slotIndex] == candidate)
            {
                message = $"【{candidate.DisplayName}】已在出战槽 #{slotIndex + 1}。";
                return false;
            }

            if (candidate.Category == CharacterCategory.Streamer &&
                IsStreamerArchetypeDeployedElsewhere(candidate.StreamerArchetypeId, targetIsSupport: false, slotIndex, candidate.InstanceUid))
            {
                message = $"唯一主播【{candidate.DisplayName}】已在队伍中，严禁重复上阵！";
                return false;
            }

            if (FindDeployedLocation(candidate.InstanceUid, out bool srcIsSupport, out int srcSlot))
            {
                var displaced = ActiveSlots[slotIndex];
                if (srcIsSupport)
                {
                    SupportSlots[srcSlot] = displaced;
                }
                else
                {
                    ActiveSlots[srcSlot] = displaced;
                }
            }

            ActiveSlots[slotIndex] = candidate;
            if (ActiveRows[slotIndex] != BattleRowKind.Front && ActiveRows[slotIndex] != BattleRowKind.Back)
            {
                ActiveRows[slotIndex] = slotIndex < 2 ? BattleRowKind.Front : BattleRowKind.Back;
            }

            SyncBattleRosterFromSlots(preserveHpSp: true);
            message = $"已将【{candidate.DisplayName}】编入出战槽 #{slotIndex + 1}（{RowLabel(ActiveRows[slotIndex])}）！";
            OnChanged?.Invoke();
            return true;
        }

        public bool TryAssignToSupportSlot(int slotIndex, string characterUid, out string message)
        {
            if (IsInBattle) { message = "战斗中无法调整助战阵容！"; return false; }
            if (IsExpeditionLocked) { message = "迷宫探索锁定中禁止替换助战位或从仓库入队，请返回安全楼层（如 0F 羽啾卧室）再试。"; return false; }
            if (slotIndex < 0 || slotIndex >= SquadSlotCount) { message = "无效的助战槽位。"; return false; }

            var candidate = FindCharacterByUid(characterUid);
            if (candidate == null) { message = "未找到目标角色。"; return false; }

            if (SupportSlots[slotIndex] == candidate)
            {
                message = $"【{candidate.DisplayName}】已在助战槽 #{slotIndex + 1}。";
                return false;
            }

            if (candidate.Category == CharacterCategory.Streamer &&
                IsStreamerArchetypeDeployedElsewhere(candidate.StreamerArchetypeId, targetIsSupport: true, slotIndex, candidate.InstanceUid))
            {
                message = $"唯一主播【{candidate.DisplayName}】已在队伍中，严禁重复上阵！";
                return false;
            }

            if (FindDeployedLocation(candidate.InstanceUid, out bool srcIsSupport, out int srcSlot))
            {
                var displaced = SupportSlots[slotIndex];
                if (!srcIsSupport)
                {
                    if (displaced == null && CountActiveOccupiedSlots() <= 1)
                    {
                        message = "出战小队至少需要保留 1 名成员，无法将最后一名出战位直接移入助战！";
                        return false;
                    }
                    ActiveSlots[srcSlot] = displaced;
                }
                else
                {
                    SupportSlots[srcSlot] = displaced;
                }
            }

            SupportSlots[slotIndex] = candidate;
            SyncBattleRosterFromSlots(preserveHpSp: true);
            var pair = GetPairSummary(slotIndex);
            string partnerName = ActiveSlots[slotIndex] != null ? ActiveSlots[slotIndex].DisplayName : "空槽位";
            message = $"已将【{candidate.DisplayName}】绑定至助战槽 #{slotIndex + 1}（搭档：{partnerName} · {pair.ResonanceLabel}）！";
            OnChanged?.Invoke();
            return true;
        }

        public bool TrySwapActiveAndSupport(int activeSlot, int supportSlot, out string message)
        {
            if (IsInBattle) { message = "战斗中无法互换主战与助战！"; return false; }
            if (IsExpeditionLocked) { message = "迷宫探索锁定中禁止把助战换入出战或把出战撤入助战，请返回安全楼层！"; return false; }
            if (activeSlot < 0 || activeSlot >= SquadSlotCount || supportSlot < 0 || supportSlot >= SquadSlotCount)
            {
                message = "无效槽位。";
                return false;
            }

            var act = ActiveSlots[activeSlot];
            var sup = SupportSlots[supportSlot];
            if (act == null && sup == null)
            {
                message = "两个槽位均为空。";
                return false;
            }
            if (sup == null && CountActiveOccupiedSlots() <= 1)
            {
                message = "至少保留 1 名出战成员！";
                return false;
            }

            ActiveSlots[activeSlot] = sup;
            SupportSlots[supportSlot] = act;
            SyncBattleRosterFromSlots(preserveHpSp: true);
            message = "已完成主战位与助战位互换！";
            OnChanged?.Invoke();
            return true;
        }

        public bool TryClearActiveSlot(int slotIndex, out string message)
        {
            if (IsInBattle) { message = "战斗中无法卸下出战角色！"; return false; }
            if (IsExpeditionLocked) { message = "迷宫探索锁定中禁止卸下出战角色！"; return false; }
            if (slotIndex < 0 || slotIndex >= SquadSlotCount || ActiveSlots[slotIndex] == null)
            {
                message = "该出战槽本就为空。";
                return false;
            }
            if (CountActiveOccupiedSlots() <= 1)
            {
                message = "至少保留 1 名出战成员！";
                return false;
            }

            string removed = ActiveSlots[slotIndex].DisplayName;
            ActiveSlots[slotIndex] = null;
            SyncBattleRosterFromSlots(preserveHpSp: true);
            message = $"已将【{removed}】从出战槽 #{slotIndex + 1} 卸下至角色仓库。";
            OnChanged?.Invoke();
            return true;
        }

        public bool TryClearSupportSlot(int slotIndex, out string message)
        {
            if (IsInBattle) { message = "战斗中无法卸下助战角色！"; return false; }
            if (IsExpeditionLocked) { message = "迷宫探索锁定中禁止卸下助战角色！"; return false; }
            if (slotIndex < 0 || slotIndex >= SquadSlotCount || SupportSlots[slotIndex] == null)
            {
                message = "该助战槽本就为空。";
                return false;
            }

            string removed = SupportSlots[slotIndex].DisplayName;
            SupportSlots[slotIndex] = null;
            SyncBattleRosterFromSlots(preserveHpSp: true);
            message = $"已将【{removed}】从助战槽 #{slotIndex + 1} 卸下至角色仓库。";
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Explicitly allowed during BOTH Safe Floor AND Dungeon Exploration (out of battle)!
        /// Shifts Active[slotIndex] between Front and Back while keeping Support[slotIndex] strictly bound.
        /// </summary>
        public bool TryToggleActiveRow(int slotIndex, out string message)
        {
            if (slotIndex < 0 || slotIndex >= SquadSlotCount || ActiveSlots[slotIndex] == null)
            {
                message = "该出战槽没有成员。";
                return false;
            }
            BattleRowKind next = ActiveRows[slotIndex] == BattleRowKind.Front ? BattleRowKind.Back : BattleRowKind.Front;
            return TrySetActiveRow(slotIndex, next, out message);
        }

        public bool TrySetActiveRow(int slotIndex, BattleRowKind row, out string message)
        {
            if (IsInBattle)
            {
                message = "战斗回合进行中无法更换前后排站位！";
                return false;
            }
            if (slotIndex < 0 || slotIndex >= SquadSlotCount || ActiveSlots[slotIndex] == null)
            {
                message = "该出战槽没有成员。";
                return false;
            }
            if (row != BattleRowKind.Front && row != BattleRowKind.Back)
            {
                message = "出战位仅支持前排或后排站位。";
                return false;
            }

            ActiveRows[slotIndex] = row;
            for (int i = 0; i < Roster.Count; i++)
            {
                var u = Roster[i];
                if (!u.IsHiddenSupport && u.PairSlotIndex == slotIndex)
                {
                    u.Slot = new BattleSlotCoord(row, slotIndex);
                }
            }

            var form = GetCurrentFormationSummary();
            message = $"【{ActiveSlots[slotIndex].DisplayName}】切换至{RowLabel(row)}（助战绑定保持不变 · 当前阵型：{form.DisplayName}）";
            OnChanged?.Invoke();
            return true;
        }

        public bool TrySetNickname(string characterUid, string nickname, out string message)
        {
            var entry = FindCharacterByUid(characterUid);
            if (entry == null) { message = "未找到角色。"; return false; }
            if (entry.Category == CharacterCategory.Streamer)
            {
                message = "唯一主播不可修改本名！";
                return false;
            }

            entry.CustomNickname = nickname != null ? nickname.Trim() : string.Empty;
            SyncBattleNames();
            message = string.IsNullOrEmpty(entry.CustomNickname)
                ? $"已恢复默认称号【{entry.BaseTitle}】。"
                : $"已为粉丝命名：【{entry.CustomNickname}】！";
            OnChanged?.Invoke();
            return true;
        }

        public bool TryToggleCharacterLock(string characterUid, out bool newLockState, out string message)
        {
            var entry = FindCharacterByUid(characterUid);
            if (entry == null) { newLockState = false; message = "未找到角色。"; return false; }

            entry.IsLocked = !entry.IsLocked;
            newLockState = entry.IsLocked;
            message = newLockState
                ? $"已为【{entry.DisplayName}】开启加锁保护（防止融合/转生误消耗）。"
                : $"已解除【{entry.DisplayName}】的加锁保护。";
            OnChanged?.Invoke();
            return true;
        }

        public bool TryPreviewFusion(string uidA, string uidB, out FanFusionPreview preview, out string reason)
        {
            var a = FindCharacterByUid(uidA);
            var b = FindCharacterByUid(uidB);
            if (!FanFusionCatalog.CanFuse(a, b, IsSafeFloor, IsInBattle, IsDeployed, out reason))
            {
                preview = null;
                return false;
            }

            preview = FanFusionCatalog.PreviewFusion(a, b);
            return preview != null;
        }

        public bool TryFuseFans(string uidA, string uidB, out RosterCharacterEntry newborn, out string message)
        {
            var a = FindCharacterByUid(uidA);
            var b = FindCharacterByUid(uidB);
            if (!FanFusionCatalog.CanFuse(a, b, IsSafeFloor, IsInBattle, IsDeployed, out message))
            {
                newborn = null;
                return false;
            }

            newborn = FanFusionCatalog.ExecuteFusion(a, b, _fusionSequence++);
            if (newborn == null)
            {
                message = "融合配方解析失败。";
                return false;
            }

            AllCharacters.Remove(a);
            AllCharacters.Remove(b);
            AllCharacters.Add(newborn);

            string tagNames = string.Empty;
            for (int i = 0; i < newborn.FusionTags.Count; i++)
            {
                if (i > 0) tagNames += " / ";
                tagNames += $"「{newborn.FusionTags[i].DisplayName}」";
            }

            message = $"★ 粉丝融合成功！诞生新粉丝【{newborn.DisplayName}】({FanMorphHelper.StageDisplayName(newborn.Stage)}) · 获得配对Tag：{tagNames}";
            OnChanged?.Invoke();
            return true;
        }

        public bool TryReincarnateFan(string uid, out string message)
        {
            var target = FindCharacterByUid(uid);
            if (!FanFusionCatalog.CanReincarnate(target, IsSafeFloor, IsInBattle, out message))
            {
                return false;
            }

            message = FanFusionCatalog.ExecuteReincarnation(target);
            if (IsDeployed(uid)) SyncBattleRosterFromSlots(preserveHpSp: false);
            OnChanged?.Invoke();
            return true;
        }

        public PairSynergySummary GetPairSummary(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SquadSlotCount)
                return default;
            return OshiResonanceResolver.EvaluateRosterPair(slotIndex, ActiveSlots[slotIndex], SupportSlots[slotIndex]);
        }

        public FormationSummary GetCurrentFormationSummary()
        {
            return BattleFormationResolver.Evaluate(Roster);
        }

        public RosterCharacterEntry GetLeadRosterEntry()
        {
            var activeList = GetActiveRosterEntries();
            if (activeList.Count == 0) return null;
            int idx = Math.Clamp(_leadHeroActiveIndex, 0, activeList.Count - 1);
            return activeList[idx];
        }

        public List<RosterCharacterEntry> GetActiveRosterEntries()
        {
            var list = new List<RosterCharacterEntry>(SquadSlotCount);
            for (int i = 0; i < SquadSlotCount; i++)
            {
                if (ActiveSlots[i] != null) list.Add(ActiveSlots[i]);
            }
            return list;
        }

        public int GetActiveSlotIndexForActiveOrder(int activeOrderIndex)
        {
            int seen = 0;
            for (int i = 0; i < SquadSlotCount; i++)
            {
                if (ActiveSlots[i] == null) continue;
                if (seen == activeOrderIndex) return i;
                seen++;
            }
            return -1;
        }

        public bool SetLeadHeroBySlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SquadSlotCount || ActiveSlots[slotIndex] == null) return false;
            int order = 0;
            for (int i = 0; i < slotIndex; i++)
            {
                if (ActiveSlots[i] != null) order++;
            }
            return SetLeadHero(order);
        }

        public void SyncBattleRosterFromSlots(bool preserveHpSp = true)
        {
            var prevByUid = new Dictionary<string, BattleUnitState>();
            if (preserveHpSp)
            {
                for (int i = 0; i < Roster.Count; i++)
                {
                    string key = Roster[i].SourceInstanceUid ?? Roster[i].UnitId;
                    if (!string.IsNullOrEmpty(key) && !prevByUid.ContainsKey(key))
                        prevByUid[key] = Roster[i];
                }
            }

            Roster.Clear();
            for (int i = 0; i < SquadSlotCount; i++)
            {
                var act = ActiveSlots[i];
                if (act == null) continue;
                var row = ActiveRows[i] == BattleRowKind.Back ? BattleRowKind.Back : BattleRowKind.Front;
                var unit = act.ToBattleUnitState(new BattleSlotCoord(row, i), i);
                if (preserveHpSp && prevByUid.TryGetValue(act.InstanceUid, out var prev))
                {
                    int deltaHp = prev.MaxHp - prev.Hp;
                    if (deltaHp > 0) unit.TakeDamage(Math.Min(unit.MaxHp - 1, deltaHp));
                    int deltaSp = prev.MaxSp - prev.Sp;
                    if (deltaSp > 0) unit.SpendSp(deltaSp);
                }
                Roster.Add(unit);
            }

            for (int i = 0; i < SquadSlotCount; i++)
            {
                var sup = SupportSlots[i];
                if (sup == null) continue;
                var unit = sup.ToBattleUnitState(new BattleSlotCoord(BattleRowKind.SupportHidden, i), i);
                Roster.Add(unit);
            }

            var activeMembers = GetActiveMembers();
            _leadHeroActiveIndex = activeMembers.Count > 0
                ? Math.Clamp(_leadHeroActiveIndex, 0, activeMembers.Count - 1)
                : 0;
        }

        public void SyncBackFromBattleResults()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                var unit = Roster[i];
                string uid = unit.SourceInstanceUid ?? unit.UnitId;
                var entry = FindCharacterByUid(uid);
                if (entry == null) continue;

                int gainedExp = unit.LastBattleExpGained;
                bool inOshi = unit.ActiveResonanceTier == OshiResonanceTier.OshiResonance;
                if (!inOshi && unit.IsHiddenSupport && unit.PairSlotIndex >= 0 && unit.PairSlotIndex < SquadSlotCount)
                {
                    inOshi = GetPairSummary(unit.PairSlotIndex).IsOshiResonance;
                }

                if (gainedExp > 0)
                {
                    entry.GrantBattleExpAndAffinity(gainedExp, inOshi);
                }
            }

            SyncBattleRosterFromSlots(preserveHpSp: true);
            PrepareRosterForBattle();
        }

        private void SyncBattleNames()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                var u = Roster[i];
                var entry = FindCharacterByUid(u.SourceInstanceUid ?? u.UnitId);
                if (entry != null) u.DisplayName = entry.DisplayName;
            }
        }

        private static string RowLabel(BattleRowKind row) => row == BattleRowKind.Front ? "前排" : "后排";

        public List<BattleUnitState> GetActiveMembers()
        {
            var list = new List<BattleUnitState>();
            for (int i = 0; i < Roster.Count; i++)
            {
                if (Roster[i].IsActiveOnField) list.Add(Roster[i]);
            }
            return list;
        }

        public List<BattleUnitState> GetHiddenSupportMembers()
        {
            var list = new List<BattleUnitState>();
            for (int i = 0; i < Roster.Count; i++)
            {
                if (Roster[i].IsHiddenSupport) list.Add(Roster[i]);
            }
            return list;
        }

        public BattleUnitState LeadHero
        {
            get
            {
                var active = GetActiveMembers();
                if (active.Count == 0) return null;
                int idx = Math.Clamp(_leadHeroActiveIndex, 0, active.Count - 1);
                return active[idx];
            }
        }

        /// <summary>
        /// Switches which party member leads the 3D exploration avatar without mutating battle turn order or stats.
        /// Explicitly allowed during both Safe Floor and locked Maze exploration.
        /// </summary>
        public bool SetLeadHero(int activeMemberIndex)
        {
            var active = GetActiveMembers();
            if (activeMemberIndex < 0 || activeMemberIndex >= active.Count) return false;
            if (_leadHeroActiveIndex == activeMemberIndex) return false;
            _leadHeroActiveIndex = activeMemberIndex;
            OnChanged?.Invoke();
            return true;
        }

        public PartyItemEntry GetItem(PartyItemKind kind)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Kind == kind) return Items[i];
            }
            return null;
        }

        public int GetQuantity(PartyItemKind kind)
        {
            var entry = GetItem(kind);
            return entry != null ? entry.Quantity : 0;
        }

        public bool ConsumeItem(PartyItemKind kind)
        {
            var entry = GetItem(kind);
            if (entry == null || entry.Quantity <= 0) return false;
            entry.Quantity--;
            OnChanged?.Invoke();
            return true;
        }

        public bool TryUseItemOutOfBattle(PartyItemKind kind, BattleUnitState target, out string message, Action onClearRadar = null)
        {
            var entry = GetItem(kind);
            if (entry == null || entry.Quantity <= 0)
            {
                message = "该道具数量不足。";
                return false;
            }

            if (kind == PartyItemKind.MintCandy)
            {
                if (target == null) { message = "请选择一名目标队友。"; return false; }
                if (target.Hp >= target.MaxHp)
                {
                    message = $"{target.DisplayName} 当前生命值已满，无需使用荧光薄荷糖。";
                    return false;
                }
                int healed = target.Heal(45);
                entry.Quantity--;
                message = $"使用「{entry.DisplayName}」，{target.DisplayName} 回复 {healed} HP！";
                OnChanged?.Invoke();
                return true;
            }

            if (kind == PartyItemKind.StardustSoda)
            {
                if (target == null) { message = "请选择一名目标队友。"; return false; }
                if (target.Sp >= target.MaxSp)
                {
                    message = $"{target.DisplayName} 当前 SP 已满，无需使用星尘电波水。";
                    return false;
                }
                int before = target.Sp;
                target.RecoverSp(15);
                int gain = target.Sp - before;
                entry.Quantity--;
                message = $"使用「{entry.DisplayName}」，{target.DisplayName} 回复 {gain} SP！";
                OnChanged?.Invoke();
                return true;
            }

            // SmokeFlare in exploration clears radar danger buildup
            entry.Quantity--;
            onClearRadar?.Invoke();
            message = $"投掷「{entry.DisplayName}」，周围异常电波干扰消散，雷达警戒已重置！";
            OnChanged?.Invoke();
            return true;
        }

        public void PrepareRosterForBattle()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                Roster[i].PrepareForNewBattle();
            }
        }

        public void RecoverAfterDefeat()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                Roster[i].RestoreFull();
            }
            OnChanged?.Invoke();
        }

        public void NotifyChanged()
        {
            OnChanged?.Invoke();
        }
    }
}
