# Chu2uDungeon 角色资产创建与修改标准作业规范（SOP v2.0）

> **生效状态**：正式生产规范（已由黄金样板角色「小松绿 KomatsuMidori」全链路实机定档验收）  
> **适用范围**：所有主角/同期队友的 **新建生产（SOP-A）** 与 **后期微调/迭代（SOP-B）**  
> **核心黄金归档**：
> - 风格参考四视图（本地参考）：`Docs/References/02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg`
> - 引擎实机多视图归档：[KomatsuMidori_Golden_MultiView_Archive.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_Golden_MultiView_Archive.png)
> - 引擎实机 8 表情归档：[KomatsuMidori_8Expressions_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_8Expressions_Live_Showcase.png)

---

## 一、全项目已锁定的视觉与技术黄金常量（禁止随意漂移）

所有新角色与旧角色修改必须严格对齐以下基准参数，确保全队同屏统一感：

| 维度 | 锁定定档参数 | 所在代码 / 资产 |
| :--- | :--- | :--- |
| **全局像素密度** | **`53 px/m`**（`1060×596`，单角色画布高约 `63~68 px`） | `PixelGrid.WorldPixelsPerMeter = 53f`、`PixelResolutionPreset.R1060x596` |
| **外轮廓描边** | **4 邻域内描边（零外扩变胖）**，`lineDarken = 0.20`（≈ sRGB `0.48`），尖角/1px 细肢 `0.48×` 二次深化 + `18%` 深暖墨锚点 `(0.018, 0.012, 0.024)`；材质 `_OutlineWidth = 0` | `Chu2u_PixelOutlineComposite.shader`、`PixelWorldTypes.cs` |
| **角色专属内线** | **默认锁定 `柔和内线 (internalLineStrength = 0.65f)`**（深度二阶跃迁 + 深度连续凹折法向），经 `_CameraNormalsTexture.a`（`_InternalOutlineMask = 1`）严格限定在角色像素内部，场景/地板/墙体默认为 `0`（0 外环渗色） | `Chu2u_DepthNormals.hlsl`、`Chu2u_PixelToonLit.shader`、`Chu2u_PixelOutlineComposite.shader` |
| **光影与阴影** | 4 阶离散 Toon + 阴影吸附；角色 `_ShadowTint = (0.64, 0.68, 0.82)` | `Chu2u_PixelToonLit.shader`、`Chu2uCoreAssetsBuilder.cs` |
| **体态与头身比** | 标准身高 **`1.18 m`**（可按角色设定微调 `±0.03 m`）；头部斜下视角防压扁校准 **`--head-scale-x 1.00 --head-scale-y 1.20 --head-scale-z 1.20 --head-lift 0.022`**（头骨纵深 `Z/Y ≈ 1.0`，四向圆润不扁头）；身体与头发采用 **Faceted 硬面法线** | `Tools/process_tripo_chibi.py` |
| **造型与色板** | 块面低模 Q 版 + **极细火柴棍手臂与小腿** + 圆鼓手掌/厚实鞋靴；**16 色纯色调色板贴图**（`16×16` PNG，`FilterMode.Point`，每面 UV 严格落色块像素中心，杜绝 AI 杂乱 UV 接缝与旋转闪烁） | `Tools/process_tripo_chibi.py` |
| **表情贴片风格** | 独立曲面 `Part_FacePlate.obj`（平滑法线，外偏 `+0.015 m`）+ **`256×128`（`4×2`，单格 `64×64`）**图集：**无高光哑光渐变大眼**（`sparkle_level = 0`）+ **加粗眉毛与上睫毛**（防 `53 px/m` 吞线）+ **极简少像素嘴巴**（自然下位不抬高） | `Tools/generate_komatsu_face_sheet.py`、`Tools/extract_face_atlas.py`、`Chu2u_PixelFacePlate.shader` |
| **头发前置隔离** | 仅头发材质 `M_<Char>_Hair` 设 `_StencilRef = 4`，其余所有身体/头饰/地板/墙体均为 `0`；`FacePlate` Pass 2 设 `Stencil { Ref 4, Comp Equal }` + `Cull Back`，`_EyeMaskMinY = 0.42`、`_OverHairAlpha = 0.72`（正视透眉眼，背面/墙后 0 透穿） | `Chu2u_PixelFacePlate.shader`、`Chu2u_PixelToonLit.shader` |
| **12 FPS 离散动画** | 两层分离铁律：Layer 1 顶层仅程序化平滑 XZ 位移；Layer 2 全部关节旋转/上下起伏/表情眨眼锁死同一 **`12 FPS`** 拍点；上下起伏严格为 `1/53 m` 整像素倍（`0 / +1px / +2px`），Idle/Walk/Battle 头部锁死 `0°` 零微抖；转台每 `0.5s`（6 拍）离散步进 `22.5°` | `ChibiArticulatedRig.cs`、`PixelCharacterTurntable.cs` |

---

## 二、标准作业流程 A：新建角色全链路（SOP-A）

> **核心原则：先定小人四视图并过审，再花 Tripo 额度建模；绝不拿未转换风格的 2D 写实/二次元立绘直接喂给 Tripo。**

### Stage 0：原立绘 → 同风格低模小人四视图立绘转换（⛔ 强制人工审核门禁）

1. **收集输入参考**：
   - 目标角色官方原立绘与 Q 版参考（如 `Docs/References/03_Sumire_枝堇/Official/*`、`FanArt_And_Chibi/*`）；
   - 黄金风格锚点：`Docs/References/02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg` 与 [KomatsuMidori_Golden_MultiView_Archive.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_Golden_MultiView_Archive.png)。
2. **风格转译要点（必须严格对齐小松绿）**：
   - **构图布局**：深灰纯色背景，横向并排 4 视图（**正视图 / 3/4 微斜前视图 / 背面正视图 / 正侧面视图**），脚底对齐同一水平基线，正交无透视畸变。
   - **头身比例**：约 `2.0~2.2` 头身，大脑袋（占总高约 `45%`）+ 紧凑上身 + 短裙/短裤 + **极细火柴棍手臂与双腿** + 圆滚手套手与厚底鞋靴（确保后续 Tripo Smart Mesh P2 自动生成独立水密拓扑岛，零额外拆分成本）。
   - **面部规范**：大块无高光哑光渐变方形/微圆眼睛 + 粗直深色上睫毛 + 极简小 `u` 嘴（居中自然下位）。
   - **细节几何化简化**：将原立绘中的透明蕾丝、薄纱、细碎刺绣、复杂褶皱**转译为厚实可读的纯色低模几何块面**（例如：蕾丝披肩→边缘锯齿/扇形纯白块面；刺绣裙摆→2~3 块高对比纯色花纹块；发饰与尾巴→体积明确、在 34° 斜俯视角和背视角下高辨识度）。
   - **不对称特征锁定**：明确区分左右侧饰品（如右侧头花、左腿饰带、单侧挎包等），保证正/背/侧四视图左右位置完全自洽。
3. **⛔ 人工审核门禁（MANDATORY GATE）**：
   - 生成四视图候选图后**立即暂停并提交用户审核**；
   - 重点请用户确认：**角色辨识度、服装/饰品简化方案、主副配色、细棍手脚与头身比、背面与侧面设计**；
   - **只有获得用户明确批准后，才允许进入 Stage 1 调用 Tripo MCP。**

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
2. **强制执行黄金校准参数**：
   ```powershell
   python Tools/process_tripo_chibi.py `
     --obj UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/RawBaseline/Mesh_<CharName>_RawTripo.obj `
     --tex UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/RawBaseline/Tex_<CharName>_RawTripo.jpg `
     --out UnityProject/Assets/_Project/Art/Models/Characters/<CharName> `
     --height 1.18 --head-scale-x 1.00 --head-scale-y 1.20 --head-scale-z 1.20 --head-lift 0.022
   ```
3. **产物检查清单**（输出于 `UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/`）：
   - `Part_Torso.obj`、`Part_Head.obj`（纯净肤色、0 烘焙五官）、`Part_Hair.obj`（与头骨严格分离）、`Part_HeadAcc.obj`、`Part_ArmL.obj`、`Part_ArmR.obj`、`Part_LegL.obj`、`Part_LegR.obj`（全部硬面法线 `flat_normals=True`，原点即解剖关节轴心）；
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

- [ ] **比例与体态**：高清正交 + `53 px/m` 下四视图（正 / 3/4 / 正侧 / 背）头厚饱满、与同屏小松绿体量协调、细棍四肢无外扩变胖；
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
    Tripo_Chibi_Articulated_Pipeline_Spec.md          # 本文档（唯一权威角色生产与修改 SOP）
    CharacterArchive/
      KomatsuMidori_Golden_MultiView_Archive.png      # 小松绿黄金多视图归档（已定档）
      KomatsuMidori_8Expressions_Live_Showcase.png    # 小松绿 8 表情实机归档（已定档）
  References/                                         # 本地参考（.gitignore 排除，严禁入库）
    01_Chu2u_羽啾/                                     # 羽啾官方立绘 + BREAK_URP 3D 渲染参考
    02_Viridis_小松绿/StyleRef_LowPolyChibi_4View.jpg  # 小松绿同风格低模 Q 版四视图基准参考
    03_Sumire_枝堇/                                    # 枝堇官方 3 差分立绘 + Q 版 + 小粉螈参考
Tools/
  process_tripo_chibi.py                              # Tripo OBJ -> 9 分件 + 16 色板 UV + FacePlate + rig_manifest
  generate_komatsu_face_sheet.py                      # 矢量超采样 -> 256x128 无高光 8 表情图集生成器模板
  extract_face_atlas.py                               # 平涂肤底 4x2 表情排图 -> 256x128 透明图集扣底工具
UnityProject/Assets/_Project/
  Art/Models/Characters/<CharName>/                   # RawBaseline/ + Part_*.obj + Tex_* + rig_manifest.json
  Art/Palettes/                                       # M_<CharName>_Palette / _Hair / _FacePlate / _RawTripo
  Prefabs/Characters/PF_Unit_<CharName>.prefab        # 运行时可复用角色 Prefab
  Scenes/PixelStabilityLab.unity                      # Zone1_Characters 永久一角色一排校准区
```
