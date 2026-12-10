# Chu2uDungeon 角色资产创建与修改标准作业规范（SOP v3.0 · 双参考分权 + 两段式高质感低模印象流 + 共享头脸俯视适配 + 精细脸饰独立件）

> **生效状态**：正式生产规范 v3.0（汲取「小松绿 / 枝堇 / 羽啾」实机经验与「丢丢」Stage 0 教训全面升级）  
> **适用范围**：所有主角 / 同期队友 / SP 隐藏角色的 **新建生产（SOP-A）** 与 **后期微调/迭代（SOP-B）**  
> **核心铁律 · 双参考彻底分权（严禁“画质降维环”！）**：
> - **上游生图 & Tripo 重建的唯一风格质感母图**：[KomatsuMidori_ClayLowPoly_StyleMaster.jpg](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg)（镜像：`Docs/References/02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg`）。
>   - 该图具备 **Blender 级哑光低模雕塑体积感 + 暖棚拍软 AO + 自然可爱 2 头身比例**，是生图颜值与 Tripo 深度/法线/体块重建成功率的唯一源头！
>   - ⛔ **严禁**拿 Unity 引擎 4 阶扁平 Toon 截图（`*_FinalCanonical_4View.png`）或硬拉头高的俯视补偿图去当生图风格参考（会导致“复印机再复印”扁平化，且 Tripo 在拉扯过的俯视比例上生成的头发/领口/脸颊质量大幅下降）！
> - **下游 Stage 2 引擎标准化 & 俯视比例适配标尺**：
>   - **共享标准头骨与表情贴片底座**：`UnityProject/Assets/_Project/Art/Models/Characters/_Shared/Canonical_Head.obj` & `Canonical_FacePlate.obj`（由 [build_shared_canonical_head.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/build_shared_canonical_head.py) 直出，已自带球形法线、宽平脸颊坡度与充足眉眼/嘴巴俯视余量，UV 锁定 Swatch 0 自动继承各角色肤色）；
>   - **引擎实机校准参考图与 7 线蓝图**：[KomatsuMidori_FinalCanonical_4View.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_FinalCanonical_4View.png) & [Chibi_Canonical_Proportion_Blueprint.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Chibi_Canonical_Proportion_Blueprint.png)；
>   - **自动比例审计工具**：[audit_character_proportions.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/audit_character_proportions.py) & [ChibiCanonicalTurnaroundRenderer.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs)。
>   - 也就是：**上游（Stage 0A → 0B → Tripo）只追求自然美观的高质感低模雕塑原胚；下游（Stage 2 Python + Unity）再把原胚的头脸替换/适配到俯视友好的终版全队统一比例（头高、脸区大小、脖子抬升、16 色纯色调色板）！**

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
| **共享标准头脸底座（SOP v2.5 铁律）** | **所有新建人形角色必须直接挂载 `_Shared/Canonical_Head.obj` + `_Shared/Canonical_FacePlate.obj`**（仅把 Tripo 生成的 `Part_Hair` 与 `Part_HeadAcc` 拼到标准头骨上，按需微调 Z 对齐保证 `+4.0 cm` 刘海余量）！永久锁定宽平脸颊坡度、`0.433×0.441×0.443 m` 饱满球形法线头骨、UV Swatch 0 自动随角色变肤色，以及 **绝对毫米 FacePlate 常量（`half_w = 0.192 m`, `y_bot = chin + 0.038 m`, `y_top = chin + 0.260 m`）**，彻底根绝不同角色脸颊斜率不一致、俯视眼睛怼出脸外、眼距/眼高漂移和嘴巴空间不足问题 | `Tools/build_shared_canonical_head.py`、`_Shared/Canonical_*.obj`、`Tools/process_chu2u_chibi.py` |
| **面部球形法线传递（NPR 铁律）** | **`Part_Head.obj` 禁止使用硬面法线！**直接复用已烘焙球形法线的 `_Shared/Canonical_Head.obj`（或自行按球心 `(0, ymin + 0.42·H, zc - 0.10·D)` 计算平滑椭球法线 `normalize(dx, 0.72·dy, dz)` 并以 `ModelImporterNormals.Import` 导入），彻底消除 3/4 与斜俯视角下的脸颊多边形脏影及脸部误触发折角内线 | `Tools/build_shared_canonical_head.py`、`Tools/process_tripo_chibi.py`、`Tools/process_sumire_chibi.py` |
| **无鞋长袜角色脚部规范（SOP v2.5）** | 对不穿鞋的长袜角色（如羽啾），**严禁**做成扁鸭掌或圆滚滚大球！必须做成**高筒袜柱（`Y = 0..0.212 m`、`W ≈ 0.100~0.110 m`，顶带清晰横条袜口，高度对齐全队 `0.21 m` 底盘锚点）+ 底端沿 `+Z` 顺滑前挤的软袜脚尖**，上方保留短萌裸肤铁丝大腿段；审计时传 `--shoeless` 参数 | `Tools/process_chu2u_chibi.py`、`Tools/audit_character_proportions.py` |
| **造型与色板** | 块面低模 Q 版 + **等粗极细铁丝棍四肢（严禁人手人脚！）** + **刻意放大的圆鼓团手/手套（≥ 4.5× 臂棍宽）与宽厚大鞋靴（≥ 5.5× 腿棍宽；无鞋长袜走高筒袜柱）**；**16 色纯色调色板贴图**（`16×16` PNG，`FilterMode.Point`，Swatch 0 固定为肤色供标准头骨复用） | `Tools/process_tripo_chibi.py` |
| **双图集表情、防吞线与情绪泡泡（SOP v2.6）** | 统一复用 `_Shared/Canonical_FacePlate.obj` + **通用 `256×256`（`4×4`, 槽位 `0..15`）+ 角色特化 `256×128`（`4×2`, 槽位 `16..23`）** 双图集；`Chu2u_PixelFacePlate.shader` 通过 `_ExprIndex < _CommonCount (16)` 采样 `_BaseMap`、`>= 16` 采样 `_UniqueMap` 实现单材质零切换；2D 眼框维持无高光哑光大眼 + 加粗眉毛与几何符号眼（`Dizzy/DefeatKO/Starry/Blank`）；头顶 `OverheadEmotionBubble` 挂于 `EmotionBubbleSocket`，采样 `384×512`（`6×8`）`Tex_EmotionBubbles_Sheet.png` | `Chu2u_PixelFacePlate.shader`、`Tools/face_atlas_common.py`、`Tools/generate_*_face_sheet.py`、`OverheadEmotionBubble.cs` |
| **头发前置隔离** | 仅头发材质 `M_<Char>_Hair` 设 `_StencilRef = 4`，其余所有身体/头饰/地板/墙体均为 `0`；`FacePlate` Pass 2 设 `Stencil { Ref 4, Comp Equal }` + `Cull Back`，`_EyeMaskMinY = 0.42`、`_OverHairAlpha = 0.72`（正视透眉眼，背面/墙后 0 透穿），双 Pass 共享单一 `UnityPerMaterial` CBUFFER 兼容 WebGL2 GLES3x | `Chu2u_PixelFacePlate.shader`、`Chu2u_PixelToonLit.shader` |
| **12 FPS 通用动作库、Socket 与地板物理（SOP v2.6）** | 两层分离铁律：Layer 1 顶层仅程序化平滑 XZ 位移；Layer 2 由 `ChibiAnimClip`（`ScriptableObject`）/`ChibiAnimLibrary`（20 套通用动作 `0..19`）/`ChibiAnimOverrideSet` 锁死同一 `ActorAnimationClock` **`12 FPS`** 拍点驱动 `Visuals/RigRoot` 关节旋转与 `rootOffsetLocal`（纵向按 `1/53 m` 整像素量化）；统一装配 `HandRSocket / HandLSocket / OverheadItemSocket / EmotionBubbleSocket`；`PixelSpringBone` 默认开启 `enableFloorCollision = true`（`floorPlaneY = 0.02f`），倒地零穿地板；转台每 `0.5s`（6 拍）离散步进 `22.5°` | `ChibiAnimClip.cs`、`ChibiAnimLibrary.cs`、`ChibiArticulatedRig.cs`、`PixelSpringBone.cs` |

---

## 二、标准作业流程 A：新建角色全链路（SOP-A v3.0）

> **核心原则**：
> 1. **先用高质感单人低模印象图（Stage 0A）把颜值与设计定到 100% 满意，再转高质感 Tripo 专用四视图（Stage 0B），最后才花 Tripo 额度建模**；
> 2. **上游用自然美观的雕塑级低模比例与软 AO 棚拍质感讨好 Tripo，下游靠 Stage 2 共享头脸替换与俯视比例适配统一全队观感**；
> 3. **绝不拿未转换风格的 2D 立绘直接喂 Tripo，也绝不拿 Unity 扁平截图反过来当生图风格参考！**

### Stage 0A：原立绘 → 单人高质感哑光低模印象图（LookDev 定妆 · ⛔ 强制人工选图门禁）

1. **输入参考**：
   - 目标角色原立绘 / 官方设定 / Q 版参考；
   - **唯一画风与体积质感母图**：[KomatsuMidori_ClayLowPoly_StyleMaster.jpg](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg)（温暖的哑光黏土/木偶低模 3D 渲染风格：柔和棚拍软 AO、清晰折面厚度、立体发簇、纯净纯色块面，**禁止扁平 2D 纸片感与写实 PBR 杂纹**）。
2. **产出目标（2~3 个高质量单人候选图并排选优）**：
   - 只画**单人正视或微 3/4 全身大图**（深灰纯色棚拍背景 `#3A353A`），把 100% 画幅像素集中在：
     - **角色颜值、脸部魅力与辨识度**（大块无高光哑光渐变眼睛 + 粗直深色上睫毛 + 简洁小 `u` 嘴）；
     - **自然和谐的低模手办比例**（与 `KomatsuMidori_ClayLowPoly_StyleMaster.jpg` 同款自然可爱 2 头身比例——**此步不要强行拉长头或拉长脖子**！）；
     - **铁丝棍四肢 + 刻意放大的圆鼓团手 & 宽厚大鞋/高筒袜**（严禁人手人脚与瘦小鞋）；
     - **标志配饰与服饰的 3D 块面化雕塑转译**（如大泪滴眼镜、动物耳、头饰、裙摆/领结/尾巴，均需画出厚实立体块面而非 1px 细线）。
3. **⛔ 门禁 0A**：将 2~3 版单人印象图拼板提交用户挑选或提出微调意见；**未通过颜值与设计定妆，严禁进入 Stage 0B**。

### Stage 0B：过审 0A 印象图 → Tripo 专用高质感低模四视图（Turnaround · ⛔ 强制审核门禁）

1. **输入锚点（锁定两张图，各司其职）**：
   - **外观/人设/配色锁定**：Stage 0A 用户选定的单人印象图；
   - **4 视图构图 + 棚拍软 AO 雕塑质感锁定**：[KomatsuMidori_ClayLowPoly_StyleMaster.jpg](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg)。
2. **四视图工程化要求（面向 Tripo Smart Mesh P2 优化）**：
   - 横向并排 4 视图（**正视图 / 3/4 微斜前视图 / 背面正视图 / 正侧面视图**），深灰纯色背景 `#3A353A`，脚底对齐同一水平基线，正交无透视畸变；
   - **保留柔和棚拍光影与块面缝隙软 AO**（给 Tripo 清晰的法线、厚度与层级信号），同时避免细碎杂点贴图；
   - **四向严格自洽**：正/3/4/背/侧的不对称发夹、马尾/尾巴、衣领背带、鞋底厚度严格一致；发块外轮廓饱满（侧视图后脑圆润不扁头），四肢保持等粗极细铁丝棍 + 放大圆手大鞋；
   - **精细镂空脸部饰品（如眼镜、细长吊坠）分离策略（重要！）**：
     - 凡角色戴有**眼镜 / 细框耳环 / 精致垂坠脸饰**，0A 印象图完整绘制定颜值；
     - 0B 喂给 Tripo 的版本建议输出 **「摘镜净脸四视图」**（或明确标定在 Stage 2 剥离），防止 Tripo 把细黑框融进脸颊/刘海并破坏脸部曲面；进 Stage 2 挂载 `_Shared/Canonical_Head.obj` 与 `FacePlate` 后，再单独用脚本构建**对称、厚实、像素可读的独立低模件（如 `Part_Glasses.obj`）**装回 `HeadPivot` 前方，必要时给垂坠件挂 `PixelSpringBone`！
3. **⛔ 门禁 0B（MANDATORY GATE — 未通过严禁调 Tripo！）**：
   - 逐项核对 **质感是否保持了小松绿原图的软 AO 立体块面（0 扁平退化）**、**正/背/侧四向是否自洽**、**是否维持极细铁丝棍四肢 + 放大圆鼓手 + 宽厚大鞋（0 人手人脚）**、**是否已妥善处理眼镜等极细饰品**；
   - 提交用户审定批准后，方可进入 Stage 1 调用 Tripo MCP。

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
2. **俯视工程适配、共享标准头脸替换与比例审计（SOP v3.0 核心承接层！）**：
   - **为什么在这步调比例**：Stage 0B → Tripo 产出的是自然和谐的 2 头身低模雕塑原胚（网格干净美观）；进引擎后的**俯视适配（头高补偿、宽脸颊眼区放大、脖子微抬防斜俯视角压扁）**全部由本阶段确定性完成，实现“上游颜值最高 + 下游全队体态 100% 统一”！
   - **标准头脸替换**：直接以 `_Shared/Canonical_Head.obj` + `_Shared/Canonical_FacePlate.obj` 替换 Tripo 原始头骨；将 Tripo 拆出的 `Part_Hair.obj` / `Part_HeadAcc.obj` 精准包裹套合到标准头骨上（对齐发顶 `1.18 m`、下巴 `0.675 m`，保证刘海前缘与 FacePlate 留有 `+4.0 cm` 干净呼吸空间），并对颈部/领口施加顺滑抬升避免斜下视角压扁脖子；
   - **精细脸部饰品独立装配**：若角色佩戴眼镜（如丢丢的大泪滴眼镜）或精细脸饰，在贴合完 `Canonical_Head + FacePlate` 后独立构建对称低模 `Part_Glasses.obj` 挂于 `HeadPivot`，实机在 `53 px/m` 下微调粗细与高度，确保 24 套表情清晰不被遮糊；
   - **自动比例审计（必跑！）**：分件导出后立刻运行 [audit_character_proportions.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/audit_character_proportions.py) 对照小松绿终版 12 项包围盒指标（`python Tools/audit_character_proportions.py <CharName>`），仅对超差项做残差微调直至 12 项核心指标落入绿色容差带！
3. **产物检查清单**（输出于 `UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/`）：
   - `Part_Head.obj`（纯净肤色、0 烘焙五官、**强制球形法线传递 `spherical_normals=True`** 杜绝脸颊多边形脏影）；
   - `Part_Torso.obj`、`Part_Hair.obj`（与头骨严格分离）、`Part_HeadAcc.obj`、`Part_ArmL.obj`、`Part_ArmR.obj`、`Part_LegL.obj`、`Part_LegR.obj`（均采用硬面法线 `flat_normals=True`，原点即解剖关节轴心）；
   - `Part_FacePlate.obj`（贴合脸部前曲面，平滑法线 `flat_normals=False`，外偏 `+0.015 m`，UV `[0..1]×[0..1]` 矩形映射）；
   - `Tex_<CharName>_Palette.png`（`16×16` 纯色调色板，通常 `< 300 B`）；
   - `rig_manifest.json`（含 `pivots_unity_lh` 左手系关节轴心坐标）。

---

### Stage 3：双图集表情 `FacePlate`（`Common 4×4=16` + `Unique 4×2=8`）与情绪泡泡生产

固定 `16 通用 + 8 角色特化 = 24` 槽位契约（与 [ChibiArticulatedRig.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/ChibiArticulatedRig.cs) 及 `Chu2u/PixelFacePlate` 双图采样严格对应）：

| 索引 | 枚举名 / 所属图集 | 行/列 | 视觉规范要点 |
| :---: | :--- | :---: | :--- |
| `0..7` | `Common R0..R1`（`Idle / Blink / Happy / Battle / Surprised / Hurt / Sleepy / Smug`） | `4×4` R0~R1 | 无高光哑光渐变主眼 + 加粗眉毛 + 简洁纯色嘴型 |
| `8..15` | `Common R2..R3`（`SweatPanic / Angry / Cry / Dizzy / DefeatKO / ShyBlush / Starry / Blank`） | `4×4` R2~R3 | `Dizzy` 蚊香眼、`DefeatKO` X眼、`Starry` 扁平星眼、`Blank` 豆豆眼在 `53 px/m` 下清晰锐利 |
| `16..23` | `Unique R0..R1`（角色特化专属 8 格） | `4×2` R0~R1 | 绑定 `M_<CharName>_FacePlate._UniqueMap`，按人设自由扩充，不与通用 16 格冲突 |

**两条并存生产路线（双图集通用模块 `Tools/face_atlas_common.py`）**：
- **路线 A（代码超采样转像素，最稳可控）**：继承 [face_atlas_common.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/face_atlas_common.py)，编写 `Tools/generate_<char>_face_sheet.py`，分别在 `1024×1024` / `1024×512` 超采样绘制后 LANCZOS 下采样并清理半透杂边，输出 `Tex_Face_<CharName>_Common_Sheet.png`（`256×256`）与 `Tex_Face_<CharName>_Unique_Sheet.png`（`256×128`）。
- **路线 B（平涂肤底排图自动扣底提取）**：若手绘/生成了均匀肤色背景的 `4×4` / `4×2` 表情排图，运行 [extract_face_atlas.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/extract_face_atlas.py) 提取为标准透明图集。
- **头顶情绪泡泡与刀光特效图集**：由 [generate_emotion_and_vfx_sheets.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/generate_emotion_and_vfx_sheets.py) 统一输出 `Tex_EmotionBubbles_Sheet.png`（`384×512`, `6×8` 格）及 `Tex_Vfx_Slash_Strip.png`、`Tex_Vfx_Action_Strip.png`。
- **实机踩坑铁律（表情图集必守）**：
  1. **Premultiplied Alpha 下采样防黑边**：超采样下采样与腮红高斯模糊必须先以目标 RGB + `A=0` 铺底，并执行预乘 Alpha（`RGB *= A`）缩图再反除 `A`，杜绝透明边缘产生暗灰黑环；
  2. **符号眼严禁深色底框**：`Starry` 星星眼、`CosmicLove` 爱心眼、`CyberHype` 十字星眼等特殊符号眼一律直接画在透明肤底上（带细轮廓线、无深色方底、无写实圆点高光），否则在 `53 px/m` 下会发黑发脏。

---

### Stage 4：Unity 材质、Prefab 组装、动画数据与 `PixelStabilityLab` 注册

1. **先在 [Chu2uAnimationAssetsBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/Chu2uAnimationAssetsBuilder.cs) 构建通用动画数据资产与占位道具**：
   - 生成 20 套通用动作 `ChibiAnimClip`（`0 Idle` ~ `19 LevelUp`）、总库 `ChibiAnimLibrary_Default.asset`、各角色 `Override_<CharName>.asset` 与 `Palette_Master` 映射到格的像素道具 Mesh。
2. **在 [Chu2uCoreAssetsBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/Chu2uCoreAssetsBuilder.cs) 新增/调用 `BuildArticulatedChibiPrefab`**：
   - 导入 `Tex_<CharName>_Palette.png`（`FilterMode.Point`, `Clamp`, 无 Alpha）、`Tex_Face_<CharName>_Common_Sheet.png`（`4×4`）与 `Tex_Face_<CharName>_Unique_Sheet.png`（`4×2`）；
   - 创建 3 个标准材质（`Assets/_Project/Art/Palettes/`）：
     - `M_<CharName>_Palette.mat`：`Chu2u/PixelToonLit`，`_ShadowTint=(0.64,0.68,0.82)`，`_OutlineWidth=0`，`_StencilRef=0`，**`_InternalOutlineMask=1`**；
     - `M_<CharName>_Hair.mat`：同上，仅 **`_StencilRef=4`**（供眼睛前置透刘海）；
     - `M_<CharName>_FacePlate.mat`：`Chu2u/PixelFacePlate`，`_BaseMap=Common`（`_Cols=4, _Rows=4, _CommonCount=16`）、`_UniqueMap=Unique`（`_UniqueCols=4, _UniqueRows=2, _HasUniqueMap=1`）、`_EyeMaskMinY=0.42`、`_OverHairAlpha=0.72`；
   - 按 `rig_manifest.json` 组装关节树：`Visuals (PixelPolicyNode: SnapToCameraGrid + Quantized16Dir)` → `RigRoot` → `TorsoPivot`（含 `HeadPivot`[`Head`/`Hair`/`HeadAcc`/`FacePlate`/`EmotionBubbleSocket`/`TwinTailLPivot`/`TwinTailRPivot`]、`ArmLPivot`[`HandLSocket`]、`ArmRPivot`[`HandRSocket`]、`OverheadItemSocket`、`TailPivot`）+ `LegLPivot` + `LegRPivot`，自动挂载 `ChibiAnimLibrary`、角色 `Override_<Char>Set`、`OverheadEmotionBubble`、`PixelVfxStripPlayer` 与脚底 `FootShadow`，保存为 `Assets/_Project/Prefabs/Characters/PF_Unit_<CharName>.prefab`。
   - **双马尾/尾巴/长飘带二次物理**：凡分件包含 `Part_TwinTailL/R.obj` 或 `Part_Tail.obj`，在 `rig_manifest.json` 的 `spring_tips_unity_lh` 中写入局部末端向量，构建器自动挂载 [PixelSpringBone.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelSpringBone.cs) 并绑定 `floorReferenceTransform`（默认 `enableFloorCollision = true`, `floorPlaneY = 0.02f`，12 FPS 拍点提交 + 躯干排斥球 + 地板防穿透；后置双马尾材质使用 `_StencilRef=0`）。
3. **在 [PixelStabilityLabBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/PixelStabilityLabBuilder.cs) 注册角色**：
   - `Zone1_Characters`：`Row00_KomatsuMidori`（`z = +2.2`）、`Row01_Chu2u`（`z = -0.4`）、`Row02_Sumire`（`z = -3.0`）；每排固定 6 位。
   - `Zone4_ActionPhysicsTheater`（动作与物理演播台，位于 `(-32, 0, 0)`）：在 `PixelTheaterStageController` 中注册角色槽位，支持一键切换角色、点播 20 套动画（单次/循环）、24 表情、8 情绪泡泡、道具/刀光、5 条物理运动测试轨及 `1.0x/0.5x/0.25x` + 逐帧单步调试。
4. **执行重建**：在 Unity Editor 中依次运行 `Chu2uAnimationAssetsBuilder.BuildAllAnimationAssets()`、`Chu2uCoreAssetsBuilder` 重建 Prefab 与 `PixelStabilityLabBuilder.RebuildLab()`。

---

### Stage 5：实机验收、黄金归档与回归测试

进入 `PixelStabilityLab.unity` Play Mode（默认 `53 px/m` + `4 邻域内描边` + `柔和内线 0.65`）逐项打卡：

- [ ] **比例审计与标尺叠图（新增强制门禁）**：运行 `python Tools/audit_character_proportions.py <CharName>` 检查 12 项黄金比例，并用 [ChibiCanonicalTurnaroundRenderer.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs) 渲染无框正交四视图与小松绿同框 1:1 叠标尺验证（发顶 `1.18m`、下巴 `0.675m`、头宽/身宽 `≈1.84×`、头厚饱满、腿长一致）；
- [ ] **铁丝棍四肢与放大手脚专项验收**：确认四肢在高清正交与 `53 px/m` 下均呈现清晰的等粗极细铁丝棍剪影（无拟人腿臂变粗），手套圆鼓体量饱满、鞋靴宽厚稳重（单靴宽 `0.14~0.19m`），零外扩变胖；
- [ ] **特征强化与低限度纹理变化验收**：在 `53 px/m` 正面/3/4/侧/背面逐项核对，确认所有标志性特征（盘发/头花/缎带/尾巴等）在正面与远景均有清晰醒目剪影，且裙摆/服装保留了对称、干净、不单调的色块与层次节奏；
- [ ] **面部球形法线洁净度验收**：在正视与 3/4 斜视（高清与 `53 px/m`）下确认脸颊/下巴光影过渡干净柔和，**0 三角面硬切脏影、0 脸部杂散折角内线**；
- [ ] **描边与背景纯洁度**：角色周边地板 **0 浅灰外环 / 0 亮边**；角色内部折线（帽檐/刘海/衣领/袖口/饰品）清晰柔和；
- [ ] **Stencil 透发与背面零透穿**：正面/3/4 视角粗眉大眼自然透出刘海；`04_Back` 背面与墙体遮挡下 **0 眼睛透穿**；
- [ ] **24 套双图集表情与情绪泡泡全检**：切入演播台 `[T]` 逐格检查通用 `0..15` 与角色特化 `16..23`（含 `Dizzy / DefeatKO / Starry / Blank` 几何眼）及 8 种 12 FPS 情绪泡泡，确认无高光质感统一、粗眉不丢失、嘴巴干净；
- [ ] **20 套通用动画、12 FPS 零蠕动与地板防穿透验收**：20 套动作与 5 条物理运动轨均严格按 `1/53 m` 整像素与 12 FPS 拍点步进；在 `Sleep / Faint / Defeat` 倒地及急停冲刺下，双马尾与尾巴真实甩动且 **0 穿透地板**；
- [ ] **归档与回归**：
  - 输出并保存 `Docs/Design/CharacterArchive/<CharName>_Golden_MultiView_Archive.png` 与 `<CharName>_8Expressions_Live_Showcase.png`；
  - 确认 WebGL2 GLES3x 下 0 Shader 编译错误（`CheckShaders()`）、0 Console 报错、Play Mode 已退出、全部 EditMode 单元测试通过（`69/69` PASS，含 `PixelSpringBone` 地面防穿透与 `ChibiAnimLibrary` 测试）、UTF-8 校验 `UTF8_BAD=0` 后提交。

---

## 三、标准作业流程 B：编辑与修改已有角色（SOP-B）

修改已有角色时，**按改动类型严格对应到最小变更入口**，切勿直接手改 `.prefab` 或 `.mat` 后忘记同步构建器代码（否则下次 `RebuildLab` 会被覆盖！）：

| 修改需求 | 唯一权威改动入口 | 重建命令 / 操作 | 必做验证 |
| :--- | :--- | :--- | :--- |
| **调整身高 / 头宽 / 头高 / 头厚 / 颈部抬升** | `Tools/process_tripo_chibi.py`（调整 `--height`、`--head-scale-x/y/z`、`--head-lift` 参数） | 重跑 `process_tripo_chibi.py` → `Rebuild<Char>Prefab()` → `RebuildLab()` | 核对正视 + 正侧 `Z/Y` 头厚、领口无开缝 |
| **修改角色色板颜色 / 修复局部面片分色** | `Tools/process_tripo_chibi.py` 中的 `*_PALETTE` 与分岛着色规则 | 重跑 `process_tripo_chibi.py` → `Rebuild<Char>Prefab()` | 检查 `Tex_*_Palette.png` 仍为 Point 采样无渗色 |
| **修改某套表情（通用 0..15 / 特化 16..23）** | `Tools/face_atlas_common.py` 与 `Tools/generate_<char>_face_sheet.py`（或重绘后跑 `extract_face_atlas.py`） | 重新生成 `Tex_Face_<Char>_Common_Sheet.png` 与 `Unique_Sheet.png` → `AssetDatabase.Refresh()` | 切入 Lab 演播台 `[T]` 在 `53 px/m` 逐格核对 24 表情 |
| **调整透刘海透明度 / 透发高度阈值** | `Chu2uCoreAssetsBuilder.cs` 中 `faceMat` 的 `_EyeMaskMinY`（默认 `0.42`）与 `_OverHairAlpha`（默认 `0.72`） | `Rebuild<Char>Prefab()` | 核对刘海遮眼处眉毛清晰度 + 嘴巴不透发 |
| **调整角色阴影色 / 内描边开关** | `Chu2uCoreAssetsBuilder.cs` 中 `_ShadowTint`、`_InternalOutlineMask`（角色必为 `1`）、`_StencilRef`（头发 `4` / 其余 `0`） | `Rebuild<Char>Prefab()` → `RebuildLab()` | 检查地板 0 外环 + 角色内线清晰 |
| **调整 20 套通用动作或单角色个性覆写** | [ChibiAnimLibrary.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/Animation/ChibiAnimLibrary.cs) / 对应 `ChibiAnimClip` 与 `Override_<Char>.asset`（维持 `Texel = 1/53 m` 整像素位移与 `12 FPS` 拍点！） | 运行 `Chu2uAnimationAssetsBuilder.BuildAllAnimationAssets()` → 进演播台逐帧检验 | 运行 `PixelWorldTests` 验证 20 动作、OneShot/Hold 与 12 FPS 同步 |
| **调整双马尾 / 尾巴弹簧物理与地板防穿透** | [PixelSpringBone.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelSpringBone.cs) 与 `Chu2uCoreAssetsBuilder.cs` 挂载预设（`enableFloorCollision = true`, `floorPlaneY = 0.02f`） | 重新生成 Prefab → 运行 `RebuildLab()` | 演播台急停冲刺与 `Sleep / Defeat` 倒地核对甩动与零穿地板 |
| **完全更换角色 3D 底座模型** | 走 SOP-A Stage 0 → 5，替换 `RawBaseline/` 并重跑拆分脚本 | 全量重建 Prefab + Lab + 更新归档图 | 执行 Stage 5 全套 6 项验收清单 |

---

## 四、项目角色资产目录与归档总览

```text
Docs/
  Design/
    Tripo_Chibi_Articulated_Pipeline_Spec.md          # 本文档（唯一权威角色生产与修改 SOP v3.0）
    CharacterArchive/
      KomatsuMidori_ClayLowPoly_StyleMaster.jpg         # Stage 0A/0B 唯一上游质感风格母图（哑光棚拍低模软AO雕塑感，供生图与Tripo用）
      Chibi_Canonical_Proportion_Blueprint.png          # 下游 Stage 2 终版 7 线比例蓝图（发顶/眼/下巴/肩/髋/脚底）
      KomatsuMidori_FinalCanonical_4View.png            # 小松绿引擎终版正交四视图（下游校准归档，严禁喂给上游生图！）
      KomatsuMidori_Golden_MultiView_Archive.png        # 小松绿 HD + 53 px/m 5向实机黄金多视图归档
      KomatsuMidori_24Expressions_Live_Showcase.png     # 小松绿 24 双图集表情（通用 0..15 + 特化 16..23）实机归档
      KomatsuMidori_8Expressions_Live_Showcase.png      # 小松绿核心 8 表情实机归档（兼容快照，同步刷新）
      Chu2u_FinalCanonical_4View.png                    # 羽啾终版正交四视图（柔和豆沙草绿/圆润头冠/无鞋长袜/3段弹簧双马尾）
      Chu2u_Golden_MultiView_Archive.png                # 羽啾 HD + 53 px/m 5向实机黄金多视图归档
      Chu2u_24Expressions_Live_Showcase.png             # 羽啾 24 双图集表情实机归档（含重制版 Dizzy/Starry/CyberHype/OverloadGlitch/CosmicLove）
      Chu2u_8Expressions_Live_Showcase.png              # 羽啾核心 8 表情实机归档（兼容快照，同步刷新）
      Sumire_FinalCanonical_4View.png                   # 枝堇终版正交四视图（炭黑马甲/加长颈部/饱满发量/柔弹性尾巴）
      Sumire_Golden_MultiView_Archive.png               # 枝堇 HD + 53 px/m 5向实机黄金多视图归档
      Sumire_24Expressions_Live_Showcase.png            # 枝堇 24 双图集表情实机归档
      Sumire_8Expressions_Live_Showcase.png             # 枝堇核心 8 表情实机归档（兼容快照，同步刷新）
  References/                                         # 本地参考（.gitignore 排除，严禁入库）
    01_Chu2u_羽啾/                                     # 羽啾官方立绘 + BREAK_URP 3D 渲染参考
    02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg           # 上游哑光低模质感母图原件（与 CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg 一致）
    02_Viridis_小松绿/StyleRef_Komatsu_FinalCanonical_4View.png # 下游引擎终版四视图镜像（仅用于 Stage 2 比例对照，不用于上游生图）
    03_Sumire_枝堇/                                    # 枝堇官方 3 差分立绘 + Q 版 + 小粉螈参考
Tools/
  audit_character_proportions.py                      # 12 项黄金包围盒比例自动审计工具（必跑门禁）
  process_tripo_chibi.py                              # Tripo OBJ -> 9 分件 + 16 色板 UV + FacePlate + rig_manifest
  face_atlas_common.py                                # 通用 4x4 表情与矢量超采样基础库
  generate_komatsu_face_sheet.py                      # 小松绿双图集（Common 4x4 + Unique 4x2）生成器
  generate_chu2u_face_sheet.py                        # 羽啾双图集生成器
  generate_sumire_face_sheet.py                       # 枝堇双图集生成器
  generate_emotion_and_vfx_sheets.py                  # 头顶情绪泡泡（6x8）与刀光/特效条图集生成器
  extract_face_atlas.py                               # 平涂肤底表情排图 -> 透明图集扣底工具
UnityProject/Assets/_Project/
  Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs  # 统一正交四视图棚拍导出器（与蓝图 1:1 像素对齐）
  Scripts/Editor/Chu2uAnimationAssetsBuilder.cs       # 20 套通用动画资产、Override 与像素占位道具生成器
  Data/Animations/                                    # ChibiAnimClip (.asset)、ChibiAnimLibrary_Default、Override_*
  Art/Models/Characters/<CharName>/                   # RawBaseline/ + Part_*.obj + Tex_* + rig_manifest.json
  Art/Models/Props/                                   # 像素占位道具 Mesh（StarWand / LeafStaff / ThornBlade / MiniShield / TreasureStarItem）
  Art/Textures/VFX/                                   # Tex_EmotionBubbles_Sheet.png 与 Slash / Action VFX 条图
  Art/Palettes/                                       # M_<CharName>_Palette / _Hair / _FacePlate / _RawTripo
  Prefabs/Characters/PF_Unit_<CharName>.prefab        # 运行时可复用角色 Prefab（含标准 Socket）
  Scenes/PixelStabilityLab.unity                      # Zone1_Characters 6位展示 + Zone4_ActionPhysicsTheater 演播台
```
