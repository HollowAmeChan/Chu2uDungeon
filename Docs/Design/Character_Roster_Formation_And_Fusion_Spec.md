# Chu2uDungeon — 安全楼层编队锁定、4+4 主战/助战配对、主播/粉丝双体系与粉丝融合 Tag 系统设计规范

> **文档状态**：权威设计规范 v1.1（已对齐 [World_And_System_Glossary.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/World_And_System_Glossary.md) 与 [UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md)）  
> **适用范围**：`Chu2uDungeon` Unity `6000.3.15f1` 原生 URP `17.3.0`（WebGL2 GLES3x 目标）  
> **术语收口说明**：按官方术语库 v1.0，对外 UI 文案与文档统一使用 **数字空间、硬币、安全楼层、出战位、助战位、应援、转生、融合、变异Tag、变异种**（部分早期 C# 内部类型名如 `OshiResonanceResolver` 保留向后兼容）。

---

## 1. 系统设计总览与四大支柱

本系统将《世界树迷宫》的**安全据点整备 ↔ 迷宫冒险不可逆风险感**与《鲁弗兰的地下迷宫》的**人偶结魂 1 对 1 助战配对**深度融合至 VirtuaReal 28 期生同人世界观，确立以下四大系统支柱：

1. **安全楼层（`IsSafeFloor`）与迷宫锁阵规则**：用一等公民字段 `bool IsSafeFloor` 驱动整备解锁与迷宫锁阵状态机，支持 `0F 羽啾卧室` 及未来任意中继安全区（如 `5F 茶水间`）。
2. **4+4 鲁弗兰式主战/助战 1 对 1 配对 + 推活共鸣（Oshi Resonance）**：4 个出战槽与 4 个隐藏助战槽严格一一绑定；主播与粉丝自由混编且主播全库/全队唯一；同阵营应援触发高倍率「推活共鸣」，随「应援亲密度 `OshiAffinity`」动态放大。
3. **主播 vs 粉丝双体系数据模型**：区分唯一核心主角（`Streamer`：羽啾 / 小松绿 / 枝堇）与复数深度养成个体（`Fan`：宇宙猫 / 叶绿素 / 小粉螈及融合变体），覆盖形态变体、个体锁、性格词条、灵魂转生、饰品预留与亲密度成长。
4. **粉丝融合配对梗 Tag 与专属变体引擎**：双亲融合继承资质/技能/词条，依据配方库生成**带真实被动数值的趣味配对梗 Tag**，命中特殊配方更可直接诞生**专属融合变体粉丝**（直接对应实机 3D Prefab）。

---

## 2. 安全楼层（`IsSafeFloor`）与迷宫锁定状态机

### 2.1 一等公民楼层字段定义
禁止在业务逻辑中硬编码楼层索引或据点坐标。楼层数据 `DungeonFloorAsset` 与运行时模型 `DungeonFloorModel` 统一声明：

| 字段名 | 类型 | 说明 | 当前楼层配置示例 |
| :--- | :--- | :--- | :--- |
| `IsSafeFloor` | `bool` | 是否为安全整备楼层 | `0F 羽啾卧室` = `true`；`1F 公司异常走廊` = `false`；`2F 植物园/实验室` = `false`；未来 `5F 茶水间` = `true` |
| `BiomeTheme` | `DungeonBiomeTheme` | 楼层美术主题（解耦场景构建与楼层索引） | `BedroomSafe` / `OfficeSignalAtrium` / `ViridisBioWing` / `RelayLounge` |
| `DangerLevel` | `int` (`0..5`) | 遇敌雷达增速；安全楼层固定为 `0` | `0F` = `0`；`1F` = `1`；`2F` = `2` |

### 2.2 状态机转换流

```mermaid
stateDiagram-v2
    [*] --> SafeFloorFree : 启动游戏进入 0F 羽啾卧室 (IsSafeFloor=true)
    SafeFloorFree --> ExpeditionLocked : 踏入 IsSafeFloor=false 楼层 (1F/2F) / 自动锁定当前 4+4 阵容
    ExpeditionLocked --> SafeFloorFree : 回到任意 IsSafeFloor=true 安全楼层 / 自动解锁编队与融合
    ExpeditionLocked --> InBattleLocked : 触发遇敌 / 进入 CTB 战斗
    InBattleLocked --> ExpeditionLocked : 战斗胜利或撤退返回迷宫探索
    InBattleLocked --> SafeFloorFree : 战败回城或切回安全楼层
```

### 2.3 三态交互权限矩阵

| 交互操作 | 安全楼层 (`IsSafeFloor=true`) | 异常迷宫探索 (`IsSafeFloor=false`, 非战斗) | 战斗中 (`InBattle=true`) | UI 反馈规范 |
| :--- | :---: | :---: | :---: | :--- |
| **查看全角色总览（主播/粉丝筛选、3D旋转预览）** | 允许 | 允许（只读检视，不可上阵替换） | 仅查看己方 8 人详情 | 迷宫态提示「仅安全楼层可调整仓库成员」 |
| **查看全部 8 人（4 主战 + 4 助战）属性/技能/共鸣** | 允许 | 允许 | 允许 | 4+4 配对卡完整展示 EXP 与共鸣详情 |
| **更换主战槽 / 助战槽角色（与仓库互换/卸下）** | **允许** | **严格禁止** | **严格禁止** | 助战槽与替换按钮显示「迷宫锁定」锁标并置灰 |
| **主战位 ↔ 助战位互换** | **允许** | **严格禁止** | **严格禁止** | 禁止助战角色入场或主战撤入助战 |
| **粉丝融合 / 灵魂转生** | **允许** | **严格禁止** | **严格禁止** | 融合/转生入口标注「仅安全楼层开放」 |
| **切换 3D 走图领队（快捷键 `1~4` / 点击设领队）** | **允许** | **允许**（不改战斗属性与顺序） | 禁止 | HUD 与队伍卡实时切换领队亮框与 3D 小人 |
| **调整 4 名出战位的前/后排站位** | **允许** | **允许**（助战槽严格锁死跟随对应主战槽） | 禁止 | 允许动态切换「星猫护卫阵」「电波尖锋阵」等阵型 |
| **自定义粉丝昵称 / 切换加锁保护 `IsLocked`** | **允许** | 允许（安全防误删锁可随时开关） | 禁止 | 防止融合误吞 |
| **使用背包消耗品** | 允许 | 允许 | 允许（消耗当前行动回合） | 无缝复用 `PartyInventoryModel` |

---

## 3. 4+4 鲁弗兰式主战/助战配对与推活共鸣（Oshi Resonance）

### 3.1 槽位拓扑与约束规则
玩家探索阵容固定由 **4 对配对单元**（`pairIndex ∈ {0, 1, 2, 3}`）构成，总计最多 **8 名上阵单位**：
- **主战槽 `Active[i]`**：占据战场格子 `BattleRowKind.Front` 或 `BattleRowKind.Back`（`Column = i` 或对应战斗列）。
- **助战槽 `Support[i]`**：位于隐藏位 `BattleRowKind.SupportHidden`（`Column = i`），**与 `Active[i]` 严格 1 对 1 绑定**，不占战场 3D 格位，但在战斗中实时生效并共享全额结算奖励。
- **混编与唯一约束**：
  1. **自由混编**：任意主播（`Streamer`）或粉丝（`Fan`）均可编入 `Active[i]` 或 `Support[i]`（支持全粉丝队、主播+粉丝、双主播互为助战等）。
  2. **主播唯一铁律**：同一 `StreamerArchetypeId`（如 `chu2u` / `komatsu` / `sumire`）在全角色库中唯一存在，且在 8 个上阵槽位中最多出现 1 次（尝试重复部署时自动拦截或提示改为移动位置）。
  3. **粉丝复数允许**：粉丝依据唯一 `InstanceUid` 区分个体，允许同时上阵多只不同个体的宇宙猫、叶绿素或小粉螈。

### 3.2 定向属性转嫁与推活共鸣公式

设配对槽 `i` 的主战单位为 $A_i$、助战单位为 $S_i$（若为空槽则无加成）：

#### (1) 基础定向属性转嫁（Base Directed Transfer）
助战单位 $S_i$ 按自身属性与助战转嫁系数，向其绑定的 $A_i$ 提供定向实数增量（而非全队均摊扁平数值）：

$$\Delta \text{HP}_i = \text{Round}\left(S_i.\text{MaxHP} \times (0.14 + S_i.\text{TransferHpPct}) \times M_{\text{res}, i}\right)$$
$$\Delta \text{ATK}_i = \text{Round}\left(S_i.\text{ATK} \times (0.16 + S_i.\text{TransferAtkPct}) \times M_{\text{res}, i}\right)$$
$$\Delta \text{DEF}_i = \text{Round}\left(S_i.\text{DEF} \times (0.15 + S_i.\text{TransferDefPct}) \times M_{\text{res}, i}\right)$$
$$\Delta \text{SPD}_i = \text{Round}\left(S_i.\text{SPD} \times (0.12 + S_i.\text{TransferSpdPct}) \times M_{\text{res}, i}\right)$$

> 此外，助战融合 Tag 与词条中自带的定向加成（如 `+10% 信号攻`、`+2 SP/回合`）也会一并注入 $A_i$（或全队光环字段），且 $S_i$ 携带的 **`SupportGrantedSkill` 直接解锁给绑定的 $A_i$ 使用**。

#### (2) 推活共鸣倍率 $M_{\text{res}, i}$ 判定树

| 判定优先级 | 配对关系 | 共鸣名称 | 倍率公式 | 说明 |
| :---: | :--- | :--- | :--- | :--- |
| **1** | **同阵营 主播 × 粉丝**（含融合粉丝 `SecondaryFaction` 匹配） | **本命推活共鸣** | $M_{\text{res}} = 1.50 + 0.01 \times \text{Affinity} + B_{\text{oshiTag}}$ | `Affinity=0` 即享 **1.50×**，`Affinity=100` 高达 **2.50×**；叠加「纯血应援王」等 Tag 可突破 **2.85×**！ |
| **2** | **双主播搭档**（`Streamer × Streamer`） | **联动特番共鸣** | $M_{\text{res}} = 1.35 + 0.003 \times \text{Affinity}$ | 两位不同主播互为助战，形成跨直播间联动加成 |
| **3** | **同阵营 粉丝 × 粉丝** | **应援团共振** | $M_{\text{res}} = 1.22 + 0.004 \times \text{Affinity}$ | 同推粉丝互相打气，提升稳定转嫁收益 |
| **4** | **跨阵营组合**（无主/副阵营匹配） | **常规助战** | $M_{\text{res}} = 1.00$ | 仍享受基础定向属性转嫁与助战技共享 |

#### (3) 战后结算（EXP 与应援亲密度）
- 战斗胜利时，所有存活主战单位与 **全部 4 名助战单位** 均获得 **100% 全额经验值**。
- 每次战斗胜利，参战（含助战）的粉丝均提升应援亲密度 `OshiAffinity`：**常规上阵 `+3`，处于「本命推活共鸣」配对中 `+5`**（上限 `100`）。

### 3.3 前/后排阵型协同规则
迷宫非战斗期间允许随时调整 4 名出战位的前排（`Front`）/ 后排（`Back`）站位（各自助战严格锁死跟随），实时触发以下阵型：

| 阵型 ID | 阵型名称 | 触发条件 | 战术效果 |
| :--- | :--- | :--- | :--- |
| `LoneSpyResonance` | **单骑间谍共鸣** | 总出战存活人数 $= 1$ | 独战全属性 $+25\%$，前排承伤 $-20\%$ |
| `AllOutRush` | **全员突击阵** | 前排人数 $\ge 3$ | 全队物理攻击 $+22\%$ |
| `CosmicAegis` | **星猫护卫阵** | 前排 $\ge 2$ 且 后排 $\ge 1$ | 前排承伤 $-20\%$ · 后排每回合 $+2\text{ SP}$ |
| `SignalSpearhead` | **电波尖锋阵** | 前排 $\ge 1$ 且 后排 $\ge 2$ | 后排电波技 $+18\%$ · 全队速度 $+15\%$ |
| `FreeFormation` | **自由散阵** | 其余布局 | 标准均衡站位 |

---

## 4. 主播 vs 粉丝双体系数据 Schema

### 4.1 角色分类总览 (`CharacterCategory`)

```text
RosterCharacterEntry (统一角色实体)
├── InstanceUid : string                // 全局唯一实例 ID（主播固定如 "streamer_chu2u"；粉丝为唯一 UUID）
├── Category : CharacterCategory        // Streamer (主播·唯一) | Fan (粉丝·复数)
├── StreamerArchetypeId : string        // 仅 Streamer 有效："chu2u" | "komatsu" | "sumire"
├── Faction : StreamerFaction           // 主阵营：Chu2u | Viridis | Sumire | Hybrid
├── SecondaryFaction : StreamerFaction? // 跨阵融合粉丝拥有的第二共鸣阵营
├── SpeciesFamily : FanSpeciesFamily    // None | CosmicCat | Chlorophyll | PinkAxolotl | HybridChimera
├── MorphVariant : FanMorphVariant      // 精确映射 3D Prefab 与立绘变体（见 4.3 映射表）
├── Stage : GrowthStage                 // Streamer | Baby (幼年) | Adult (成年) | SpecialVariant (融合专属变体)
├── BaseTitle : string                  // 标准称号（如 "薄荷宇宙猫"）
├── CustomNickname : string             // 粉丝自定义昵称（留空则显示 BaseTitle）
├── IsLocked : bool                     // 加锁保护：锁定后禁止在融合/转生中被消耗
├── Level : int / TotalExp : int        // 等级与累计经验（升级依 Aptitude 与 Personality 成长）
├── Aptitude : float                    // 资质系数（基础 1.00，转生/融合最高可成长至 1.80）
├── ReincarnationCount : int            // 灵魂转生次数
├── OshiAffinity : int                  // 应援亲密度 (0..100)
├── Personality : FanPersonality        // 性格：决定成长倾向与专属口癖
├── Traits : List<FanTraitData>         // 随机特质词条（区分 Combat 主战 / Support 助战）
├── FusionTags : List<FanFusionTag>     // 粉丝融合配对梗 Tag（携带真实战斗/助战被动）
└── EquippedAccessory : AccessorySlotData // 预留饰品槽位（名称 / 描述 / 附加属性）
```

### 4.2 三位唯一主播档案（`CharacterCategory.Streamer`）

| ArchetypeId | 姓名 | 所属阵营 | 初始定位 & 专属技能组 | 专属 3D Prefab |
| :--- | :--- | :--- | :--- | :--- |
| `chu2u` | **羽啾 (Chu2u)** | `Chu2u` | 全能电波突击手：应援棒连击 / 猫耳电波扫射 / 外星天线穿透 / 直播间应援盾 | `PF_Unit_Chu2u.prefab` |
| `komatsu` | **小松绿 (KomatsuMidori)** | `Viridis` | 植物科研支援&治疗：芽叶挥击 / 光合复苏波 / 温室孢子矩阵 / 科研守护盾 | `PF_Unit_KomatsuMidori.prefab` |
| `sumire` | **枝堇 (Sumire)** | `Sumire` | 高速深渊电波游击：紫藤突刺 / 深渊夜曲扫射 / 洞穴暗影穿刺 / 暮蓝帷幕 | `PF_Unit_Sumire.prefab` |

### 4.3 粉丝形态变体与 3D Prefab 全映射表

| `FanMorphVariant` | 所属种族 (`SpeciesFamily`) | 形态阶段 (`GrowthStage`) | 默认阵营 | 实机 3D Prefab 映射 |
| :--- | :--- | :--- | :--- | :--- |
| `CosmicCatGreen / Blue / Yellow / Purple / Red` | `CosmicCat` | `Adult` | `Chu2u` | `PF_Mascot_CosmicCat_{Color}.prefab` |
| `CosmicCatGhostWave` | `CosmicCat` | `SpecialVariant` | `Chu2u` | `PF_Mascot_CosmicCat_GhostWave.prefab` |
| `ChlorophyllStandard` | `Chlorophyll` | `Adult` | `Viridis` | `PF_Mascot_Chlorophyll_Standard.prefab` |
| `ChlorophyllEmoDark` | `Chlorophyll` | `Adult` | `Viridis` | `PF_Mascot_Chlorophyll_EmoDark.prefab` |
| `ChlorophyllGoldenSprout` | `Chlorophyll` | `SpecialVariant` | `Viridis` | `PF_Mascot_Chlorophyll_GoldenSprout.prefab` |
| `ChlorophyllMossBoss` | `Chlorophyll` | `SpecialVariant` | `Viridis` | `PF_Mascot_Chlorophyll_MossBoss.prefab` |
| `PinkAxolotlHatchEggSakura` | `PinkAxolotl` | `Baby` | `Sumire` | `PF_Mascot_PinkAxolotl_HatchEgg_SakuraPink.prefab` |
| `PinkAxolotlBabySakura / Lavender` | `PinkAxolotl` | `Baby` | `Sumire` | `PF_Mascot_PinkAxolotl_Baby_{Variant}.prefab` |
| `PinkAxolotlAdultSakura / Lavender / InkNight` | `PinkAxolotl` | `Adult` | `Sumire` | `PF_Mascot_PinkAxolotl_Adult_{Variant}.prefab` |
| `PinkAxolotlAdultCherryBoss` | `PinkAxolotl` | `SpecialVariant` | `Sumire` | `PF_Mascot_PinkAxolotl_Adult_CherryBoss.prefab` |

### 4.4 性格（`FanPersonality`）与随机特质词条（`FanTraitData`）
- **六大粉丝性格**：
  1. `Electrowave`（电波亢奋）：SPD/ATK 成长 $+8\%$，口癖「哔哔！信号满格！」
  2. `SlackOff`（摸鱼摆烂）：HP/DEF 成长 $+6\%$，口癖「先躺一会儿再打call……」
  3. `ZealousOshi`（狂热单推）：助战转嫁 $+4\%$，推活共鸣亲密度需求减半，口癖「今天也要全肯定！」
  4. `GentleCare`（温柔奶妈）：SP/HP 成长 $+8\%$，助战回血/回蓝加成，口癖「喝口星尘水再继续吧~」
  5. `AbyssalCalm`（深渊冷面）：DEF/ATK 成长 $+6\%$，口癖「……波动已锁定。」
  6. `ResearchNerd`（科研狂人）：SP/SPD 成长 $+7\%$，口癖「记下来记下来，这是新样本！」
- **随机特质词条分类**：
  - `ActiveCombat`（主战型）：如「荧光棒挥舞大师 (+8% 攻)」「弹幕闪避体质 (+10% 速)」「厚实果冻躯 (+12% HP)」
  - `SupportCovenant`（助战型）：如「前排打call应援 (+6% 助战攻转嫁)」「远程信号增幅 (+6% 助战HP转嫁)」「不眠直播间守护 (+4% 全维助战转嫁)」

### 4.5 灵魂转生（Soul Reincarnation）
- **条件**：身处 `IsSafeFloor == true`、对象为 `Fan`、未被加锁 `IsLocked == false`、当前未锁在战斗中。
- **效果**：
  - `ReincarnationCount += 1`
  - `Aptitude = min(1.80, Aptitude + 0.12)`
  - 保留全部 `FusionTags`、已习得技能与 `OshiAffinity`
  - 重置 `Level = 1, TotalExp = 0` 重新高资质成长；若原本为 `Baby` 形态，转生后自动进化为对应阵营 `Adult` 形态。

---

## 5. 粉丝融合配方表与趣味梗配对 Tag 库

### 5.1 融合安全守卫与继承公式
1. **前置校验**：
   - 必须处于安全楼层 (`IsSafeFloor == true`)；
   - 双亲均为 `CharacterCategory.Fan` 且互异 (`A.InstanceUid != B.InstanceUid`)；
   - 双亲均未开启防误吞锁 (`!A.IsLocked && !B.IsLocked`)；
   - 双亲当前均未占着 4+4 探索队列槽位（避免出现悬空槽位；UI 提示「已上阵，请先从编队台卸下」）。
2. **属性与继承算法**：
   - `Child.Level = max(1, (A.Level + B.Level) / 2 + 1)`
   - `Child.Aptitude = clamp(max(A.Aptitude, B.Aptitude) + 0.08f, 0.95f, 1.80f)`
   - `Child.OshiAffinity = clamp(max(A.OshiAffinity, B.OshiAffinity) + 12, 0, 100)`
   - **基础六维**：取双亲较高值 × `0.62` + 均值 × `0.48`，再乘以新生资质加成。
   - **技能池**：合并双亲 `CombatSkills`（去重保留最多 4 技）；助战共享技优先继承高稀有度技能。
   - **词条与 Tag**：继承双亲部分词条（最多 3 条），并写入当前配方生成的**核心配对梗 Tag**（新诞生粉丝最多保留 3 条融合 Tag，最新配方 Tag 置顶）。

### 5.2 完整融合配方与趣味梗配对 Tag 表

| 配方分类 | 双亲种族 / 形态条件 | 产物专属变体名 & 3D 模型 | 触发配对梗 Tag | 真实被动效果（主战/助战均生效） | 梗文案 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **跨推融合 I** | `宇宙猫 × 叶绿素` | **绿藻电波猫**<br>(`CosmicCatGhostWave` / `ChlorophyllGoldenSprout`) | **光合电波体**<br>**摸鱼科研猫** | 信号攻 `+10%` · 每回合 `+2 SP`<br>速度 `+8%` · 助战转嫁 `+4%` | 「白天晒太阳光合作用，晚上帮羽啾调天线信号！」<br>「一边在实验室偷吃培养液，一边在弹幕刷摸鱼表情包。」 |
| **跨推融合 II** | `宇宙猫 × 小粉螈` | **星渊果冻螈**<br>(`PinkAxolotlAdultLavender` / `CosmicCatGhostWave`) | **星尘深渊螈**<br>**果冻贴贴怪** | 防御 `+14%` · 最大HP `+12%`<br>推活共鸣 `+20%` · 治疗效能 `+12%` | 「能把宇宙电波吸进粉色外鳃里缓冲成 QQ 弹保护罩。」<br>「外星果冻与深海两栖类的终极软萌贴贴！」 |
| **跨推融合 III** | `叶绿素 × 小粉螈` | **苔藓睡睡螈**<br>(`ChlorophyllMossBoss` / `PinkAxolotlAdultCherryBoss`) | **湿地苔藓螈**<br>**阴郁双倍叠加** | 最大HP `+15%` · 每回合缓回 `5% HP`<br>攻击 `+14%` · 助战转嫁 `+5%` | 「头上长着嫩芽，背上盖着水草，在温室泥塘里能睡到下个版本。」<br>「小松绿科研焦虑 × 枝堇深渊低气压 = 社恐爆发威力翻倍！」 |
| **同族高阶 I** | `宇宙猫 × 宇宙猫`<br>（异色互融 / 含幽灵幻波猫） | **星尘幻波猫**<br>(`CosmicCatGhostWave`) | **纯血应援王**<br>**弹幕共振炉** | **羽啾阵营推活共鸣 `+35%`**<br>攻击 `+10%` · 速度 `+10%` | 「五色荧光棒同频挥舞，外星直播间人气榜直接断层第一！」 |
| **同族高阶 II** | `叶绿素 × 叶绿素`<br>（含忧郁黑化 / 黄金芽） | **苔藓领主肥鸡** / **黄金圣芽肥鸡**<br>(`ChlorophyllMossBoss` / `ChlorophyllGoldenSprout`) | **温室霸主肥鸡** | 防御 `+18%` · **小松绿阵营推活共鸣 `+35%`** | 「兼具阴郁黑化与黄金芽资质，温室里最肥最能抗的那一只！」 |
| **同族高阶 III** | `小粉螈 × 小粉螈`<br>（含墨夜/樱粉跨态） | **绯樱深渊螈** / **墨夜深渊螈**<br>(`PinkAxolotlAdultCherryBoss` / `PinkAxolotlAdultInkNight`) | **深渊霓虹螈** | 速度 `+16%` · **枝堇阵营推活共鸣 `+35%`** | 「从蛋壳一路熬夜进化成绯樱夜行态，枝堇最信赖的深渊搭档！」 |
| **同族常规/进阶** | 同族其余任意两只粉丝 | 继承或由 `Baby` 晋升 `Adult` | **单推天花板** | 对应本命阵营推活共鸣 `+28%` · 助战转嫁 `+5%` | 「哪怕变成同一只也要叠在一起发弹幕应援！」 |
| **通用保底** | 任意未命中上述特例组合（如融合混合种二次融合） | 继承主亲代变体并延续双亲阵营 | **跨推联名粉** / **DD 博爱粉** | 攻击 `+8%` · 助战全维转嫁 `+4%` | 「谁说只能单推一个？全都要才是同人战队的浪漫！」 |

---

## 6. UI/UX 交互与极简灰框调试优先规范（UI 终期再迭代视觉）

### 6.1 视觉基调（详见 [UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md)）
- **开发期采用极简灰框调试 Fallback**：保留干净的数据绑定底子与完整交互闭环，视觉统一简化为中性灰阶扁平矩形底板（`#1E2024` / `#272A30`）+ `1px` 细边（`#4B505A`）+ 朴素灰色按钮 + 清晰 `Zpix` 文字，停止提前堆砌炫彩/斜切装饰皮肤，待核心玩法全部稳定后统一做终期 UI 美术换皮。
- **文本统一对齐官方术语库**：`出战位`、`助战位`、`应援`、`安全楼层`、`迷宫锁定`、`转生`、`融合`、`变异Tag`、`变异种`、`硬币`、`数字空间`。

### 6.2 探索 HUD 升级（`DungeonExplorationHud`）
- **楼层与锁阵状态徽标**：右上小地图与顶部栏实时显示当前楼层名称 + `[安全区 · 自由编队]`（亮青柠）或 `[迷宫锁定 · 4+4]`（琥珀红）。
- **快捷 `1~4` 切领队**：在探索中（非战斗/非输入备注/未打开面板），按数字键 `1~4` 一键切换 3D 走图领队至对应出战槽位角色（同步替换 `Hero` 实机 3D Prefab，例如切换到小松绿、枝堇、宇宙猫、叶绿素、小粉螈）。

### 6.3 一体化角色整备模态窗（`PartyMenuController`）线框

```text
+-----------------------------------------------------------------------------------+
| [●] CHU2U OS // 小队编成 · 角色总览 · 粉丝融合        [4+4编队][角色总览][背包][关闭] |
+-----------------------------------------------------------------------------------+
| 状态条: [安全楼层 0F · 自由编队解锁] 或 [迷宫锁定 1F · 仅允许切领队/调站位/看详情]    |
| 阵型: 星猫护卫阵 (前排减伤20%·后排+2SP/T)  |  推活共鸣连携: ×2  |  快捷提示       |
+-----------------------------------------------------------------------------------+
|  (Tab 1: 4+4 编队台 — 4 列 1 对 1 主战/助战斜切破框配对卡片)                         |
|  +-----------------+   +-----------------+   +-----------------+   +-------------+ |
|  | [前] 羽啾  ★领队 |   | [前] 薄荷宇宙猫  |   | [后] 天蓝宇宙猫 |   | [后] 柠檬猫 | |
|  |  HP/SP 斜切条   |   |  HP/SP 斜切条   |   |  HP/SP 斜切条   |   | HP/SP       | |
|  | [设领队][前后排] |   | [设领队][前后排] |   | [设领队][前后排] |   | [设][前后]  | |
|  | [替换角色/卸下]  |   | [替换角色/卸下]  |   | [替换角色/卸下]  |   | [替换/卸下] | |
|  +--------+--------+   +--------+--------+   +--------+--------+   +------+------+ |
|           | ★推活共鸣 1.85×     | 常规助战 1.0×       | 常规助战 1.0×      | 常规 1.0×
|  +--------v--------+   +--------v--------+   +--------v--------+   +------v------+ |
|  | 助战: 薰衣草猫   |   | 助战: 珊瑚猫     |   | 助战: 叶绿素     |   | 助战: 樱粉螈 | |
|  | 亲密35 | +ATK/HP |   | 亲密20 | +HP/DEF|   | 亲密18 | +DEF/SP|   | 亲密22|+SPD | |
|  | [详情] [换助战🔒]|   | [详情] [换助战🔒]|   | [详情] [换助战🔒]|   | [详情][换🔒] | |
|  +-----------------+   +-----------------+   +-----------------+   +-------------+ |
+-----------------------------------------------------------------------------------+
```

```text
+-----------------------------------------------------------------------------------+
|  (Tab 2: 全角色总览 & 养成 — 左栏分类筛选列表 + 右栏斜切破框详情 & 实时 3D 预览窗)   |
|  筛选: [全部][主播(唯一)][粉丝(复数)]  | [全阵营][羽啾推][小松绿推][枝堇推] | [融合Tag] |
|  +-------------------------------+   +-----------------------------------------+ |
|  | > 羽啾      [主播·唯一] 主战#1 |   | [2D破框立绘 / 3D拖拽旋转预览窗 切换]      | |
|  |   小松绿    [主播·唯一] 仓库   |   | 名称/昵称  [🔒加锁]  [转生]  [粉丝融合]   | |
|  |   枝堇      [主播·唯一] 仓库   |   | 阵营/形态/性格/亲密度/资质/转生次数       | |
|  |   薄荷宇宙猫 [粉丝·成年] 主战#2 |   | 六维数值条 + 助战转嫁预览 + 饰品槽预留     | |
|  |   黄金芽肥鸡 [粉丝·变体] 🔒    |   | 词条与融合梗 Tag 徽章:                     | |
|  |   ... (ScrollRect 滚动列表)    |   |  【光合电波体】信号攻+10% · 每回合+2SP     | |
|  +-------------------------------+   +-----------------------------------------+ |
+-----------------------------------------------------------------------------------+
```

- **高一档精度像素 3D 预览窗（`RosterStudioPreviewController`）**：
  - 独立离屏棚拍舞台（位于世界坐标 `(0, 820, 0)`，与主迷宫零交集），注册为 `IPixelCameraSource`（`PixelCameraRegistry`）；
  - 使用正交微俯视摄影机 + **`FilterMode.Point` 无 MSAA 低分像素画布（`136×152 px`，等效精度约 `~86~97 px/m`，比主世界 `53 px/m` 高约 `1.6×`）**，同步启用 4 阶 Toon 与实验 E 四档内描边（人形深墨内线 / 宇宙猫亮白果冻轮廓 / 粉丝柔彩轮廓），彻底消除高清 3D 预览对像素风格的割裂感；
  - 支持鼠标拖拽旋转与 `12 FPS` 离散量化自转，完整复用项目真实 3D Prefab（含主播与全部粉丝形态/变异种）；模态窗关闭时停止渲染，**零后台 GPU 消耗**。

---

## 7. 验收测试矩阵（EditMode + PlayMode 实机截图）

1. **安全楼层锁定测试**：`IsSafeFloor = true` 允许全部编队/替换/融合；切换至 `IsSafeFloor = false` 后自动锁定 8 人阵容，助战入场/出战撤出/仓库换人/融合全部被拒绝并返回明确提示。
2. **迷宫探索允许项测试**：迷宫锁定状态下仍可 `1~4` 切换 3D 领队、非战斗切换前/后排（联动更新阵型但助战槽锁死绑定）、查看全部 8 人详情。
3. **主播唯一与防重测试**：同一 `StreamerArchetypeId` 在 8 槽位中最多出现 1 次；跨槽位替换自动拦截或提示唯一约束。
4. **1 对 1 助战转嫁与推活共鸣测试**：绑定同阵营主播与粉丝触发高倍率「本命推活共鸣」，随 `OshiAffinity` 提升而放大；战后助战同步获得 EXP 与亲密度成长；旧版 `CreateDefaultPlayerSquad` 与现有测试保持 100% 兼容。
5. **粉丝融合配对 Tag 与防误吞测试**：验证 `宇宙猫×叶绿素`、`宇宙猫×小粉螈`、`叶绿素×小粉螈`、`同族高阶` 命中专属变体与梗 Tag 效果；验证 `IsLocked == true` 与已上阵单位被严密拦截。
6. **PlayMode 实机截图验收**：在 `0F` 安全楼层（自由编队 / 角色分类总览 / 3D 旋转预览 / 粉丝融合实机弹出）与 `1F` 异常迷宫（锁阵状态 / `1~4` 切领队 / 查看 8 人配对）截取高清实机截图并核验无报错、无乱码。
