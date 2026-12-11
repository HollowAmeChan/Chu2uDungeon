# Chu2uDungeon 角色资产创建与修改标准作业规范（SOP v3.2 · 15 角色量产沉淀版）

> **生效状态**：正式生产规范 v3.2（已在 **15 套可操作角色与皮肤**全链路实机验证并固化：`KomatsuMidori / Chu2u / Chu2uAlien / Sumire / Diudiu / Buxianghuola / BuxianghuolaSwimsuit / Hazel / HazelSchool / Izayoi / Mizuki / Liko / Kloa / KuonRei / XiaoRei`）  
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
| **光影、阴影与双面渲染（SOP v3.1）** | 4 阶离散 Toon + 阴影吸附；角色 `_ShadowTint = (0.64, 0.68, 0.82)`；关节角色材质（`MakeChibiToon`）默认开启 **`_Cull = 0` 双面渲染**，配合 `ForwardLit` / `DepthNormals` 中的 `FRONT_FACE_SEMANTIC`（`IS_FRONT_VFACE` 背面法线自动翻转），彻底解决倒地/仰视时裙摆内侧、喇叭袖口、单层发片透空问题（WebGL2 GLES3x 零警告） | `Chu2u_PixelToonLit.shader`、`Chu2uCoreAssetsBuilder.cs` |
| **体态与头身比（终版包围盒 + 净颈高锁定，SOP v3.2）** | **以发顶 `Hair Top = 1.18 m`（不含高帽/呆毛；幼态独立角色如 `XiaoRei` 允许 `~1.12 m`）为高度锚点**（含帽最高 `≤ 1.31 m`）；下巴 `Chin Y = 0.675~0.696 m`（幼态 `~0.665 m`）；**外肩/衣领顶 `Shoulder Top = 0.610~0.635 m`**、**臂枢轴 `Arm Pivot Y = 0.51~0.55 m`**、**净颈高 `Chin Y - Shoulder Top = +4.5 ~ +6.6 cm`（严禁肩膀/领口顶进下巴吃掉脖子！）**；独立纯净 `SkinIvory` 圆柱颈半径 `3.1~3.8 cm` 并向上深插头骨至 `~0.730 m`；头骨 `W×H×D ≈ 0.43×0.44×0.44 m`（`D/W ≈ 1.02` 四向饱满不扁头）；头发外廓宽 **`0.68 m`**（横宽型 **`W/H ≈ 1.22`**，头宽/身宽 **`≈ 1.84×`**）；腿+靴高 **`0.36 m`**、单靴宽 **`0.165 m`**。身体、服装与头发保持 **Faceted 硬面法线**；**面部头骨（`Part_Head.obj`）强制采用球形法线传递（Spherical Normal Transfer）** | `KomatsuMidori_FinalCanonical_4View.png`、`Chibi_Canonical_Proportion_Blueprint.png`、`Tools/audit_character_proportions.py` |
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

1. **首选直出方案（已由「丢丢」实机锁版！）**：
   - 将过审的 **Stage 0A 单人粘土低模印象图** 上传后，直接调用 Tripo MCP 的 **`tripo_generate_multiview_images`** 生成严格对齐的 **4 向正交视图（Front / Right / Back / Left）**！
   - 该路线 100% 忠实于 0A 印象图的材质光影与轮廓比例，避免手工重绘四视图时的五官/配件走形，且天然匹配 Tripo Smart Mesh P2 的空间视角预期。
   - 若特殊造型需要手工/多图微调四视图，仍以 **Stage 0A（人设/配色锁定）+ [KomatsuMidori_ClayLowPoly_StyleMaster.jpg](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg)（棚拍软 AO 质感锁定）** 双锚点产出。
2. **四视图工程化核对要求（面向 Tripo Smart Mesh P2 优化）**：
   - 四视图保持干净纯色背景、脚底基线一致、正交无明显透视畸变；
   - **保留柔和棚拍光影与块面缝隙软 AO**（给 Tripo 清晰的法线、厚度与层级信号），同时避免细碎杂点贴图；
   - **四向严格自洽**：正/右/背/左的不对称发夹、马尾/尾巴、衣领背带、鞋底厚度严格一致；发块外轮廓饱满（侧视图后脑圆润不扁头），四肢保持等粗极细铁丝棍 + 放大圆手大鞋；
   - **大框眼镜 / 块面脸饰处理策略（SOP v3.0 实机定案）**：
     - 凡眼镜框/脸饰在 0A 中已做成**粗厚立体粘土低模块面**（如丢丢的大泪滴粗框眼镜），0B 直接带镜生成即可——Tripo Smart Mesh P2 可稳定将其拆成独立水密拓扑岛，Stage 2 直接保留并前置 `Canonical_FacePlate` **`+1.8 cm`**（100% 镂空无遮挡镜片）；
     - 仅当角色佩戴极细金属丝镜框或易融进脸颊的纤细耳坠时，才采用「0B 摘镜净脸 + Stage 2 脚本手建独立 `Part_Glasses.obj`」兜底方案。
3. **⛔ 门禁 0B（MANDATORY GATE — 未通过严禁调 Tripo 建模！）**：
   - 将 `tripo_generate_multiview_images` 输出拼板提交用户审定；
   - 逐项核对 **质感是否保持软 AO 立体块面（0 扁平退化）**、**正/背/左/右四向是否自洽**、**是否维持极细铁丝棍四肢 + 放大圆鼓手 + 宽厚大鞋（0 人手人脚）**、**眼镜/头饰/尾巴是否干净立体**；
   - 获用户确认批准后，方可进入 Stage 1 调用 Tripo Smart Mesh P2。

---

### Stage 1：等基线四视图裁切 + Tripo Smart Mesh P2 建模

1. **等基线正方形裁切与统一白底留白**：
   - 从过审的 0B 四视图分别导出 4 张等脚底基线、统一留白边距的 `1024×1024` 正方形参考图：`front.png`、`back.png`、`left.png`、`right.png`（确认左/右朝向严格匹配 Tripo 语义）。
2. **上传并调用 Tripo MCP**：
   - 使用 `tripo_create_image_upload_grant` 获取上传凭证（Windows 环境使用 `curl.exe --disable --silent --show-error -X PUT` 上传，勿带 `--http2`）；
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
   - **精细脸部饰品、前发贴额与薄饰件抗内描边保护（SOP v3.1 实机铁律！）**：
     - **复杂服饰「保原 UV + 分部位限色量化 16 色图集」**：凡角色含跨粗面复杂衣纹（如和风 V 领、胸饰、双面喇叭袖、兔耳渐变内衬），采用 `1024×1024`（Point 采样）混合图集——左侧 `0..127 px` 保留 16 格纯色 Swatch（Swatch 0 仍锁定肤色供 `Canonical_Head` 复用），右侧 `128..1023 px` 保留 Tripo 原始 UV 并按身体部位限制允许色桶逐像素量化；同时将 `mask_bare_skin` 严格限定在颈部/露肩/真实裸肤区，杜绝暖色布料或白袜/白袖被误归类成肉色渗透；
     - **前发贴额控制（杜绝脸部帽檐阴影！）**：替换 `Canonical_Head` 后，**严禁**将后脑壳的 Z 轴外扩系数套用给前刘海！前刘海前端必须贴合在 `Canonical_FacePlate` 外侧 **`+1.0~2.4 cm`**（约 `Z ∈ [+0.232..+0.256 m]`），既不穿模也不悬空成帽檐，避免斜上方平行光在眼睛与额头上投下大块灰影；
     - **薄装饰件按 `53 px/m` 内描边逆向加粗**：纸垂（御币）、耳结、细缎带在低像素下会被内描边吞噬，必须在脚本中实体增厚（`≥ 2.0 cm`）并按对称镜像放大，确保 `53 px/m` 实机轮廓清晰醒目；
     - 若角色佩戴立体粗框眼镜（如丢丢的大泪滴眼镜），保留 Tripo 独立眼镜拓扑岛并入 `Part_HeadAcc`（`_StencilRef = 0`），居中对齐眼带并前置 `Canonical_FacePlate` **`+1.8 cm`**，保持镜片 100% 镂空，确保 24 套表情清晰不遮糊；
     - 清理 Tripo 原始嘴/眉小岛时，**务必排除高饱和发饰/发夹/铃铛/纸垂色岛**（如珊瑚粉/鹅黄斜刘海发夹），避免误删，并确保发夹在 `53 px/m` 下完整露在镜框外上方且侧视零悬空；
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
- **实机踩坑铁律（表情图集必守，SOP v3.2 增补）**：
  1. **Premultiplied Alpha 下采样防黑边**：超采样下采样与腮红高斯模糊必须先以目标 RGB + `A=0` 铺底，并执行预乘 Alpha（`RGB *= A`）缩图再反除 `A`，杜绝透明边缘产生暗灰黑环；
  2. **符号眼严禁深色底框**：`Starry` 星星眼、`CosmicLove` 爱心眼、`CyberHype` 十字星眼等特殊符号眼一律直接画在透明肤底上（带细轮廓线、无深色方底、无写实圆点高光），否则在 `53 px/m` 下会发黑发脏；
  3. **异色瞳角色的特殊符号眼必须左右同色（`Mizuki` 实机定案）**：正常虹膜严格保留左右异色（如左淡紫 / 右玫瑰粉），但爱心眼、星星眼、数据扫描符等特殊符号眼**严禁画成异色**，必须左右统一同色（如经典爱心眼统一亮樱粉色 `RGB(244, 110, 168)`、扫描光符统一冰青白），否则观感割裂；
  4. **豆豆眉 / 短眉必须高对比加粗加深（`Izayoi` 实机定案）**：`53 px/m` 透刘海后浅色细豆豆眉极易消失导致表情木讷，必须使用深可可/睫毛主墨色加宽加厚，并按情绪拉开倾斜角与高低（如气鼓鼓陡斜、委屈八字、惊喜高抬）；可爱系角色（如 `Izayoi`）的 `Idle / Battle / Angry` 保持柔和弧睫与嘟嘴，避免画凶。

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
   - **双马尾 / 尾巴 / 长后发 / 兽耳 / 纸垂二次物理（SOP v3.1 通用挂件协议）**：
     - 凡分件包含 `Part_TwinTailL/R`、`Part_Tail(_0/_1)`、**`Part_EarL/R`** 或 **`Part_ShideL/R`**，在 `rig_manifest.json` 的 `spring_tips_unity_lh` 中写入局部末端向量，构建器自动挂载 [PixelSpringBone.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelSpringBone.cs) 并开启 `enableFloorCollision = true`（`floorPlaneY = 0.02f`，12 FPS 拍点提交 + 躯干排斥球 + 地板防穿透；后置挂件材质使用 `_StencilRef=0`）；
     - **兽耳（`Part_EarL/R`）**：枢轴藏入耳根铃铛/发冠内，采用低重力直立弹簧（`gravity ≈ 0.04, stiffness ≈ 0.42, maxConeDeg ≈ 14°`）；**白纸垂/长耳饰（`Part_ShideL/R`）**：枢轴藏入耳饰顶部，采用高重力摆锤弹簧（`gravity ≈ 0.92, stiffness ≈ 0.30, maxConeDeg ≈ 24°`）；`EstimateHeadLocalMaxY` 按子层级局部顶高计算确保情绪气泡高于长耳；
     - **整片长后发（`tailAsBackHair: true`）**：必须挂在 **`HeadPivot`** 下并向 `rig.Configure` 传入 `tail: null` 禁用动物尾巴摇摆；切分线上提至后脑勺弧面下方并向发帽内深藏 `10 cm`、两段间重叠 `7.5 cm` 且枢轴严格居中 `X = 0`，配合 `excludeRoot = false`（`stiffness ≈ 0.34, damping ≈ 0.28, maxConeDeg ≈ 18°`），实现后脑勺以下整片长发顺滑飘动且零断裂露缝。
3. **在 [PixelStabilityLabBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/PixelStabilityLabBuilder.cs) 注册角色**：
   - `Zone1_Characters`：`Row00_KomatsuMidori`（`z = +2.2`）、`Row01_Chu2u`（`z = -0.4`）、`Row02_Sumire`（`z = -3.0`）、`Row03_Diudiu`（`z = -5.6`，SP隐藏）、`Row04_Buxianghuola`（`z = -8.2`，SP隐藏）、`Row05_Chu2uAlien`（`z = -10.8`，羽啾外星人外套）、`Row06_BuxianghuolaSwimsuit`（`z = -13.4`，SP隐藏 · 不响嚯啦夏日）；每排固定 6 位。
   - `Zone4_ActionPhysicsTheater`（动作与物理演播台，位于 `(-32, 0, 0)`）：在 `PixelTheaterStageController` 中按分类（`主播 / SP隐藏 / 粉丝`）注册角色槽位（通过可扩展弹出选择框切换），支持点播 20 套动画（单次/循环）、24 表情、8 情绪泡泡、道具/刀光、5 条物理运动测试轨及 `1.0x/0.5x/0.25x` + 逐帧单步调试。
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
  - 输出并保存 `Docs/Design/CharacterArchive/<CharName>_FinalCanonical_4View.png`、`<CharName>_Golden_MultiView_Archive.png` 与 `<CharName>_24Expressions_Live_Showcase.png`；
  - **新增颈肩与切缝专项核验（SOP v3.2 强制！）**：在正/3/4/侧/背四视图与 `WeaponShowcase` / `Victory` 极限抬臂帧中，逐一确认①净颈高 `Chin Y - Shoulder Top ∈ [+4.5, +6.6] cm` 清晰露颈；②肩袖连接处 `0` 错位台阶、`0` 裂口、`0` 重叠三角；③前发贴额无悬空/无被头骨吞没、侧发贴颊零穿模；④所有 `53 px/m` 悬浮/头顶/背挂件在 `34°` 斜俯视角下饱满醒目；
  - 确认 WebGL2 GLES3x 下 0 Shader 编译错误（`CheckShaders()`）、0 Console 报错、Play Mode 已退出、全部 EditMode 单元测试通过（含 `PixelSpringBone`、`PixelFloatingFollowNode`、`ChibiAnimLibrary` 与 `SandboxCatalog` 回归测试）、UTF-8 校验 `UTF8_BAD=0` 后提交。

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
      Diudiu_FinalCanonical_4View.png                   # 丢丢不丢丢（SP隐藏）终版正交四视图（SOP v3.0 首个全链路验证：大泪滴眼镜/双珊瑚粉发夹/双马尾/USB鼠尾）
      Diudiu_Golden_MultiView_Archive.png               # 丢丢不丢丢 HD + 53 px/m 5向实机黄金多视图归档
      Diudiu_24Expressions_Live_Showcase.png            # 丢丢不丢丢 24 双图集表情实机归档（开放式眼镜片零遮挡）
      Buxianghuola_FinalCanonical_4View.png             # 不响嚯啦（SP隐藏）终版正交四视图（SOP v3.1标杆：贴额前发/双面渲染/保原UV量化图集/5组弹簧：兔耳+纸垂+全段长后发）
      Buxianghuola_Golden_MultiView_Archive.png         # 不响嚯啦 HD + 53 px/m 5向实机黄金多视图归档
      Buxianghuola_24Expressions_Live_Showcase.png      # 不响嚯啦 24 双图集表情实机归档（红宝石哑光渐变眼系 + 8 套巫女女仆 SP 特化表情）
      BuxianghuolaSwimsuit_FinalCanonical_4View.png     # 不响嚯啦·夏日泳装（SP隐藏）终版正交四视图（夏日荷叶边短裙/暖桃腰腹斜红绳/四瓣白花/樱花水引/花饰木屐/5组弹簧+共用红宝石表情）
      BuxianghuolaSwimsuit_Golden_MultiView_Archive.png # 不响嚯啦·夏日泳装 HD + 53 px/m 5向实机黄金多视图归档
      BuxianghuolaSwimsuit_24Expressions_Live_Showcase.png # 不响嚯啦·夏日泳装 24 双图集表情实机归档（共用红宝石双图集与 Override_Buxianghuola）
  References/                                         # 本地参考（.gitignore 排除，严禁入库）
    01_Chu2u_羽啾/                                     # 羽啾官方立绘 + BREAK_URP 3D 渲染参考
    02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg           # 上游哑光低模质感母图原件（与 CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg 一致）
    02_Viridis_小松绿/StyleRef_Komatsu_FinalCanonical_4View.png # 下游引擎终版四视图镜像（仅用于 Stage 2 比例对照，不用于上游生图）
    03_Sumire_枝堇/                                    # 枝堇官方 3 差分立绘 + Q 版 + 小粉螈参考
    SP角色—丢丢不丢丢/                                  # 丢丢不丢丢官方参考 + Stage 0A Clay-LowPoly LookDev 母图
    SP角色—不响嚯啦/                                    # 不响嚯啦官方参考 + Stage 0A Clay-LowPoly LookDev 母图
Tools/
  audit_character_proportions.py                      # 12 项黄金包围盒比例自动审计工具（必跑门禁）
  process_tripo_chibi.py                              # Tripo OBJ -> 9 分件 + 16 色板 UV + FacePlate + rig_manifest
  process_diudiu_chibi.py                             # 丢丢不丢丢（SP隐藏）Tripo Smart Mesh P2 -> 15 分件 + 开放式大泪滴眼镜 + 双弹簧链管线
  process_buxianghuola_chibi.py                       # 不响嚯啦（SP隐藏）Tripo Smart Mesh P2 -> 15 分件 + 保原UV限色量化 + 贴额前发 + 兔耳/纸垂/全段后发5弹簧管线
  process_buxianghuola_swimsuit_chibi.py              # 不响嚯啦·夏日泳装（SP隐藏）SOP v3.1 15 分件 + 保原UV限色量化 + 贴额前发 + 5弹簧 + 共用原版24表情管线
  face_atlas_common.py                                # 通用 4x4 表情与矢量超采样基础库
  generate_komatsu_face_sheet.py                      # 小松绿双图集（Common 4x4 + Unique 4x2）生成器
  generate_chu2u_face_sheet.py                        # 羽啾双图集生成器
  generate_sumire_face_sheet.py                       # 枝堇双图集生成器
  generate_diudiu_face_sheet.py                       # 丢丢不丢丢双图集生成器（含 8 套 SP 特化表情）
  generate_buxianghuola_face_sheet.py                 # 不响嚯啦双图集生成器（红宝石哑光渐变眼 + 8 套 SP 特化表情）
  generate_emotion_and_vfx_sheets.py                  # 头顶情绪泡泡（6x8）与刀光/特效条图集生成器
  extract_face_atlas.py                               # 平涂肤底表情排图 -> 透明图集扣底工具
UnityProject/Assets/_Project/
  Scripts/Editor/ChibiCanonicalTurnaroundRenderer.cs  # 统一正交四视图棚拍导出器（与蓝图 1:1 像素对齐）
  Scripts/Editor/Chu2uAnimationAssetsBuilder.cs       # 21 套通用动画资产（含 20 专武待机 + 10 双手力场防御）、Override 与像素 VFX 网格生成器
  Scripts/Editor/Chu2uSignatureWeaponsBuilder.cs      # 全队 6 把正式专武 Prefab、共享双面色板/专用软枕材质与 CharacterWeaponCatalog 构建器
  Data/Animations/                                    # ChibiAnimClip (.asset)、ChibiAnimLibrary_Default、Override_*
  Data/Weapons/                                       # CharacterWeaponCatalog_Default.asset（含专武绑定与未定专武 PlaceholderWand 回退）
  Art/Models/Characters/<CharName>/                   # RawBaseline/ + Part_*.obj + Tex_* + rig_manifest.json
  Art/Models/Weapons/                                 # 全队正式专武低模（含 CosmicCatPillow 5段软体+双触角、GreatGohei 3链、KaguraSuzu 5色丝带）
  Art/Models/Props/                                   # 像素通用道具与 VFX 网格（StarWand / TreasureStarItem / AuraCylinder / GuardBarrier；实体左盾已退役）
  Art/Textures/VFX/                                   # Tex_EmotionBubbles_Sheet.png 与 Slash / Action / GroundMagic VFX 条图
  Art/Shaders/                                        # PixelToonLit / PixelFacePlate / PixelOutlineComposite / PixelAuraNoiseVfx / PixelGuardBarrierVfx
  Art/Palettes/                                       # M_<CharName>_Palette / _Hair / _FacePlate / _RawTripo + M_Weapons_Palette / M_Weapon_CosmicCatPillow
  Prefabs/Characters/PF_Unit_<CharName>.prefab        # 运行时可复用角色 Prefab（含标准 Socket 与 GuardBarrierPlayer；HandLSocket 默认空置）
  Prefabs/Weapons/PF_Weapon_*.prefab                  # 6 把正式专武 Prefab（含 PixelSpringBone 与 PixelZeroGPlushMotion）
  Scenes/PixelStabilityLab.unity                      # Zone1_Characters 7位展示（含第7列专武待机）+ Zone4_ActionPhysicsTheater 演播台
```

---

## 九、专武、无重力软体与防御力场协同约束（联动 `Character_Signature_Weapon_And_Prop_Spec.md` v1.6）

新增角色、新皮肤或新武器接入本管线时，须同步遵守 [Character_Signature_Weapon_And_Prop_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Character_Signature_Weapon_And_Prop_Spec.md) 中的实战定案：
1. **无专武不硬造**：尚未定案专武的新角色默认回退 `PlaceholderWand`，待确定后再热绑定至 `CharacterWeaponCatalog`；非战斗向生活道具（如记录夹）不强塞作专武，同角色换装优先共用标志性战斗专武（如 `HazelSchool` 与 `Hazel` 共用 `Megaphone`）。
2. **防御统一用前向力场护盾，不挂实体左盾**：`Guard` 为空手双手交叉护身 + `GuardBarrierSocket` 投射 `Chu2u/PixelGuardBarrierVfx` 半透六边形弧面力场，`HandLSocket` 默认保持空置以保护角色剪影与大袖/双马尾观感。
3. **软体曲面道具与急跟随悬浮宝石**：布艺/抱枕类曲面武器使用光滑法线 + 点滤 UV 印花与充棉刚度（`stiffness ≈ 0.50, maxCone ≈ 11~12°`）；宝石/能量体专武（如 `Mizuki` 的 `PrimogemCrystal`）采用 **`PixelFloatingGemMotion`** 世界空间高响应急跟随 + 俯视朝向解耦 + `_InternalOutlineMask = 0.25` 柔彩轮廓。
4. **专武与庆祝动作分离**：`Victory` 不持械，专武集中于 `20 WeaponShowcase`（Lab Zone 1 第 7 列）与战斗动作验收，并注意为宽袖/眼镜/长发留足持握外移与离地余量。

---

## 十、15 角色量产实战避坑与硬性几何法则（SOP v3.2 血泪沉淀）

以下 8 条铁律全部沉淀自 `Hazel / HazelSchool / Izayoi / Mizuki / Liko / Kloa / KuonRei / XiaoRei` 集中量产阶段的真实用户实机审校与返工根因，**后续所有新角色必须自 Stage 0A / Stage 2 起默认执行，禁止重复踩坑**：

### 1. 🚨 头号系统性避坑：净颈高（Net Neck Clearance）防吞脖与自然削肩铁律
- **踩坑根因**：`audit_character_proportions.py` 原 12 项中的 `body_h` 测量的是包含隐藏颈柱在内的躯干最高点（`~0.73 m`），不会拦截“衣领与肩线一路顶到下巴底把脖子吃没”的缺陷（导致 6 个新角色 `12/12 PASS` 却全员无脖/耸肩！）。
- **强制几何标准**：
  - 锚定裙摆/裤脚与腿高不动，将躯干上部与衣领压缩下沉至 **`shoulder_top_y ≈ 0.610~0.635 m`**（臂枢轴 `arm_pivot_y ≈ 0.51~0.55 m`），下巴锚定 `chin_y ≈ 0.675~0.696 m`（幼态 `XiaoRei` `~0.665 m`），确保**可见净颈高 `chin_y - shoulder_top_y = +4.5 ~ +6.6 cm`**；
  - 在 `Part_Torso` 顶部居中塑出干净纤细的 `SkinIvory` 圆柱颈（半径 `3.1~3.8 cm`，上沿深插入 `Canonical_Head` `+4 cm` 至 `~0.730 m` 防点头露缝）；若角色戴项圈（如 `KuonRei` / `Izayoi`），居中环套于颈柱中段并确保项圈上下均露肤色颈段；
  - 腰线以上采用 **A 字柔和收窄削肩**（肩宽缩放 `sx ≈ 0.72~0.77`，外肩峰自然下斜 `-1.2~2.6 cm`）使 `headw_over_bodyw` 回归黄金值 `~1.82~1.93×`，同时把齐耳短发下沿微提至下颌线附近以在四视角清爽露颈。

### 2. 🚨 二号系统性避坑：降肩/削肩必须统一走单一 $C^0$ 连续形变场（防肩袖断口与重叠）
- **踩坑根因**：调整溜肩与窄肩时，若仅对 `Torso` 套用非线性内收/下斜函数，而 `ArmL/ArmR` 仍沿用刚性缩放/单点平移（甚至重复叠加额外 `-2 cm` 下移），必然在肩袖切口环处撕出 `1~2 cm` 台阶断口或袖口重叠三角（`Hazel / Liko / KuonRei / XiaoRei` 均触发返工）。
- **强制几何标准**：
  - `Part_Torso`、`Part_ArmL`、`Part_ArmR` 及肩切面中心必须 **100% 通过同一个 $C^0$ 连续共享函数 `xform_body_shared(p)` 映射**，保证 360° 切口边界顶点逐点 `0.000 mm` 严丝合缝；
  - 若需保护球形大团手不被非等比压扁，仅在肩切面外侧的臂段过渡恢复纵向比例；
  - 露肩衬衫等服饰切面应外移至袖口自然边界（保留完整露肩肤色在 `Torso` 上），大萌袖/振袖内嵌肩球封盖加深至 **`3.4~6.6 cm`** 防止极限抬臂裂口。

### 3. 前发贴额、收合 M 缝与侧发内收包颊铁律
- **防前发被吞（`Hazel`）**：对齐 `Canonical_Head` 时，前刘海表面必须落在 `Canonical_FacePlate` 外侧 **`+0.5~2.4 cm`**（`Z ∈ [+0.232..+0.256 m]`），严禁收进头骨内部把中央 V 形刘海埋掉，也严禁远超 `+3 cm` 形成 3/4 视悬空帽檐影（`Mizuki`）。
- **收合额前 M 缝 + 侧发包颊（`Kloa / Mizuki`）**：若额前中刘海偏窄露出大片额头空白并让脸盘显宽，将中刘海横向展宽并下压齐眉；同时解除 `clear_radii` 对前颊侧发的向外推挤，顺脸颊向前内收包覆双颊外缘，使双眼自然填满横向面宽。

### 4. 俯视 `34°` 主视角迎角补偿与悬浮配件组件（`PixelFloatingFollowNode`）
- **主视角决定体量与朝向**：游戏主观察视角为 `34°` 斜俯视！头顶悬浮机械耳（`Mizuki`）、头顶恶魔光环与恶魔角（`Kloa`）、背挂刀鞘与和伞（`Izayoi`）在 `34°` 俯视下极易透视压扁，必须主动放大 **`1.2~1.35×` + 加厚块面**，并对悬浮耳/光环/背饰施加**迎向主相机的微仰倾角（如绕 X 轴微仰 `~26°`）**。
- **通用悬浮软跟随组件**：所有浮空头饰/耳饰/光环统一挂载零 GC、锁步 `12 FPS` 的 [PixelFloatingFollowNode.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelFloatingFollowNode.cs)（世界空间弹簧滞后软跟随 + 错相磁悬浮呼吸 + 惯性微倾 + 地板防穿 + 瞬移保护），与实机几何间保留 **`2.5~3.5 cm`** 清晰浮空缝隙。

### 5. `53 px/m` 服装碎细节狠心简化与防杂色隔离法则
- **坚决砍掉 `< 1 px` 碎物（`Mizuki / Kloa`）**：袖口刻度盘、迷你工牌、细金属链、多支细药剂管、小铆钉在 `53 px/m` 下只会变成脏噪点；一律合并为大色块贴图或砍除，全身收敛为 **4~5 大纯净主色块**，必要时对保原 UV 量化贴图施加 `MedianFilter` 去噪（同时把纯色衣裙/头巾/裸肤上臂硬锁至目标 Swatch 杜绝 UV 邻岛渗色）。
- **螺旋挑染发丝禁用粗面整面填色（`Hazel`）**：细长螺旋挑染改用保原 UV 平面切分（`clip_uv_mesh_by_plane_with_caps`）+ 独立低饱和柔雾挑染色桶（如 `HairMintSoft`），避免锯齿噪块与高饱和刺眼溢色。

### 6. 特殊结构（宽振袖 / 超大立体尾 / 双层长头巾）的防穿防裂定案
- **宽振袖连臂 + 下摆物理（`Izayoi`）**：Tripo 易把宽振袖下摆生在后背成脱节飘片；须移除脱节飘片，在 `ArmL/R` 直接包裹上段宽袖口，下挂独立 `Part_SleeveL/R` 至 `ArmLPivot/ArmRPivot` 并绑 `PixelSpringBone`（配躯干排斥与地板碰撞）。
- **超大粗尾防断裂：色环错径嵌套球窝 + 锥角收敛（`Izayoi`）**：粗大尾巴（半径 `~0.21 m`）严禁在段间双侧收尖成“双香肠”，否则弹簧一弯立刻拉裂露黑缝！关节必须落在色环天然交界，改为**错径同心球窝**（父段以 `0.945→0.48` 圆球冠深埋入子段，子段以 `0.935` 内套领藏入父段，重叠 `≥ 10 cm`），单节 `maxConeDeg` 收敛至 **`≤ 14°`**（外缘位移 `<` 重叠深度），并采用「根部 `12 FPS` 主动动画 + 中末端 `PixelSpringBone` (`excludeRoot=true`)」双驱。
- **双层双色长头巾/披风零穿模（`Kloa`）**：通过 `shell_two_tone_veil` 生成 `~12 mm` 真双色双面壳，底摆内衬上收 `+1.6 cm` / 前收 `+1.4 cm` 杜绝底摆背穿白点，外层披肩整体抬升 `+1.6 cm` 隔离底黑披风，两侧头巾通道为侧发外扩 `+2.6 cm` 缓冲；后垂披风拆 2 段居中弹簧链并配双躯干排斥球。

### 7. Stage 0A/0B 选版、命名与腿型底线检查
- **先核观众最熟经典原设再开工（`HazelSchool`）**：若角色有多套立绘/差分，先确认观众认知度最高的核心辨识特征（如灰泽满原设的**左肩大罗马侧卷 + 红色「风纪」袖章**），**原设主体在 UI/演播台不加括号命名**（如 `灰泽满`），其余换装才加括号（如 `灰泽满(海军风纪)`）。
- **Stage 0A/0B 即锁死铁丝棍细腿（`KuonRei`）**：即便原画是过膝袜/光腿，在 Stage 0A/0B 阶段就必须落实「极细裸肤铁丝大腿 + 阶梯高筒袜柱 + 前挤出软袜脚尖」，不要拖到 Stage 2 强行硬拉。
- **幼态独立角色高度分层（`XiaoRei`）**：保持标准 `SharedCanonicalHead` 保证全队脸型统一，发顶温和微收至 `~1.12 m`（含帽 `~1.24 m`）即可在同框时自然呈现幼态反差。

### 8. 多对话共享 Unity Editor 并行协作守则
- 多对话并发改脚本引发 Domain Reload 时，偶发 `TestRunner` 卡在 `status: running` 占住单槽 IPC 队列；**严禁强杀 Unity Editor**，应先查 `editor status` / `test status`，必要时用 `test cancel` 释放队列并等待并行 Play Mode 结束；
- 单角色/粉丝的独占资产与脚本可独立精准提交，但包含其他并行会话未合入改动的共享文件（`Chu2uCoreAssetsBuilder.cs`、`PixelStabilityLabBuilder.cs`、`SandboxCatalogBuilder.cs`、`PixelStabilityLab.unity`）严禁夹带提交，由主对话统一收口验证。

### 9. 🚨 `RawTripo` 初始原模坐标朝向铁律与环境雕像/玩偶复用规范
- **根因查明（`Mizuki / Liko / Kloa` 在 Lab Zone 1 摆反 180° 事故）**：
  - Tripo Smart Mesh P2 直出的所有 `RawBaseline/Mesh_*_RawTripo.obj`（除最早手工转正的 `KomatsuMidori` 朝 `+Z` 外）在右手 OBJ 坐标下**统一朝 `+X` 为正面、`Y ∈ [0, 1.0]`**；
  - Unity 导入 OBJ 时会对 X 轴取反转换至左手系（`(x, y, z) -> (-x, y, z)`），因此原模进 Unity 后正面固定变为 **`-X`**；
  - 在 Unity 左手系中，把 `-X` 转正到标准角色正前方 **`+Z`** 的唯一正确旋转是 **`Quaternion.Euler(0f, +90f, 0f)`**（使外层父节点按 `180°` 面向镜头 `-Z` 与正式 `PF_Unit_*` 严格一致）。误写成 `-90f` 会直接把原模摆成背对镜头的 `180°` 反面！
- **禁止破坏既有脚本 + 封装统一入口**：
  - **严禁直接覆写已有 `RawBaseline/Mesh_*_RawTripo.obj` 的顶点朝向**（全队 `Tools/process_*_chibi.py` 均按 `+X` 正面做 `transform_raw_to_unity` 刚体旋转，改原文件会造成二次旋转）；
  - 在 `PixelStabilityLabBuilder.cs` 中统一收口到单一辅助方法放置 RawTripo 对照位（默认子视觉旋转 `+90° Y`，仅 `KomatsuMidori` 为 `0°`），杜绝手工复制粘贴写错正负号。
- **二次复用为环境雕像 / 玩偶 / 石像摆件（联动 [Scene_Asset_And_LevelDressing_Guide.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Scene_Asset_And_LevelDressing_Guide.md) 第五节）**：
  - `RawTripo` 原模保留了与终版角色「相近但比例与细节略有差异」的天然雕塑手办感，非常适合作为安全屋手办、迷宫石像、纪念雕像、房间抱枕/玩偶等环境装饰；
  - 封装为场景摆件 Prefab（`PF_Prop_Statue_<Char>.prefab`）时，必须在**根节点将脚底中心归零、子网格一次性固定 `+90° Y` 转正至标准 Unity `+Z` 正面**，使地编摆放时直接沿用标准朝向零心智负担！
