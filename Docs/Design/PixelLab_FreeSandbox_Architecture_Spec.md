# PixelStabilityLab Zone 5「自由区（Free Sandbox）」与生活感底层架构规范（v1.1 · 一期实机落地与调优沉淀）

> **生效状态**：Lab 自由演播与未来生活感 AI 沙盒的权威架构设计文档  
> **设计原则**：**「一期做稳：统一实体壳 + 像素精准点选拖拽 + 全量状态弹窗 + 工程化存读档；二期平滑长出：格子寻路 + 粉丝跟随 + 偶遇社交 + POI 家具互动 + 玩具感揉捏」**  
> **关联文档**：[Persistence_And_Save_Architecture_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Persistence_And_Save_Architecture_Spec.md) · [UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md) · [Pixel_Rendering_And_Outline_Architecture.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Pixel_Rendering_And_Outline_Architecture.md)

---

## 一、定位与分区坐标规划

在现有 `PixelStabilityLab.unity` 四大分区基础上，沿 `-X` 方向新增 **Zone 5：自由区（`Zone5_FreeSandbox`）**，彻底规避 Zone 1（角色行）和 Zone 2（粉丝行）持续向 `-Z` 扩展带来的空间冲突：

| 分区 | 快捷键 | 世界坐标中心 | 空间用途 |
| :--- | :---: | :--- | :--- |
| Zone 1 角色标定区 | `V` / `B` | `(0, 0, 0)`（向 `-Z` 扩展） | 人形角色 7 列矩阵标定 |
| Zone 2 粉丝/怪物区 | `C` | `(34, 0, 0)`（向 `-Z` 扩展） | 粉丝与怪物变体展示 |
| Zone 3 场景风貌区 | `N` | `(70, 0, 0)` | 0F~2B 房间与 10m 标定台 |
| Zone 4 演播测试区 | `T` | `(-32, 0, 0)` | 单人 21 动作 / 弹簧轨道压测 |
| **Zone 5 自由区（新增）** | **`F`** | **`(-76, 0, 0)`** | **`20m × 20m` 自由生成、摆位、状态编辑、布景存读档与未来生活感 AI 沙盒** |

### 1.1 场地与空间网格（`SandboxSpaceGrid`）
- **视觉场地**：`20m × 20m` 中性素色广场（`X ∈ [-86, -66]`，`Z ∈ [-10, +10]`），沿用 `M_PixelLab_StudioFloor`，边缘加细边界框线（无高墙，不遮挡俯视镜头），提供一键开关的 **`1.0m` / `0.5m` 像素对齐参考格线**；
- **逻辑空间网格（一期即建成，二期直接驱动寻路）**：
  - 分辨率 **`0.5m × 0.5m`**（`40 × 40` 格），维护每个格子的 `Walkable / BlockedByObstacle / PoiSlot` 状态；
  - 一期用于：场地边界钳位、可选网格吸附（`自由 / 0.5m / 1.0m`）、防止生成角色重叠在同一格（自动螺旋寻找最近空位）；
  - 二期无缝复用为：A* 寻路网格、动态占位避让与家具/POI（地毯、椅子、舞台点）空间索引。

---

## 二、核心架构分层（彻底统一主播与粉丝）

当前 Lab 中人形角色实现了 `IPixelTheaterRig`（`ChibiArticulatedRig`），而各粉丝分别使用独立的 `*PixelMotion` 脚本（`CosmicCatPixelMotion`、`ChlorophyllPixelMotion`、`PinkAxolotlPixelMotion`、`LvdongPixelMotion`、`ManquPixelMotion`、`XiaobotuPixelMotion`）。自由区通过**目录 + 统一实体壳 + 表现适配器**一次性抹平差异：

```mermaid
flowchart LR
    Catalog["SandboxActorCatalog (SO: 全角色/粉丝/变体/亲缘关系)"] --> Manager["SandboxWorldController (实体生命周期 + 场地网格 + 存读档对接)"]
    Input["PixelViewportRaycaster + SandboxInteractionController"] --> Manager
    Input --> UI["SandboxHud & ActorInspectorPopup (极简灰框调试 UI)"]
    UI --> Manager
    Manager --> Agent["SandboxActorAgent (每个自由区实例的统一实体壳)"]
    Agent --> State["SandboxActorState (纯数据状态，直连持久化 DTO)"]
    Agent --> Adapter["ISandboxRigAdapter (人形 Chibi / 粉丝 Mascot 统一适配)"]
    Agent --> Loco["ISandboxLocomotion (一期: 瞬移吸附 / 二期: 格子寻路)"]
    Agent --> Brain["ISandboxBrain (一期: 手动控制 / 二期: 漫游/跟随/社交/POI)"]
    Agent --> Toy["ISandboxToyReaction (拖拽悬空/戳击/落地回弹钩子)"]
```

---

## 三、关键子系统详细设计

### 3.1 数据驱动角色与粉丝目录（`SandboxActorCatalog`）
位于 `Assets/_Project/Data/PixelLab/SandboxActorCatalog.asset`（由 Editor 重建器自动收集维护，杜绝手动漏配）：

```csharp
public enum SandboxActorCategory { Streamer = 0, SpHidden = 1, Fan = 2 }

[Flags]
public enum SandboxCapabilityFlags
{
    None              = 0,
    UniversalAnim21   = 1 << 0, // 人形 21 套通用动作
    MascotMotionSet   = 1 << 1, // 粉丝专属动作集
    DualExpression24  = 1 << 2, // 人形 16 通用 + 8 专属表情
    MascotExpressions = 1 << 3, // 粉丝表情集
    EmotionBubbles    = 1 << 4, // 8 种头顶情绪泡泡
    AdditiveOverlay   = 1 << 5, // 朋友的酒 120 BPM 等叠加动画
    SignatureWeapon   = 1 << 6, // 右手专武/道具开关
    CastSideColor     = 1 << 7, // 蓝/红施法阵切换
    VariantGroup      = 1 << 8, // 支持热切变体（如小博兔博士帽/魔女帽、满区大小号、绿冻口味）
    SpecialToggle     = 1 << 9, // 物种特化开关（如宇宙猫电波/实心果冻切换）
}

[Serializable]
public sealed class SandboxActorDefinition
{
    public string actorId;               // 稳定主键，如 "Hazel", "Izayoi", "Lvdong_EmeraldMint", "Xiaobotu_Witch"
    public string displayName;           // 中文显示名
    public SandboxActorCategory category;
    public string speciesGroupId;        // 变体分组键，如 "Xiaobotu" / "Manqu" / "Lvdong" / "Chu2u"
    public string affiliatedStreamerId;  // 亲缘主播主键（二期粉丝跟随核心字段！如 Lvdong/Manqu->"Hazel", Xiaobotu->"Mizuki"）
    public GameObject prefab;
    public float footprintRadius = 0.35f;
    public float pickHeight = 1.25f;     // 点选胶囊体高度
    public float defaultScale = 1.0f;
    public SandboxCapabilityFlags capabilities;
}
```

### 3.2 统一实体壳（`SandboxActorAgent`）与双轨表现适配器
每个被动态生成在自由区的实例都包装在统一的 `SandboxActorAgent` 下：
1. **统一状态模型 `SandboxActorState`**（纯数据结构，与存档 DTO 一一对应）：
   - `instanceId`（短 GUID，如 `"a3f9c012"`）、`actorId`、`customLabel`（可选昵称）
   - `localPosition`（相对 Zone 5 中心的 `(x, z)`）、`facingStep16`（`0..15` 离散 16 向朝向，对应 `22.5°` 步进）、`scale`（`0.5f ~ 2.0f`）
   - `animIndex`、`loopAnim`、`paused`、`playbackSpeed`
   - `expressionIndex`（`-1` 默认 / `0..N`）、`emotionBubbleId`（`-1` 自动 / `0` 关 / `1..8`）
   - `additiveOverlayId`（`0` 关 / `1` 朋友的酒 120 BPM）
   - `showRightHandProp`、`showOverheadItem`、`castTargetSide`、`specialToggleA`、`specialToggleB`
   - `brainModeId`（一期固定 `"manual"`；二期支持 `"idle"`, `"wander"`, `"follow_streamer"`, `"social"`）
2. **双轨适配器 `ISandboxRigAdapter`**：
   - **`ChibiSandboxRigAdapter`**：直接桥接 `IPixelTheaterRig` + `PixelSpringBone[]`。拖拽瞬移落位后自动调用弹簧重置避免长发/双马尾/尾巴瞬移拉飞；
   - **`MascotSandboxRigAdapter`**：新增轻量接口 `ISandboxMascotRig` 由 6 个 `*PixelMotion` 脚本统一实现（暴露动作名称列表、表情名称列表、当前动作/表情切换、时钟 FPS、物种特化开关），同时为粉丝挂载统一可选的 **`OverheadEmotionBubble`** 与 **`FriendsWineBounce` 120 BPM 叠加变形**，让粉丝和主播享有同样丰富的摆拍乐趣！
3. **动态生成的像素一致性保障**：
   - 实例生成后自动同步当前 Lab 的 `fps`（12 FPS）、`PixelPolicyNode` 对齐策略，并向 `PixelTransformManager` 动态注册，保证**零蠕动、与 Zone 1~4 完全一致的 53 px/m 渲染与描边表现**。

### 3.3 像素低分视口精准点选与拖拽（`PixelViewportRaycaster`）
> **关键踩坑规避**：`PixelStabilityLab` 的世界相机渲染到带 Overscan 的低分 `RenderTexture`，再经 `AspectRatioFitter` 铺在 `RawImage` 上，直接调用 `Camera.ScreenPointToRay(mousePos)` 会出现**严重偏移**！

**正解映射链**：
1. 检测 `EventSystem.current.IsPointerOverGameObject()`：鼠标位于任何灰框 UI 面板上时直接拦截，不穿透点选地面或角色；
2. 用 `RectTransformUtility.ScreenPointToLocalPointInRectangle(displayTarget.rectTransform, mouseScreenPos, null, out localPt)` 算得 `RawImage` 归一化 `viewUv ∈ [0,1]²`；
3. 结合 `PixelCameraDirector` 暴露的当前 Overscan 裁切参数（`displayMaterial` 的 `_UVRect` / `viewport` 可见比例），将 `viewUv` 精确映射到 RenderTexture 缓冲坐标 `bufferUv`；
4. 调用 `worldCamera.ViewportPointToRay(new Vector3(bufferUv.x, bufferUv.y, 0f))`，射线检测：
   - 角色点选层：每个 `SandboxActorAgent` 动态挂一个轻量 `CapsuleCollider`（独立 `SandboxPickLayer` 或射线过滤，零物理刚体开销）；
   - 地面落位平面：数学平面 `new Plane(Vector3.up, zoneRoot.position)` 求交（零依赖地面网格 Collider，丝滑无抖动）。

### 3.4 左键单击 vs 左键长按拖拽状态机（严格对齐需求）
| 输入操作 | 行为 |
| :--- | :--- |
| **左键点击角色（移动 < 6px）** | 选中该角色（脚底出现像素选中环），弹出/切换右侧**状态编辑弹窗** |
| **左键按住角色并拖动（移动 ≥ 6px）** | 进入实时拖拽：角色跟随地面投影移动（支持 `自由 / 0.5m / 1m` 吸附，钳位在 `20×20m` 内）；同时触发 `OnPickUpStart / OnPickUpDrag / OnDropLand` 钩子；松手落位后自动重置弹簧防炸毛并刷新弹窗坐标 |
| **左键点击空白地面** | 取消选中并收起状态编辑弹窗 |
| **鼠标右键拖拽 / `Q` `E` / `WASD` / 滚轮** | 保持 `PixelCameraDirector` 原生镜头旋转、平移与离散缩放，与左键编辑零冲突 |
| **选中时按 `Del` / `R`** | 快捷删除选中角色（或 `R` 步进旋转 22.5°） |

---

## 四、极简灰框 UI 设计（遵循 UI Spec v1.0）

严格采用 [UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md) 的中性灰阶配色（底板 `#1E2024`、卡片 `#272A30`、`1px` 细边 `#4B505A`、按钮 `#3A3F48`、选中 `#C8CDD6`），分层解耦为 `SandboxUiState` ↔ `SandboxController` ↔ `SandboxDebugUiView`：

1. **自由区顶部常驻工具条（进入 Zone 5 `[F]` 时出现）**：
   - **`[+ 生成角色/粉丝]`（左侧非模态抽屉开关按钮，v1.1 实机定案）**：严禁做成阻断视口的全屏模态弹窗！点击按钮直接展开/收起**左侧停靠的非模态功能抽屉**（`SandboxSpawnDrawerPanel`，支持 `全部 / 主播 / SP隐藏 / 粉丝` 分类与连续生成多只），展开期间仍可在画面中央自由点选、拖拽角色且与右侧状态编辑窗零遮挡；切离自由区时自动隐藏、切回时恢复开关态；
   - `[吸附: 关 / 0.5m / 1m]`、`[格线: 开/关]`；
   - `[布景存读档]`：打开灰框存取面板（列出用户本地存档 + 只读内置预设 + 新建保存名 + 删除确认 + WebGL/跨机 JSON 复制导入导出 + 加载警告诊断条）；
   - `[清空场地]`（二次确认弹窗）。
2. **点击角色弹出的「状态编辑弹窗（`SandboxActorInspectorPopup`）」**（默认停靠右侧不遮挡屏幕中心，支持拖动标题栏移动位置）：
   - **标题与快捷操作**：角色名 + 分类标签 + `[复制]` `[聚焦]` `[删除]` `[×]`
   - **空间与体型**：`X / Z` 显示、16 向朝向（`< -22.5°` / `+22.5° >` + `面朝镜头` + 4 主向）、缩放档（`0.6x / 0.8x / 1.0x / 1.25x / 1.6x`）
   - **变体热切换**（若属于 `speciesGroupId`，如小博兔一键切博士帽/魔女帽、满区切小/大/巨、绿冻切口味，保留位置与朝向！）
   - **动作控制**：按 `capabilities` 自动显示人形 21 动作或粉丝专属动作网格 + `[循环/单次]` `[暂停]` `[0.5x / 1x / 1.5x]`
   - **表情与泡泡**：通用/专属表情网格 + 8 种情绪泡泡选择
   - **叠加与装备**：`[朋友的酒 120 BPM]` 开关、专武/道具开关、施法红蓝阵切换、粉丝特化开关（如宇宙猫电波/果冻实心）
   - **行为大脑（一期占位槽位）**：显示 `当前模式: 手动摆拍` + 置灰标签 `[二期启用: 自由漫游 / 跟随主播 / 社交]`，确保数据结构与 UI 骨架一步到位。

---

## 五、自由区布景存档 DTO（接入 `Chu2uDungeon.Persistence`）

格式标识：`formatId = "chu2u.sandbox.layout"`，初始版本 `schemaVersion = 1`：

```csharp
[Serializable]
public sealed class SandboxLayoutDtoV1
{
    public string layoutName;
    public int gridSnapMode; // 0=Off, 1=0.5m, 2=1.0m
    public bool showGridLines = true;
    public SandboxCameraBookmarkDto camera;          // 可选：恢复镜头焦点、俯仰预设与旋转角
    public List<SandboxActorRecordDto> actors;       // 全部生成实例的完整状态快照
    public List<SandboxPlaceableRecordDto> props;    // 一期空列表；二期存障碍/地毯/椅子/POI
}
```
- **安全保证**：
  - 所有角色按 `actorId` 存储；加载时若某 `actorId` 不在 `SandboxActorCatalog` 中，跳过该条并回报 `LoadedWithWarnings`；
  - 全部 `EditMode` 测试覆盖：空场地存取、全员混合存取（人形 + 多种粉丝 + 变体 + 朋友的酒）、未知 `actorId` 跳过、越界坐标/枚举钳位、`v1` 冻结样本回归。

---

## 六、二期「寻路 AI + 生活感系统」预留接口契约

一期虽然只运行 `ManualSandboxBrain`，但以下 4 组接口在一期代码骨架中直接定义落位，确保二期开发**零重构、纯增量扩展**：

| 二期目标能力 | 一期预埋接口/数据 | 二期增量实现 |
| :--- | :--- | :--- |
| **格子寻路与软避让** | `SandboxSpaceGrid`（`0.5m` 逻辑格）+ `ISandboxLocomotion` | 实现 `GridAStarLocomotion`：路径规划 + 12 FPS 离散步进 + 16 向自动转向 + 自动切换 Walk/Idle + `footprintRadius` 推离防重叠 |
| **粉丝跟随与偶遇社交** | `SandboxActorDefinition.affiliatedStreamerId` + `ISandboxBrain` + `SandboxSocialQuery` | 实现 `FollowStreamerBrain`（绿冻/满区簇拥灰泽满、小博兔跟弥月、宇宙猫跟羽啾）与 `SocialEncounterBrain`（偶遇停步、互相转向、播放 Talk 动作 + 冒爱心/音符泡泡） |
| **场景物件（POI）互动** | `ISandboxPlaceable` + `SandboxPoiSlot`（`SleepSpot / Seat / Stage`）+ `SandboxLayoutDtoV1.props` | 摆放地毯/椅子/舞台灯等占位物，AI 评估空闲 POI 走过去触发 Sleep / Talk / Victory |
| **玩家玩具感轻互动** | `ISandboxToyReaction`（`OnPoked`、`OnPickUpStart`、`OnPickUpDrag`、`OnDropLand`） | 点击戳一戳触发随机惊跳/害羞/冒爱心；左键拎起拖拽时角色悬空微抬 + 蹬腿/挣扎 + 弹簧下垂，松手落地弹跳回弹一下！ |

---

## 七、分阶段施工路线与并行冲突规避计划

考虑到当前工作区仍有多个独立新角色对话（灰泽满、十六萤、弥月等）在推进并可能编辑 `PixelStabilityLabBuilder.cs`，本系统严格拆为 **3 个低冲突里程碑**推进：

1. **Milestone 1A（纯 C# 持久化底座 — 0 场景冲突，可立即开工）**：
   - 新建 `Chu2uDungeon.Persistence` 程序集：`SaveEnvelope`、`ISaveStorageBackend`（`FileAtomic` / `WebGl` / `InMemory`）、`SaveMigrationPipeline`、`SaveRepository`、`SandboxLayoutDtoV1` + 校验器；
   - 编写并跑通全套 `Persistence` + `SandboxLayoutSerialization` EditMode 自动化测试与 `v1` 冻结 Fixture。
2. **Milestone 1B（自由区统一实体核心与双轨适配器 — 极低冲突）**：
   - 新建独立脚本：`SandboxActorCatalog`、`SandboxSpaceGrid`、`SandboxActorAgent`、`ChibiSandboxRigAdapter`、`MascotSandboxRigAdapter`、`ISandboxMascotRig`、4 组二期预留接口及 `PixelViewportRaycaster`；
   - 为 6 个 `*PixelMotion` 脚本轻量补充 `ISandboxMascotRig` 实现（只增接口实现，绝不改原有动画逻辑）。
3. **Milestone 1C（Zone 5 场景挂载 + 极简灰框交互 UI + 实机验收）**：
   - 接入 `PixelStabilityLabBuilder.cs`（新建 `Zone5_FreeSandbox` @ `(-76, 0, 0)` + 自动生成 `SandboxActorCatalog.asset`）与 `PixelStabilityLabHud.cs`（新增 `自由[F]` 分区、工具条、点击弹出的灰框状态编辑窗与布景存读档面板）；
   - 运行全量 EditMode 测试 + WebGL2 `CheckShaders()` + Play Mode 实机交互验收截图（生成主播与粉丝、拖拽落位、弹窗改动作/表情/朋友的酒、保存并清空读档还原）。

---

## 八、一期实机落地与调优避坑沉淀（v1.1 新增）

1. **特化开关必须从 Prefab/Rig 继承默认值（修复宇宙猫生成变幽灵 Bug）**：
   - **教训**：新生成实例时若把 `SandboxActorState.specialToggleA/B` 硬初始化为 `false` 并立即下发，会把彩色宇宙猫强行切换成半透明幽灵态（`SetSolid(false)`），也会意外关掉其他粉丝的默认自动眨眼；
   - **铁律**：`ISandboxRigAdapter` 必须暴露 `DefaultSpecialToggleA / DefaultSpecialToggleB`（以 Prefab 自身默认状态为准：5 色宇宙猫默认 `solid = true`，仅 `CosmicCat_GhostWave` 默认 `false`）；新生成与热切换变体时继承新 Rig 的默认值，读档还原时才严格覆写存档值。
2. **统一动作 UI 索引与底层枚举解耦映射（防新生成粉丝原地乱跑）**：
   - **教训**：`CosmicCatPixelMotion.MotionType` 底层枚举为 `0 = PatrolHop, 1 = IdleSquashBreath`，直接用枚举值对接自由区列表会导致新生成的宇宙猫立即巡逻跳偏离脚底选中环；
   - **铁律**：绝不修改已有序列化枚举破坏 Zone 2 场景；所有 `ISandboxMascotRig` 实现必须在 `ActiveMotionIndex / SetMotionIndex` 内部做显式索引映射，保证 **`index = 0` 永远对应原地待机呼吸**！
3. **高频创作类面板优先采用非模态侧边抽屉**：
   - 自由区「生成角色/粉丝」属于高频连续摆拍操作，左侧非模态抽屉开关 + 右侧属性检查器的双侧停靠布局可让中央 `53 px/m` 舞台始终保持可交互、零反复开关弹窗摩擦。
