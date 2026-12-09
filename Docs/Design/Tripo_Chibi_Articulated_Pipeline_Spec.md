# Chu2uDungeon 角色资产创建与修改标准作业规范（SOP v2.4 · 终版比例、铁丝棍大头手脚、球形脸法线与特征纹理黄金准则）

> **生效状态**：正式生产规范（已由黄金样板角色「小松绿 KomatsuMidori」全链路实机定档验收）  
> **适用范围**：所有主角/同期队友的 **新建生产（SOP-A）** 与 **后期微调/迭代（SOP-B）**  
> **唯一权威黄金归档与比例标尺**：
> - **Stage 0 唯一风格与比例输入图（由小松绿终版校准 3D Prefab 正交直出，`1720×720` 无字无框）**：[KomatsuMidori_FinalCanonical_4View.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_FinalCanonical_4View.png)（本地参考镜像：`Docs/References/02_Viridis_小松绿/StyleRef_Komatsu_FinalCanonical_4View.png`）
> - **终版比例蓝图与 7 线标尺图**：[Chibi_Canonical_Proportion_Blueprint.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Chibi_Canonical_Proportion_Blueprint.png)
> - **自动比例审计工具**：[audit_character_proportions.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/audit_character_proportions.py) & [ChibiCanonicalTurnaroundRenderer.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs)
> - **引擎实机多视图 / 8 表情归档**：[KomatsuMidori_Golden_MultiView_Archive.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_Golden_MultiView_Archive.png) / [KomatsuMidori_8Expressions_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_8Expressions_Live_Showcase.png)
> - ⚠️ **历史废弃警告**：旧版 `Docs/References/02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg` 是小松绿**头部校准前**的原始设定图，**禁止再作为任何新角色的 Stage 0 比例参考**（否则会造成头偏小/窄长、腿偏长且与终版小松绿错位）！

---

## 一、全项目已锁定的视觉与技术黄金常量（禁止随意漂移）

所有新角色与旧角色修改必须严格对齐以下基准参数，确保全队同屏统一感：

| 维度 | 锁定定档参数 | 所在代码 / 资产 |
| :--- | :--- | :--- |
| **全局像素密度** | **`53 px/m`**（`1060×596`，单角色画布高约 `63~68 px`） | `PixelGrid.WorldPixelsPerMeter = 53f`、`PixelResolutionPreset.R1060x596` |
| **外轮廓描边** | **4 邻域内描边（零外扩变胖）**，`lineDarken = 0.20`（≈ sRGB `0.48`），尖角/1px 细肢 `0.48×` 二次深化 + `18%` 深暖墨锚点 `(0.018, 0.012, 0.024)`；材质 `_OutlineWidth = 0` | `Chu2u_PixelOutlineComposite.shader`、`PixelWorldTypes.cs` |
| **角色专属内线** | **默认锁定 `柔和内线 (internalLineStrength = 0.65f)`**（深度二阶跃迁 + 深度连续凹折法向），经 `_CameraNormalsTexture.a`（`_InternalOutlineMask = 1`）严格限定在角色像素内部，场景/地板/墙体默认为 `0`（0 外环渗色） | `Chu2u_DepthNormals.hlsl`、`Chu2u_PixelToonLit.shader`、`Chu2u_PixelOutlineComposite.shader` |
| **光影与阴影** | 4 阶离散 Toon + 阴影吸附；角色 `_ShadowTint = (0.64, 0.68, 0.82)` | `Chu2u_PixelToonLit.shader`、`Chu2uCoreAssetsBuilder.cs` |
| **体态与头身比（终版包围盒锁定）** | **以发顶 `Hair Top = 1.18 m`（不含高帽/呆毛）为统一高度锚点**（含帽最高 `≤ 1.31 m`）；下巴 `Chin Y = 0.675 m`（`[0.63..0.71]`）；头骨 `W×H×D ≈ 0.43×0.44×0.44 m`（`D/W ≈ 1.02` 四向饱满不扁头）；头发外廓宽 **`0.68 m`**（横宽型 **`W/H ≈ 1.22`**，头宽/身宽 **`≈ 1.84×`**）；腿+靴高 **`0.36 m`**、单靴宽 **`0.165 m`**。身体、服装与头发保持 **Faceted 硬面法线**；**面部头骨（`Part_Head.obj`）强制采用球形法线传递（Spherical Normal Transfer）** | `KomatsuMidori_FinalCanonical_4View.png`、`Chibi_Canonical_Proportion_Blueprint.png`、`Tools/audit_character_proportions.py` |
| **面部球形法线传递（NPR 铁律）** | **`Part_Head.obj` 禁止使用硬面法线！**必须以略偏头骨后下方的球心 `(0, ymin + 0.42·H, zc - 0.10·D)` 计算平滑椭球法线 `normalize(dx, 0.72·dy, dz)` 并以 `ModelImporterNormals.Import` 导入 Unity（`Part_FacePlate.obj` 同源对齐），彻底消除 3/4 与斜俯视角下的脸颊多边形脏影及脸部误触发折角内线 | `Tools/process_tripo_chibi.py`、`Tools/process_sumire_chibi.py`、`Chu2uCoreAssetsBuilder.cs` |
| **造型与色板** | 块面低模 Q 版 + **等粗极细铁丝棍四肢（严禁人手人脚！）** + **刻意放大的圆鼓团手/手套（≥ 4.5× 臂棍宽）与宽厚大鞋靴（≥ 5.5× 腿棍宽）**；**16 色纯色调色板贴图**（`16×16` PNG，`FilterMode.Point`，每面 UV 严格落色块像素中心，杜绝 AI 杂乱 UV 接缝与旋转闪烁） | `Tools/process_tripo_chibi.py` |
| **特征强化与低限度纹理变化（黄金美术准则）** | **准则 A · 标志性特征强化**：在 `53 px/m`（单人仅 `63~68 px`）下，一切高辨识度设计元素（如**单侧大盘发、头花/帽饰、垂落缎带、高对比领结、特色尾巴/翅膀/道具**）必须刻意放大并突破身体剪影边界（例如尾巴从正面视角也要越过手臂/肩侧清晰探出），绝不让特色设计被躯干遮挡或被低像素吞没。<br>**准则 B · 复杂花纹简化但保留低限度纹理变化**：严禁将细碎蕾丝/刺绣直接堆成噪点，但**同样严禁过度简化成一整块单调纯色块**！大面积服装在保持 16 色纯色调色板（0 UV 杂色）的前提下，必须保留**对称、克制、低限度的层次与节奏**（如束腰腰封分色、上下双层对称错位格纹/双色百褶交替、360° 对比色蕾丝底边、少量大块对称几何花纹贴片），做到远看剪影干净、近看节奏丰富、旋转零闪烁 | Stage 0 设计转译、Stage 2 着色分件、Stage 5 实机验收 |
| **铁丝棍与大头手脚量化门禁** | **严禁拟人粗臂/大腿/小腿肚/五指细节**！手臂与腿部必须为等粗细铁丝杆（`杆宽 ≈ 发顶高的 2.0%~2.6%`，即 `0.024~0.030 m`，在 `720 px` 规范图中仅 `11~14 px`）；借助铁丝棍留白最大化放大末端体量：**单手/手套圆团宽 `0.12~0.15 m`（`~58~68 px`）**、**单靴正宽 `0.15~0.19 m`（`~70~84 px`）、侧厚 `~0.24 m`（`~110 px`）** | Stage 0 专项审查、`Tools/audit_character_proportions.py` |
| **表情贴片风格** | 独立曲面 `Part_FacePlate.obj`（平滑法线，外偏 `+0.015 m`）+ **`256×128`（`4×2`，单格 `64×64`）**图集：**无高光哑光渐变大眼**（`sparkle_level = 0`）+ **加粗眉毛与上睫毛**（防 `53 px/m` 吞线）+ **极简少像素嘴巴**（自然下位不抬高） | `Tools/generate_komatsu_face_sheet.py`、`Tools/extract_face_atlas.py`、`Chu2u_PixelFacePlate.shader` |
| **头发前置隔离** | 仅头发材质 `M_<Char>_Hair` 设 `_StencilRef = 4`，其余所有身体/头饰/地板/墙体均为 `0`；`FacePlate` Pass 2 设 `Stencil { Ref 4, Comp Equal }` + `Cull Back`，`_EyeMaskMinY = 0.42`、`_OverHairAlpha = 0.72`（正视透眉眼，背面/墙后 0 透穿） | `Chu2u_PixelFacePlate.shader`、`Chu2u_PixelToonLit.shader` |
| **12 FPS 离散动画** | 两层分离铁律：Layer 1 顶层仅程序化平滑 XZ 位移；Layer 2 全部关节旋转/上下起伏/表情眨眼锁死同一 **`12 FPS`** 拍点；上下起伏严格为 `1/53 m` 整像素倍（`0 / +1px / +2px`），Idle/Walk/Battle 头部锁死 `0°` 零微抖；转台每 `0.5s`（6 拍）离散步进 `22.5°` | `ChibiArticulatedRig.cs`、`PixelCharacterTurntable.cs` |

---

## 二、标准作业流程 A：新建角色全链路（SOP-A）

> **核心原则：先定小人四视图并过审，再花 Tripo 额度建模；绝不拿未转换风格的 2D 写实/二次元立绘直接喂给 Tripo。**

### Stage 0：原立绘 → 终版比例对齐的低模小人四视图立绘转换（⛔ 强制人工审核 + 比例标尺门禁）

1. **收集输入参考（必须使用终版四视图！）**：
   - 目标角色官方原立绘与 Q 版参考（如 `Docs/References/03_Sumire_枝堇/Official/*`、`FanArt_And_Chibi/*`）；
   - **唯一风格与比例锚点**：[KomatsuMidori_FinalCanonical_4View.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_FinalCanonical_4View.png)（由小松绿**最终校准版 3D Prefab** 直出，已自带斜下视角大头厚头补偿，与游戏内最终效果 1:1 一致！）与 [Chibi_Canonical_Proportion_Blueprint.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Chibi_Canonical_Proportion_Blueprint.png)。
   - ⚠️ **严禁**再使用旧版未校准的 `StyleRef_LowPolyChibi_4View.jpg`。
2. **风格与终版比例转译要点（必须严格对齐 7 条标尺线）**：
   - **构图布局**：深灰纯色背景（`#3A353A`），横向并排 4 视图（**正视图 / 3/4 微斜前视图 / 背面正视图 / 正侧面视图**，画幅比例约 `2.39:1`），脚底对齐同一水平基线，正交无透视畸变。
   - **头身比例铁律（照抄终版小松绿标尺，严禁画成窄长鸡蛋头或大长腿！）**：
     - **发顶（不含高帽）= `100%`（`1.18m`）**、**下巴 = `57%`（`0.675m`）**、**髋部/裙摆底 = `30.5%`（`0.36m`）**；
     - **大宽圆萌头**：头部含头发必须是**横宽圆润的块面轮廓（`发宽/发高 ≈ 1.15~1.25`，`发宽/身宽 ≈ 1.75~1.90`）**，侧视图头骨前后厚度饱满（`头厚/头宽 ≈ 1.0`），切忌收窄拉长；
     - **铁丝棍四肢 + 夸张放大手脚铁律（⛔ 独立专项审查项！）**：
       - **严禁人手人脚**：绝对禁止出现拟人化的大腿、小腿肚、膝盖、前臂、手腕锥度或分指人手；
       - **等粗极细铁丝棍**：四肢统一为**等粗细圆柱铁丝杆**（宽度仅占发顶总高 `2.0%~2.6%`，在 `720px` 规范图中仅 `11~14 px`），腿+靴总高严格控制在 **`30.5%`**；
       - **刻意放大的圆鼓大手与宽厚大靴**：利用铁丝棍留出的视觉空间，将手部/手套做成饱满圆鼓的低模团块（直径约发顶高的 `10%~12%`，≥ `4.5×` 臂棍粗细），将鞋靴做成厚实宽大的圆头方块靴（正宽约发顶高的 `13%~15%`、侧厚 `~20%`，≥ `5.5×` 腿棍粗细），同时确保 Tripo Smart Mesh P2 自动生成独立水密拓扑岛。
   - **面部规范**：大块无高光哑光渐变方形/微圆眼睛（位于头高 `59%~78%` 偏大面积）+ 粗直深色上睫毛 + 极简小 `u` 嘴（居中自然下位）。
   - **细节几何化简化 + 特征强化 & 低限度纹理变化（黄金美术准则）**：
     - **特征强化**：刻意放大并强化高辨识度设计（单侧盘发、头花、垂落缎带、特色尾巴/道具等），确保不仅在侧/背面可读，从**正面视角与 `53 px/m` 下也能清晰探出剪影边界**；
     - **克制简化且拒绝单调**：将原立绘中的透明蕾丝、薄纱、细碎刺绣、复杂褶皱**转译为厚实可读的纯色低模几何块面**，同时在大面积服装（裙摆/外套）上**保留最低限度的对称纹理变化与色彩层次**（如高腰腰封分色、对称上下双层错位格纹/双色百褶、对比色底裙蕾丝边与对称大块几何花纹贴片），防止深色大块面在 `53 px/m` 下糊成单调纯色团。
   - **不对称特征锁定**：明确区分左右侧饰品（如右侧头花、左腿饰带、单侧挎包等），保证正/背/侧四视图左右位置完全自洽。
3. **⛔ 三重审核门禁（MANDATORY GATE — 未通过严禁调 Tripo！）**：
   - **门禁 1 · 定量 7 线标尺自检**：生成四视图候选图后，先将 `Chibi_Canonical_Proportion_Blueprint.png` 的关键水平线（发顶 `100%`、眼顶 `78%`、下巴 `57%`、肩 `44%`、髋线 `30.5%`、脚底 `0%`）与小松绿发宽/身宽/侧头厚竖线叠加对照——若明显头偏窄/头偏小/头偏扁/腿偏长，直接重绘 Stage 0，不要硬喂 Tripo！
   - **门禁 2 · 铁丝棍四肢与放大手脚专项审查（Wire-Stick & Oversized Extremities Gate）**：逐一核对正/3/4/背/侧四视图，确认四肢确为**等粗极细铁丝棍（`2.0%~2.6%` 身高，0 拟人腿/臂肉感）**、手部/手套为**夸张放大的圆鼓团块（≥ `4.5×` 臂棍宽）**、鞋靴为**夸张放大的宽厚圆头靴（≥ `5.5×` 腿棍宽）**；凡出现“人手人脚”或瘦小细靴的候选图一律打回重做！
   - **门禁 3 · 人工审核提交**：把纯图四视图与 1:1 小松绿 7 线标尺叠图对照板一并提交用户审核，确认**角色辨识度、终版大头比例一致度、铁丝棍+大手大靴风格、服装简化、配色与背面/侧面自洽**；**仅在用户明确批准后**，才允许进入 Stage 1 调用 Tripo MCP。

---

### Stage 1：裁切标准三视图 + Tripo Smart Mesh P2 建模

1. **等基线正方形裁切**：
   - 从过审的四视图中裁切 3 张等身高基线的正方形参考图（纯深灰背景）：
     - `front.png`（正视图）
     - `back.png`（背面正视图）
     - `left.png`（**角色自身左侧**视图，即人物朝向画面左侧）
2. **上传并调用 Tripo MCP**：
   - 使用 `tripo_create_image_upload_grant` 上传三视图；
   - 调用 `tripo_multiview_to_model`：
     - `family = "smart_mesh"`
     - `model_version = "Nexus-v2.0-20260801"`（P2）
     - `quad = true`、`face_limit = 2500~3500`
     - `texture = true`、`delight = true`
     - 若角色含不对称发饰/尾巴/道具，**务必省略 `symmetry`**。
3. **导出与基线归档**：
   - 导出 `OBJ + JPG` 存至：
     - `UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/RawBaseline/Mesh_<CharName>_RawTripo.obj`
     - `UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/RawBaseline/Tex_<CharName>_RawTripo.jpg`
   - 保留原模作为 `PixelStabilityLab` 该角色排 0 号位的原始比例与剪影对照组。

---

### Stage 2：拓扑岛分件 + 16 色纯色调色板 UV + 关节轴心清单

1. **编写/复用拆分脚本**：
   - 参考 [process_tripo_chibi.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/process_tripo_chibi.py)，为新角色建立专属配置或参数化脚本（定义 16 色纯色调色板与各拓扑岛语义归类）。
   - 若角色包含标志性背部动态部件（如**枝堇的弯曲紫叶藤蔓尾巴**），可按需并入 `Torso` 或单独拆出 `Part_Tail.obj`（轴心放尾根，挂在 `TorsoPivot` 下随 `12 FPS` 离散摆动）。
2. **终版比例归一化与审计（⚠️ 禁止盲目叠加 `1.20×` 头部拉伸！）**：
   - **高度基准**：以 **发顶（`Hair Ymax`，不含高帽/天线）对齐 `1.18 m`** 为主锚点进行统一缩放（若原模已按终版四视图生成，**默认 `--head-scale-x 1.00 --head-scale-y 1.00 --head-scale-z 1.00 --head-lift 0.00`**；仅旧版小松绿因采用校准前原图才用了 `1.20×` 补救，新角色切勿机械照抄导致鸡蛋头！）。
   - **自动比例审计（必跑！）**：分件导出后立刻运行 [audit_character_proportions.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/audit_character_proportions.py) 对照小松绿终版 12 项包围盒指标：
     ```powershell
     python Tools/audit_character_proportions.py <CharName>
     ```
     仅对超出绿色容差带的指标施加**残差微调**（例如若某轴偏差 `±5~10%` 才微调对应轴缩放），直至 **12/12 项尽量全 PASS**！
3. **产物检查清单**（输出于 `UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/`）：
   - `Part_Head.obj`（纯净肤色、0 烘焙五官、**强制球形法线传递 `spherical_normals=True`** 杜绝脸颊多边形脏影）；
   - `Part_Torso.obj`、`Part_Hair.obj`（与头骨严格分离）、`Part_HeadAcc.obj`、`Part_ArmL.obj`、`Part_ArmR.obj`、`Part_LegL.obj`、`Part_LegR.obj`（均采用硬面法线 `flat_normals=True`，原点即解剖关节轴心）；
   - `Part_FacePlate.obj`（贴合脸部前曲面，平滑法线 `flat_normals=False`，外偏 `+0.015 m`，UV `[0..1]×[0..1]` 矩形映射）；
   - `Tex_<CharName>_Palette.png`（`16×16` 纯色调色板，通常 `< 300 B`）；
   - `rig_manifest.json`（含 `pivots_unity_lh` 左手系关节轴心坐标）。

---

### Stage 3：8 表情 `FacePlate` 像素图集生产（`256×128`）

固定 `4×2 = 8` 槽位契约（与 [ChibiArticulatedRig.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/ChibiArticulatedRig.cs) 的 `ChibiExpression` 枚举严格对应）：

| 索引 | 枚举名 | 行/列 | 视觉规范要点 |
| :---: | :--- | :---: | :--- |
| `0` | `Idle` | R0C0 | 标志性无高光哑光渐变大眼 + 自然下位极简小 `u` 嘴 |
| `1` | `Blink` | R0C1 | 平滑加粗闭眼睫毛弧线 + 极简小 `u` 嘴 |
| `2` | `Happy` | R0C2 | 粗弧 `^ ^` 笑眼 + 腮红 + 简洁纯色 `D` 笑嘴 |
| `3` | `Battle` | R0C3 | 无高光锐利眼 + **加粗下压斜眉（14~18px）** + 简洁坚定短横 `—` 嘴 |
| `4` | `Surprised` | R1C0 | 纵向微拉大无高光眼 + 加粗挑眉 + 简洁小圆 `o` 嘴 |
| `5` | `Hurt` | R1C1 | 粗实 `> <` 挤眼 + 加粗八字眉 + 简洁小倒弧 `∩` 嘴 |
| `6` | `Sleepy` | R1C2 | 无高光半垂厚眼睑 + 加粗困倦眉 + 极简小圆点 `•` 嘴 |
| `7` | `Smug` | R1C3 | 无高光半眯眼 + 加粗俏皮眉 + 简洁紧凑 `:3` 猫嘴 |

**两条并存生产路线**：
- **路线 A（代码超采样转像素，最稳可控）**：参考 [generate_komatsu_face_sheet.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/generate_komatsu_face_sheet.py) 编写 `Tools/generate_<char>_face_sheet.py`，在 `1024×512`（单格 `256×256`）矢量绘制后 LANCZOS 下采样并清理半透杂边，输出 `Tex_Face_<CharName>_Sheet.png`（`256×128`）与 `4×` 预览图。
- **路线 B（平涂肤底排图自动扣底提取）**：若先生成或手绘了一张均匀肤色背景的 `4×2` 表情排图，运行 [extract_face_atlas.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/extract_face_atlas.py)：
  ```powershell
  python Tools/extract_face_atlas.py --src <raw_4x2_sheet.png> --out UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/Tex_Face_<CharName>_Sheet.png --cell-size 64
  ```

---

### Stage 4：Unity 材质、Prefab 组装与 `PixelStabilityLab` 注册

1. **在 [Chu2uCoreAssetsBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/Chu2uCoreAssetsBuilder.cs) 新增构建方法 `Build<CharName>ArticulatedPrefab`**：
   - 导入 `Tex_<CharName>_Palette.png`（`FilterMode.Point`, `Clamp`, 无 Alpha）与 `Tex_Face_<CharName>_Sheet.png`（`FilterMode.Point`, `Clamp`, 保留 Alpha）；
   - 创建 3 个标准材质（`Assets/_Project/Art/Palettes/`）：
     - `M_<CharName>_Palette.mat`：`Chu2u/PixelToonLit`，`_ShadowTint=(0.64,0.68,0.82)`，`_OutlineWidth=0`，`_StencilRef=0`，**`_InternalOutlineMask=1`**；
     - `M_<CharName>_Hair.mat`：同上，仅 **`_StencilRef=4`**（供眼睛前置透刘海）；
     - `M_<CharName>_FacePlate.mat`：`Chu2u/PixelFacePlate`，`_Cols=4`，`_Rows=2`，`_EyeMaskMinY=0.42`，`_OverHairAlpha=0.72`，`_AlphaCutoff=0.15`；
   - 按 `rig_manifest.json` 组装关节树：`Visuals (PixelPolicyNode: SnapToCameraGrid + Quantized16Dir)` → `TorsoPivot`（含 `HeadPivot`[`Head`/`Hair`/`HeadAcc`/`FacePlate`]、`ArmLPivot`、`ArmRPivot`、`TailPivot(可选)`）+ `LegLPivot` + `LegRPivot`，挂 `ChibiArticulatedRig` 与脚底 `FootShadow`，保存为 `Assets/_Project/Prefabs/Characters/PF_Unit_<CharName>.prefab`。
2. **在 [PixelStabilityLabBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/PixelStabilityLabBuilder.cs) 的 `Zone1_Characters` 新增该角色专属一排**：
   - `Row00_KomatsuMidori`（`z = +2.2`）
   - `Row01_Chu2u`（`z = -0.4`）
   - `Row02_Sumire`（`z = -3.0`，原 `Row02_Reserved_FutureCharacter` 槽位）
   - 后续新角色按 `Δz = -2.6m` 顺延并扩展 `StudioFloor_Unified` Z 长度；
   - 每排固定陈列 6 位：`00_RawTripo 基线`、`01_Idle`、`02_Walk`、`03_Happy`、`04_Back（背面防透穿检视）`、`05_Turntable16D（16 向离散转台）`。
3. **执行重建**：在 Unity Editor 中依次运行 `Rebuild<CharName>Prefab()` 与 `PixelStabilityLabBuilder.RebuildLab()`。

---

### Stage 5：实机验收、黄金归档与回归测试

进入 `PixelStabilityLab.unity` Play Mode（默认 `53 px/m` + `4 邻域内描边` + `柔和内线 0.65`）逐项打卡：

- [ ] **比例审计与标尺叠图（新增强制门禁）**：运行 `python Tools/audit_character_proportions.py <CharName>` 检查 12 项黄金比例，并用 [ChibiCanonicalTurnaroundRenderer.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs) 渲染无框正交四视图与小松绿同框 1:1 叠标尺验证（发顶 `1.18m`、下巴 `0.675m`、头宽/身宽 `≈1.84×`、头厚饱满、腿长一致）；
- [ ] **铁丝棍四肢与放大手脚专项验收**：确认四肢在高清正交与 `53 px/m` 下均呈现清晰的等粗极细铁丝棍剪影（无拟人腿臂变粗），手套圆鼓体量饱满、鞋靴宽厚稳重（单靴宽 `0.14~0.19m`），零外扩变胖；
- [ ] **特征强化与低限度纹理变化验收**：在 `53 px/m` 正面/3/4/侧/背面逐项核对，确认所有标志性特征（盘发/头花/缎带/尾巴等）在正面与远景均有清晰醒目剪影，且裙摆/服装保留了对称、干净、不单调的色块与层次节奏；
- [ ] **面部球形法线洁净度验收**：在正视与 3/4 斜视（高清与 `53 px/m`）下确认脸颊/下巴光影过渡干净柔和，**0 三角面硬切脏影、0 脸部杂散折角内线**；
- [ ] **描边与背景纯洁度**：角色周边地板 **0 浅灰外环 / 0 亮边**；角色内部折线（帽檐/刘海/衣领/袖口/饰品）清晰柔和；
- [ ] **Stencil 透发与背面零透穿**：正面/3/4 视角粗眉大眼自然透出刘海；`04_Back` 背面与墙体遮挡下 **0 眼睛透穿**；
- [ ] **8 套表情全检**：按 `[F7]` 轮播 `0..7` 全部 8 套表情，确认无高光质感统一、眉毛不丢失、嘴巴干净不脏；
- [ ] **12 FPS 离散零蠕动**：Idle / Walk / Happy / Turntable 均严格按整像素阶跃与统一 12 FPS 拍点步进；
- [ ] **归档与回归**：
  - 输出并保存 `Docs/Design/CharacterArchive/<CharName>_Golden_MultiView_Archive.png` 与 `<CharName>_8Expressions_Live_Showcase.png`；
  - 确认 0 Shader 编译错误、0 Console 报错、Play Mode 已退出、全部 EditMode 单元测试通过（`57/57` PASS）、UTF-8 校验 `UTF8_BAD=0` 后提交。

---

## 三、标准作业流程 B：编辑与修改已有角色（SOP-B）

修改已有角色时，**按改动类型严格对应到最小变更入口**，切勿直接手改 `.prefab` 或 `.mat` 后忘记同步构建器代码（否则下次 `RebuildLab` 会被覆盖！）：

| 修改需求 | 唯一权威改动入口 | 重建命令 / 操作 | 必做验证 |
| :--- | :--- | :--- | :--- |
| **调整身高 / 头宽 / 头高 / 头厚 / 颈部抬升** | `Tools/process_tripo_chibi.py`（调整 `--height`、`--head-scale-x/y/z`、`--head-lift` 参数） | 重跑 `process_tripo_chibi.py` → `Rebuild<Char>Prefab()` → `RebuildLab()` | 核对正视 + 正侧 `Z/Y` 头厚、领口无开缝 |
| **修改角色色板颜色 / 修复局部面片分色** | `Tools/process_tripo_chibi.py` 中的 `*_PALETTE` 与分岛着色规则 | 重跑 `process_tripo_chibi.py` → `Rebuild<Char>Prefab()` | 检查 `Tex_*_Palette.png` 仍为 Point 采样无渗色 |
| **修改某套表情（眼型/瞳色/眉粗/嘴型）** | `Tools/generate_<char>_face_sheet.py`（或重绘 `4×2` 排图后跑 `Tools/extract_face_atlas.py`） | 生成覆盖 `Tex_Face_<Char>_Sheet.png` → `AssetDatabase.Refresh()` | 在 Lab 按 `[F7]` 截全 8 套 `53 px/m` 表情图核对 |
| **调整透刘海透明度 / 透发高度阈值** | `Chu2uCoreAssetsBuilder.cs` 中 `faceMat` 的 `_EyeMaskMinY`（默认 `0.42`）与 `_OverHairAlpha`（默认 `0.72`） | `Rebuild<Char>Prefab()` | 核对刘海遮眼处眉毛清晰度 + 嘴巴不透发 |
| **调整角色阴影色 / 内描边开关** | `Chu2uCoreAssetsBuilder.cs` 中 `_ShadowTint`、`_InternalOutlineMask`（角色必为 `1`）、`_StencilRef`（头发 `4` / 其余 `0`） | `Rebuild<Char>Prefab()` → `RebuildLab()` | 检查地板 0 外环 + 角色内线清晰 |
| **调整待机/行走/欢呼/受击离散动作** | [ChibiArticulatedRig.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/ChibiArticulatedRig.cs)（必须维持 `Texel = 1f / PixelGrid.WorldPixelsPerMeter` 整像素起伏与 12 FPS 拍点！） | Unity 重编译后进 Play Mode | 运行 `PixelWorldTests` 验证 12 FPS 同步与零蠕动 |
| **完全更换角色 3D 底座模型** | 走 SOP-A Stage 0 → 5，替换 `RawBaseline/` 并重跑拆分脚本 | 全量重建 Prefab + Lab + 更新归档图 | 执行 Stage 5 全套 6 项验收清单 |

---

## 四、项目角色资产目录与归档总览

```text
Docs/
  Design/
    Tripo_Chibi_Articulated_Pipeline_Spec.md          # 本文档（唯一权威角色生产与修改 SOP v2.1）
    CharacterArchive/
      KomatsuMidori_FinalCanonical_4View.png          # Stage 0 唯一权威终版四视图参考（1720x720 无字直出）
      Chibi_Canonical_Proportion_Blueprint.png        # 终版 7 线比例蓝图（发顶/眼/下巴/肩/髋/脚底）
      KomatsuMidori_Golden_MultiView_Archive.png      # 小松绿黄金多视图实机归档（已定档）
      KomatsuMidori_8Expressions_Live_Showcase.png    # 小松绿 8 表情实机归档（已定档）
  References/                                         # 本地参考（.gitignore 排除，严禁入库）
    01_Chu2u_羽啾/                                     # 羽啾官方立绘 + BREAK_URP 3D 渲染参考
    02_Viridis_小松绿/StyleRef_Komatsu_FinalCanonical_4View.png  # 终版四视图镜像（旧版 StyleRef_LowPolyChibi_4View.jpg 已废弃）
    03_Sumire_枝堇/                                    # 枝堇官方 3 差分立绘 + Q 版 + 小粉螈参考
Tools/
  audit_character_proportions.py                      # 12 项黄金包围盒比例自动审计工具（必跑门禁）
  process_tripo_chibi.py                              # Tripo OBJ -> 9 分件 + 16 色板 UV + FacePlate + rig_manifest
  generate_komatsu_face_sheet.py                      # 矢量超采样 -> 256x128 无高光 8 表情图集生成器模板
  extract_face_atlas.py                               # 平涂肤底 4x2 表情排图 -> 256x128 透明图集扣底工具
UnityProject/Assets/_Project/
  Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs  # 统一正交四视图棚拍导出器（与蓝图 1:1 像素对齐）
  Art/Models/Characters/<CharName>/                   # RawBaseline/ + Part_*.obj + Tex_* + rig_manifest.json
  Art/Palettes/                                       # M_<CharName>_Palette / _Hair / _FacePlate / _RawTripo
  Prefabs/Characters/PF_Unit_<CharName>.prefab        # 运行时可复用角色 Prefab
  Scenes/PixelStabilityLab.unity                      # Zone1_Characters 永久一角色一排校准区
```
