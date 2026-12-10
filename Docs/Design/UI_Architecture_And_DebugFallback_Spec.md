# Chu2uDungeon UI/UX 开发原则：干净底子 + 极简灰框调试优先规范（UI Spec v1.0）

> **生效状态**：全项目 UI/UX 研发核心铁律（系统开发期强制执行）  
> **核心理念**：**「逻辑底子做干净，调试先用极简灰框，最终 UI 表现留到最后集中迭代」**  
> **权威关联**：[World_And_System_Glossary.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/World_And_System_Glossary.md) · [Pixel_Rendering_And_Outline_Architecture.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Pixel_Rendering_And_Outline_Architecture.md)

---

## 一、核心开发策略（为什么 UI 必须最后迭代）

在单人/高频迭代的 DRPG 开发周期中，过早把大量精力投入复杂的斜切装饰框、霓虹渐变、华丽动效和精调视觉美术，会导致两大浪费：
1. **结构反复返工**：玩法、编队、养成、融合、背包、战斗交互每改一个字段，重型装饰皮肤都要同步重做切图与排版；
2. **遮蔽系统调试效率**：花哨的高饱和装饰边框会干扰数值检查、状态校验与功能验收。

因此，全项目 UI 严格分为两个阶段解耦推进：

| 阶段 | 目标 | 视觉表现要求 | 代码架构要求 |
| :--- | :--- | :--- | :--- |
| **Phase 1（当前 · 系统研发与调试期）** | 快速验证玩法闭环、数据流转、状态锁定与交互逻辑 | **极简中性灰框调试 Fallback**：扁平深灰/中灰矩形 + `1px` 浅灰边框 + 高对比清晰文字 + 朴素功能按钮；**禁止堆砌花哨装饰边框与炫彩渐变** | **底子必须干净**：严格分层（领域数据层 ↔ 纯交互控制器 ↔ 视图皮肤层），零业务逻辑写入视觉代码 |
| **Phase 2（终期 · 视觉换皮与表现期）** | 玩法定型后统一精雕品牌视觉与动效质感 | 按最终确认的美术方向（如斜切破框、像素装饰皮肤、表情差分动画）集中换皮迭代 | 仅替换 UI 工厂皮肤/Prefab 外观与动效，**零修改核心玩法与状态机代码** |

---

## 二、极简灰框调试 Fallback 视觉基准（Debug Fallback Palette）

所有新开发或重构的系统界面（`PartyMenuController`、探索 HUD、战斗 HUD、商店/养成/融合调试面板等）在 Phase 1 统一采用以下零干扰中性灰阶标准：

| 界面元素 | 推荐色值 (RGBA / Hex) | 规范说明 |
| :--- | :--- | :--- |
| **全屏半透遮罩** | `#0A0B0D` (`alpha 0.72`) | 干净压暗背景，不做彩色滤镜 |
| **主窗口底板** | `#1E2024` (`alpha 0.96`) | 扁平实心矩形，不使用斜切/渐变底图 |
| **卡片 / 信息区块底板** | `#272A30` (`alpha 0.96`) | 扁平灰框，靠 `1px` 细边 `#4B505A` 区分层级 |
| **常规按钮（可点击）** | `#3A3F48`（文字 `#ECEEF2`） | 纯灰矩形，一眼区分可交互区域 |
| **激活 / 选中项高亮** | `#C8CDD6`（文字 `#15171A`） | 高对比亮灰白选中态，无刺眼荧光黄/霓虹色 |
| **禁用 / 迷宫锁定态** | `#202227`（文字 `#727882`） | 直观弱化置灰 + 明确文字标注 `[迷宫锁定]` |
| **唯一语义微调色** | 血条绿 `#5AA86E` / 能量蓝 `#5B9BD5` / 警示弱红 `#B85A60` | 仅用于数值条与危险/卸下操作，严格控制低饱和度 |
| **文本与术语** | 统一使用 `Zpix` 或清晰等宽无衬线字体 | **100% 强制对齐 [World_And_System_Glossary.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/World_And_System_Glossary.md)**（如 `出战位`、`助战位`、`应援`、`安全楼层`、`转生`、`融合`、`变异Tag`、`变异种`、`硬币`、`数字空间`） |
| **大 / 中 / 小 Icon 槽位** | 纯灰占位矩形 `#2B2E35`（`sprite = null`，`useBlankIconPlaceholders = true`） | **大/中/小图标与临时立绘现阶段一律留空占位**，完整保留节点与 RectTransform 尺寸槽位，待终期 UI 迭代时再统一专绘替换，避免反复返工临时图 |

---

## 三、选角与角色总览「高一档精度像素 3D 预览」铁律

### 3.1 问题根因（实机踩坑总结）
选角与角色总览窗口若直接渲染普通高清抗锯齿（MSAA + Bilinear）的 3D `RenderTexture`，会出现光滑斜线与无像素描边的普通 3D 观感，**严重割裂全作的像素 3D 统一风格**。

### 3.2 权威落地规范（[RosterStudioPreviewController.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/RosterStudioPreviewController.cs)）
所有 UI 内的 3D 角色/粉丝预览窗必须严格遵守以下 5 条像素一致律：

1. **高一档像素密度（`~82~92 px/m`，约主世界 `53 px/m` 的 `1.6×`）**：
   - 保持鲜明锐利的像素颗粒感，同时比大世界探索视角清晰一档，便于近距离检视发饰、脸部五官、双马尾与变异种配色；
   - 默认低分画布 **`136 × 152 px`**（`RenderTextureFormat.ARGB32`），**强制 `FilterMode.Point` + `antiAliasing = 1`（彻底关闭 MSAA 与双线性模糊）**。
2. **正交投影 + 微俯视统一视角**：
   - 使用 `orthographic = true`，略微俯视（约 `12°~15°`），人形 `orthographicSize = 0.78m`（画面高 `1.56m` → 约 **`97 px/m`**，1.2m 小人占约 `116 px`），粉丝按紧凑包围盒自适应 `orthographicSize = 0.58m`。
3. **接入同一套实验 E 后处理描边与 4 阶 Toon**：
   - 预览相机实现 `IPixelCameraSource` 并注册进 `PixelCameraRegistry`，开启 `LowResolution = true`、`ShouldRenderPixelOutline = true`、`Outline = PixelOutlineMode.DepthAndCrease`；
   - 渲染前写入 `_Chu2uPixelRampSteps = 4`、`_Chu2uShadowSteps = 4`、`_Chu2uPixelScreenOutlineActive = 1`、`_Chu2uEnablePixelDepthNormals = 1`（渲染后 `finally` 完整恢复），让 **4 档材质描边配置自动生效**：
     - 人形主角（`1.00`）：深墨内描边 + 柔和内线（`0.65`）；
     - 宇宙猫（`0.50`）：亮白果冻外轮廓 + 零黑圈；
     - 叶绿素 / 小粉螈（`0.25`）：柔彩外轮廓 + 零杂线。
4. **12 FPS 离散拍点 + 量化旋转**：
   - 自动展示旋转与角色呼吸动作严格锁定 `ActorAnimationClock` `12 FPS` 拍点，偏航角按 `11.25°` / `22.5°` 离散量化，杜绝预览窗内 60 FPS 亚像素蠕动；鼠标拖拽即时响应并吸附离散步长。
5. **零后台开销与灰框背景**：
   - 背景固定使用与灰框 UI 融为一体的中性暗灰（`#23262B`），模态窗关闭或切到 2D 立绘时完全停止渲染，零 GPU 占用。

---

## 四、跨对话实战经验归档（踩坑备忘）

以下为此前「角色动画库/双图表情/Lab 演播台」与「4+4 编队/角色总览/粉丝融合」两轮集中攻坚沉淀的关键工程经验，后续所有新功能开发直接复用：

1. **透明底像素图集防黑边（Premultiplied Alpha 铁律）**：
   - 用 Python/PIL 对透明底 `FacePlate`、情绪泡泡、UI 图标做高斯模糊（如腮红）或 `LANCZOS` 超采样缩图时，直接对 RGBA `(0,0,0,0)` 滤波必出黑灰杂边。
   - **正解**：模糊图层空白处必须初始化为目标 RGB + `A=0`；下采样必须先转 Premultiplied Alpha（`RGB *= A`）缩图后再反除 `A`（参考 `Tools/face_atlas_common.py`）。
2. **小画幅像素符号眼严禁垫深色底框**：
   - `53 px/m` 下脸宽仅十余像素，星星眼、爱心眼、十字星眼若垫深色方底会立刻糊成黑块；一律直接在透明肤底绘制带细轮廓线的饱满几何符号（继续严格禁止写实圆点高光）。
3. **倒地/睡觉动画与 `PixelSpringBone` 地面防穿透**：
   - 新增 `Defeat / Faint / Sleep` 等贴地动作后，双马尾和尾巴弹簧物理必须启用 `enableFloorCollision` + `floorPlaneY` 推离约束，否则末端会直接插穿地板。
4. **安全楼层一等公民字段（`IsSafeFloor`）**：
   - 严禁写死 `floorIndex == 0` 判定安全区；统一通过 `DungeonFloorAsset.IsSafeFloor` 驱动编队/融合解锁与异常层自动锁阵，未来扩展任意中继安全层零改代码。
5. **多代理并行开发防冲突**：
   - 两个对话同时操作同一 Unity 工程时，务必按文件边界拆分（如表现/Lab 线 vs 领域/UI 线），并在调用 `unity command` 前检查兄弟对话是否已 `RUN_STATE_IDLE`，避免争抢 Unity IPC 与 Domain Reload。
