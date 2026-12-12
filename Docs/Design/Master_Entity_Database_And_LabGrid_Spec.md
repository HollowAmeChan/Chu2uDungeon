# Chu2uDungeon 全项目统一实体主数据库、永久 ID 契约与可横扩检校场设计规范（Spec v1.0）

> **生效状态**：权威数据与检校架构基准（SSOT v1.0）  
> **覆盖范围**：全项目角色/独立衣装、怪物/粉丝、武器、道具四大基础数据库；`PixelStabilityLab` Zone 1 / Zone 2 横向可扩展标准网格与无干扰地板铭牌；Zone 4 演播台、Zone 5 自由沙盒及 Lab/Sandbox 全套 UI/UX 数据驱动改造。  
> **关联文档**：[World_And_System_Glossary.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/World_And_System_Glossary.md) · [Character_Roster_Formation_And_Fusion_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Character_Roster_Formation_And_Fusion_Spec.md) · [Character_Signature_Weapon_And_Prop_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Character_Signature_Weapon_And_Prop_Spec.md) · [PixelLab_FreeSandbox_Architecture_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/PixelLab_FreeSandbox_Architecture_Spec.md)

---

## 一、核心设计原则

1. **变体衣装全部独立为「新人」**：
   - 每套衣装都是仓库、编队、养成与检校场中的**独立实体（`entityId`）**，允许分别养成、允许同人多套衣装同时编入同一支 8 人探索小队（增加养成深度与配队乐趣）。
   - 同时保留共享的 **人物本体键（`personaId`）**，专门用于：
     1. **粉丝 / 怪物归属与同推应援**：所有粉丝/怪物通过 `affiliatedPersonaId` 引用主播本体键，无论该主播后续新增多少套衣装，应援与保底归属永远不断链；
     2. **未来「过继状态」养成继承**：校验同 `personaId` 下的跨衣装养成状态过继（已预留 `ITM_SPEC_ADOPTION_CERT` 过继凭证道具占位）；
     3. **Lab / 演播台 / 自由沙盒同人物衣装一键对比切换**。
2. **稳定一次定死、永不改主键**：
   - 主流固定箱（如 VirtuaReal → `VR` / `MAIN`）使用明确企划码与期数；
   - 个人势或现实企划可能发生变动的小箱/隐藏角色（`丢丢不丢丢`、`不响嚯啦`、`久远澪` / `小澪`）在永久主键中统一使用稳定占位 **`NONE_NONE_00`**，永不因外部企划变更破坏存档、字典与测试；真实企划展示名（如 `纸片人计划`、`个人势`）存放在可随时更新的 `displayProjectLabel` 与 `tags[]` 中。
3. **单一真相源（SSOT）+ 旧 ID 零破坏兼容**：
   - 全项目统一维护单一主库资产 **`Assets/_Project/Data/Database/GameMasterDatabase.asset`**（由 `GameMasterDatabaseBuilder` 权威生成）；
   - 所有查询接口（角色、怪物/粉丝、武器、道具、Lab 展位目录）均支持 **`永久 ID` 与 `legacyIds[]` 双键 O(1) 字典查找**，确保既有存档、沙盒预设（`preset_showcase_party.json`）、武器绑定与全部单元测试 100% 兼容。

---

## 二、永久 ID 编码契约（Long-Term ID Contract）

### 2.1 四大主表 ID 格式

| 主表 | 主键格式 | 段数 | 示例 | 说明 |
| :--- | :--- | :---: | :--- | :--- |
| **人物本体键** (`personaId`) | `<TIER>_<PROJ>_<SUB>_<GEN>_<PERSONA>` | 5 段 | `STD_VR_MAIN_28_CHU2U`<br>`SP_NONE_NONE_00_KUONREI` | `TIER ∈ {STD, SP}`；`GEN` 两位补零（无期数填 `00`） |
| **独立角色/衣装** (`entityId`) | `<personaId>_<COSTUME>` | 6 段 | `STD_VR_MAIN_27_HAZEL_BASE`<br>`STD_VR_MAIN_27_HAZEL_NAVY` | 全游戏角色唯一主键；新增衣装仅追加新 `<COSTUME>`，不动旧 ID |
| **怪物 / 粉丝** (`monsterId`) | `MON_<SPECIES>_<VARIANT>` | 3 段+ | `MON_COSMICCAT_GREEN`<br>`MON_MANQU_GIANT_CHERRYBOSS` | 带 `affiliatedPersonaId`：非空 = 粉丝（可按主播反查保底），空 = 野生怪物 |
| **武器** (`weaponId`) | `WPN_<CODE>` | 2 段+ | `WPN_COSMICCAT_PILLOW`<br>`WPN_KAGURASUZU` | 含 `legacyWeaponId`、`ownerPersonaIds[]`、`ownerEntityIds[]` |
| **道具** (`itemId`) | `ITM_<CAT>_<CODE>` | 3 段+ | `ITM_CONS_SIGNAL_SODA`<br>`ITM_SPEC_ADOPTION_CERT` | `CAT ∈ {CONS, MAT, KEY, ACC, SPEC}`，预留完整背包/养成/过继接口 |

### 2.2 全量 24 套已实装角色永久 ID 总表

| 永久 `entityId` | `personaId` | 展示名 | 衣装名 | 展示企划 | 旧兼容 ID (`legacyIds`) | 绑定 Prefab | 默认专武 (`weaponId`) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `STD_VR_MAIN_28_CHU2U_BASE` | `STD_VR_MAIN_28_CHU2U` | 羽啾 | 原版居家 | VirtuaReal 28期 | `Chu2u` | `PF_Unit_Chu2u` | `WPN_COSMICCAT_PILLOW` |
| `STD_VR_MAIN_28_CHU2U_ALIEN` | `STD_VR_MAIN_28_CHU2U` | 羽啾 · 外星外套 | 外星外套 | VirtuaReal 28期 | `Chu2uAlien` | `PF_Unit_Chu2uAlien` | `WPN_COSMICCAT_PILLOW` |
| `STD_VR_MAIN_28_KOMATSUMIDORI_BASE` | `STD_VR_MAIN_28_KOMATSUMIDORI` | 小松绿 | 原版 | VirtuaReal 28期 | `KomatsuMidori` | `PF_Unit_KomatsuMidori` | `WPN_WATERING_CAN` |
| `STD_VR_MAIN_28_SUMIRE_BASE` | `STD_VR_MAIN_28_SUMIRE` | 枝堇 | 原版 | VirtuaReal 28期 | `Sumire` | `PF_Unit_Sumire` | `WPN_WISTERIA_GRIMOIRE` |
| **`STD_VR_MAIN_27_HAZEL_BASE`** | `STD_VR_MAIN_27_HAZEL` | **灰泽满** | **原版校服** | VirtuaReal 27期 | `HazelSchool` | **`PF_Unit_HazelSchool`** | `WPN_MEGAPHONE` |
| **`STD_VR_MAIN_27_HAZEL_NAVY`** | `STD_VR_MAIN_27_HAZEL` | **灰泽满 · 海军服** | **海军服** | VirtuaReal 27期 | `Hazel` | **`PF_Unit_Hazel`** | `WPN_MEGAPHONE` |
| `STD_VR_MAIN_27_HAZEL_CHEF` | `STD_VR_MAIN_27_HAZEL` | 灰泽满 · 厨娘服 | 厨娘服 | VirtuaReal 27期 | `HazelChef` | `PF_Unit_HazelChef` | `WPN_MEGAPHONE` |
| `STD_VR_MAIN_27_HAZEL_WHITEDRESS` | `STD_VR_MAIN_27_HAZEL` | 灰泽满 · 白连衣裙 | 白连衣裙 | VirtuaReal 27期 | `HazelWhiteDress` | `PF_Unit_HazelWhiteDress` | `WPN_MEGAPHONE` |
| `STD_VR_MAIN_27_IZAYOI_BASE` | `STD_VR_MAIN_27_IZAYOI` | 十六萤 | 原版 | VirtuaReal 27期 | `Izayoi` | `PF_Unit_Izayoi` | `WPN_IZAYOI_KATANA` |
| `STD_VR_MAIN_27_LIKO_BASE` | `STD_VR_MAIN_27_LIKO` | 莉蔻 | 原版 | VirtuaReal 27期 | `Liko` | `PF_Unit_Liko` | `WPN_LIKO_ALIEN_PISTOL` |
| `STD_VR_MAIN_27_KLOA_BASE` | `STD_VR_MAIN_27_KLOA` | 克罗雅 | 原版 | VirtuaReal 27期 | `Kloa` | `PF_Unit_Kloa` | `WPN_PLACEHOLDER_WAND` |
| `STD_VR_MAIN_26_MOFU_BASE` | `STD_VR_MAIN_26_MOFU` | 犬绒 | 原版 | VirtuaReal 26期 | `Mofu` | `PF_Unit_Mofu` | `WPN_PLACEHOLDER_WAND` |
| `STD_VR_MAIN_26_KIOI_BASE` | `STD_VR_MAIN_26_KIOI` | 柚雨 | 原版 | VirtuaReal 26期 | `Kioi` | `PF_Unit_Kioi` | `WPN_KIOI_LANTERN` |
| `STD_VR_MAIN_26_KIOI_MINI` | `STD_VR_MAIN_26_KIOI` | 小柚雨 | 幼态薄纱 | VirtuaReal 26期 | `XiaoKioi` | `PF_Unit_XiaoKioi` | `WPN_XIAOKIOI_GUITAR` |
| `STD_VR_MAIN_26_NORI_BASE` | `STD_VR_MAIN_26_NORI` | 能能 | 原版 | VirtuaReal 26期 | `Nori` | `PF_Unit_Nori` | `WPN_PLACEHOLDER_WAND` |
| `STD_VR_MAIN_25_MEI_BASE` | `STD_VR_MAIN_25_MEI` | 命依 | 原版 | VirtuaReal 25期 | `Mei` | `PF_Unit_Mei` | `WPN_MEI_SCYTHE` |
| `STD_VR_MAIN_20_MIZUKI_BASE` | `STD_VR_MAIN_20_MIZUKI` | 弥月 | 原版 | VirtuaReal 20期 | `Mizuki` | `PF_Unit_Mizuki` | `WPN_PRIMOGEM_CRYSTAL` |
| `STD_VR_MAIN_20_MIZUKI_WITCH` | `STD_VR_MAIN_20_MIZUKI` | 弥月 · 魔女服 | 魔女服 | VirtuaReal 20期 | `MizukiWitch` | `PF_Unit_MizukiWitch` | `WPN_PRIMOGEM_CRYSTAL` |
| `STD_VR_MAIN_20_MIZUKI_JIRAI` | `STD_VR_MAIN_20_MIZUKI` | 弥月 · 地雷服 | 地雷服 | VirtuaReal 20期 | `MizukiJirai` | `PF_Unit_MizukiJirai` | `WPN_PRIMOGEM_CRYSTAL` |
| `SP_NONE_NONE_00_DIUDIU_BASE` | `SP_NONE_NONE_00_DIUDIU` | 丢丢不丢丢 | 原版 | 个人势 (SP) | `Diudiu` | `PF_Unit_Diudiu` | `WPN_GIANT_STEEL_SPOON` |
| `SP_NONE_NONE_00_BUXIANGHUOLA_BASE` | `SP_NONE_NONE_00_BUXIANGHUOLA` | 不响嚯啦 | 巫女女仆 | 个人势 (SP) | `Buxianghuola` | `PF_Unit_Buxianghuola` | `WPN_GREAT_GOHEI` |
| `SP_NONE_NONE_00_BUXIANGHUOLA_SWIMSUIT` | `SP_NONE_NONE_00_BUXIANGHUOLA` | 不响嚯啦 · 夏日 | 夏日泳装 | 个人势 (SP) | `BuxianghuolaSwimsuit` | `PF_Unit_BuxianghuolaSwimsuit` | `WPN_KAGURASUZU` |
| `SP_NONE_NONE_00_KUONREI_BASE` | `SP_NONE_NONE_00_KUONREI` | 久远澪 | 原版 | 纸片人计划 (SP) | `KuonRei` | `PF_Unit_KuonRei` | `WPN_PLACEHOLDER_WAND` |
| `SP_NONE_NONE_00_KUONREI_MINI` | `SP_NONE_NONE_00_KUONREI` | 小澪 | 幼态 | 纸片人计划 (SP) | `XiaoRei` | `PF_Unit_XiaoRei` | `WPN_PLACEHOLDER_WAND` |

### 2.3 13 大粉丝/怪物族群归属映射（`affiliatedPersonaId` 保底入口）

| 物种组 (`speciesGroupId`) | 中文物种名 | 变体数量 | 归属主播本体键 (`affiliatedPersonaId`) | 说明 |
| :--- | :--- | :---: | :--- | :--- |
| `CosmicCat` | 宇宙猫 | 6 | `STD_VR_MAIN_28_CHU2U` | 5 色实心果冻 + 1 电波幽灵 |
| `Chlorophyll` | 叶绿素 | 4 | `STD_VR_MAIN_28_KOMATSUMIDORI` | 标准 / Emo暗 / 金芽 / 苔藓Boss |
| `PinkAxolotl` | 小粉螈 | 7 | `STD_VR_MAIN_28_SUMIRE` | 成体×3 / 樱桃Boss / 幼崽×2 / 破壳彩蛋 |
| `Lvdong` | 绿冻 | 3 | `STD_VR_MAIN_27_HAZEL` | 翡翠薄荷 / 柚子汽水 / 莓果Boss |
| `Manqu` | 满区 | 7 | `STD_VR_MAIN_27_HAZEL` | 小号×3 / 大号×2 / 巨型×2 |
| `Huluobo` | 胡萝卜 | 3 | `STD_VR_MAIN_27_LIKO` | 蹲坐小兔 / 橙色耳机 / 狂热Boss |
| `Yatuanzi` | 雅团子 | 7 | `STD_VR_MAIN_27_KLOA` | 6 色浮空球 + 柠檬大魔王Boss |
| `Rongrongmin` | 绒绒民 | 3 | `STD_VR_MAIN_26_MOFU` | 梦境飞狗 / 暗夜小黑狗 / 梦境天使Boss |
| `Yuzhuling` | 雨烛灵 | 3 | `STD_VR_MAIN_26_KIOI` | 花环完全体 / 经典小十字 / 幽焰羊王Boss |
| `Nengliangqiu` | 能亮球 | 3 | `STD_VR_MAIN_26_NORI` | 暖黄灯泡 / 冰蓝过载 / 探照灯王Boss |
| `Qimingzhe` | 契命者 | 3 | `STD_VR_MAIN_25_MEI` | 呆萌黑猫球 / 墨镜大佬 / 万圣巫帽王Boss |
| `Xiaobotu` | 小博兔 | 3 | `STD_VR_MAIN_20_MIZUKI` | 博士帽 / 魔女帽 / 星光Boss |
| `Lingjuli` | 澪拒离 | 3 | `SP_NONE_NONE_00_KUONREI` | 棕耳小白猫 / 小白狗变种 / 数字生命Boss |

> 所有未来纯野生怪物只需令 `affiliatedPersonaId = ""` 且 `isWildMonster = true`，即可无缝共存在同一 `monsters` 表中。

---

## 三、`PixelStabilityLab` 横向可扩展标准网格与无干扰地板铭牌规范

### 3.1 五区防碰撞空间拓扑（支持 Zone 1 & Zone 2 无限 `+X` 横扩）

| 区域 | 原点坐标 | 扩展方向 | 说明 |
| :--- | :--- | :--- | :--- |
| **`Zone1_Characters`** | `(0, 0, 0)` | 大列向 **`+X`**（步距 `18.5 m`），列内展位向 **`-Z`**（步距 `3.1 m`，**单列上限 `16` 槽**，超限自动向右开新列） | 按「企划+期数 / SP」分大列，彻底告别单一 60m 长蛇；每个角色 7 槽均支持点击弹详情小窗 |
| **`Zone2_FansAndMonsters`** | `(0, 0, +28)` | 大列向 **`+X`**（步距 `20.5 m`），列内物种向 **`+Z`**（步距 `5.0 m`，**单列上限 `16` 物种**） | 按归属主播期数/SP 分大列（野生怪置尾列）；**每个变体固定展示两份：后排 `静置`（`z=+0.90m`）+ 前排 `轮播`（`z=-0.90m`，`PixelLabMascotCarousel` 自动循环该物种全动作/表情/FX）** |
| **`Zone3_Environments`** | `(-36, 0, +46)` | 固定紧凑展示区 | 0F / 1F / 2A / 2B 切片 + 10m 棋盘稳定测试台，完全避开 Zone 1/2 扩容路径 |
| **`Zone4_ActionPhysicsTheater`** | `(-36, 0, 0)` | 固定演播台 | 直接挂载全库角色与粉丝，支持 `SelectByEntityId` 与详情小窗一键直跳 |
| **`Zone5_FreeSandbox`** | `(-84, 0, 0)` | 固定 `20m×20m` 自由沙盒 | `SandboxActorCatalog` 自动由 `GameMasterDatabase` 同步编译，支持从详情小窗一键直达生成 |

### 3.2 标准展位（Bay）、无框直立 Billboard 标牌与「点击实体详情小窗」规范

1. **展位净区铁律**：
   - Zone 1 单个角色展位的 7 个标准展示槽（`0 RAW`、`1 IDLE`、`2 WALK`、`3 HAPPY`、`4 BACK`、`5 TURN`、`6 WPN`）分布在相对列中心的 `x ∈ [-4.2, +5.1]` 区间内；
   - **7 槽模型脚下保持 100% 纯净哑光灰绿地板 + 极细低对比分隔线与槽位刻度**（`_InternalOutlineMask = 0.00`，零暗框压地、零文字压脚），且严格清除历史遗留的 `PixelStabilityStage/PF_Unit_Chu2u`，保证调试截图 100% 干净。
2. **无框直立相机朝向 Billboard（`PixelLabBillboardLabel`，极简短信息）**：
   - 因完整 ID / 企划 / 专武 / Tags 已统一收敛至**点击实体详情小窗**，世界空间标牌不再铺设易在 `34°` 俯视下被透视压扁模糊的黑框平贴牌，而是改用 **100% 无底框、直立面向相机的 `PixelLabBillboardLabel`**（`Zpix.ttf` + 深墨 `1px Outline` + 零 `GraphicRaycaster`，在 `BeforeRenderingTransparents` 后处理描边之后渲染，字迹零锯齿、零描边穿帮）；
   - **Zone 1 极简短标**：行左侧右对齐外缘（`localX = -5.25 m, y = 0.46 m`）仅展示 `[列-行] 角色名`；列北端（`z = +2.35 m`）展示 `COL XX · VR XX期 (N)`，首行正上方展示 `RAW / IDLE / WALK / HAPPY / BACK / TURN / WPN` 极短槽标；
   - **Zone 2 极简短标**：物种左侧外缘展示 `[列-行] 物种名 ×N` 与极短归属主播名，双子排左侧分别标注 `静置` / `轮播` 短标；
   - 所有 Billboard 统一注册在 `PixelLabDirectory.plaqueObjects`，HUD「悬浮标牌」按钮支持一键全显/全隐。
3. **Zone 2 双份展示（静置对照 + 动画轮播 `PixelLabMascotCarousel`）**：
   - 依托全 13 物种统一的 `ISandboxMascotRig` 接口，每个变体在独立旋转容器下同时生成两份：
     - **后排 `StaticPose`（静置）**：锁定 `ExpressionOnly` 零位姿漂移，专供剪影/配色/材质/默认表情静态核验；
     - **前排 `AutoCarousel`（轮播）**：按 `2.6s` 节拍自动循环该物种所有动作、表情与特征特效（FX/电波等），同时在 `LateUpdate` 中钳制局部水平巡逻漂移半径 `≤ 0.36 m` 防止相邻变体互相穿模。
4. **Zone 1 & Zone 2 点击实体详情小窗（`PixelLabClickInspector` + `PixelLabEntityPopup`）**：
   - 通过 `PixelViewportRaycaster.TryScreenPointToWorldRay` 精准拾取 `PixelLabDirectory.clickableEntities` 的解析包围盒（零额外 PhysX Collider，自动过滤拖拽、双指手势与 UI 遮挡，并同步点亮脚底青绿选框环）；
   - 点击任意角色或粉丝后，在桌面左上角（移动端底栏上方）弹出可拖拽的 **`PixelLabEntityPopup`**：展示完整永久 `entityId`、`personaId`、企划、展位网格、点击槽位/实时轮播动作与表情（支持轮播上/下一动作与暂停）、默认专武、关联粉丝/归属主播、全部 `tags`、同人物其他衣装切换，以及一键 **「▶ 送演播台试演」** / **「▶ 自由沙盒生成」** / **「关联粉丝/归属主播直跳」** / **「特写聚焦」**。
5. **动态 ID 字典定位（`PixelLabDirectory`）**：
   - 序列化记录所有 Zone 1 / Zone 2 `LabBayRecord`、全部 `plaqueObjects` 与全部 `clickableEntities`；
   - 提供 `TryGetBay(string idOrLegacy, out LabBayRecord)`、`GetBaysByPersona(...)`、`GetBaysByZone(...)` 与 `TryPickClickableEntity(...)`，HUD、演播台联动与自动化测试一律查字典定位，**零硬编码行号与魔数坐标**！

---

## 四、Lab / 演播台 / 自由沙盒 UI/UX 审查与升级要点

1. **统一高级选择器弹窗（Lab Zone 1 角色 / Zone 2 粉丝 / Zone 4 演播台共用）**：
   - 顶部 **分类 Tab**（全部 / 主播 / SP隐藏 / 粉丝）+ **企划·期数快捷芯片**（全部 / VR28 / VR27 / VR26 / VR25 / VR20 / SP）+ **实时搜索框**（同时匹配中文名、衣装名、永久 `entityId`、旧 ID、企划展示名与所有 `tags`）；
   - 每张列表卡片清晰显示：**中文名**、小字 **`entityId`**、**企划·期数徽章**与**专武/粉丝标签**；
2. **展位 ↔ 演播台 ↔ 粉丝区 ↔ 同人物衣装 联动直跳**：
   - 在 Zone 1 聚焦某角色时，侧栏直接展示紧凑联动卡片：**当前 `entityId` + 列/行坐标**、**「送到演播台试演」**按钮、**「同人物衣装切换」**横排按钮、**「跳到关联粉丝」**按钮；
   - 在 Zone 2 聚焦某粉丝时，支持一键跳回其 `affiliatedPersonaId` 对应主播展位或「送到演播台试演」；
   - 在 Zone 4 演播台同样支持一键切同人物其他衣装（如在灰泽满 4 套衣装间一键秒切对比动作与物理）或一键跳回 Zone 1 原展位；
3. **自由沙盒（Zone 5）统一接入与精简**：
   - `SandboxActorCatalog` 自动由 `GameMasterDatabase` 生成，透传 `entityId`、`personaId`、`projectCode`、`generation`、`tags[]`、`legacyIds[]`（兼容旧 ID 存档加载）；
   - `SandboxSpawnPickerModal` 增加期数/企划筛选芯片，搜索支持 `entityId` 与 `tags`，卡片显示完整清晰元数据；
   - `SandboxActorInspectorPopup` 展示永久 `entityId` 与所属企划，并支持人形角色的「同人物其他衣装一键替换」（与粉丝的同物种变体切换统一体验）；
4. **桌面 & 移动端一致性与防遮挡**：
   - 保持现有桌面/竖屏/横屏三态响应式框架，补齐移动端快捷栏的「送演播台 / 铭牌开关 / 粉丝直跳」入口，确保零裁切、零按钮重叠、全部中文严格 UTF-8 无乱码。
