# Chu2uDungeon 角色资产自动化生产规范（Tripo Smart Mesh P2 → 分件 + 调色板 UV + 前置表情贴片 + 12 FPS 程序化关节）

> **状态**：正式生产管线（已由「小松绿」全链路实机验证通过）  
> **核心脚本**：[process_tripo_chibi.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/process_tripo_chibi.py)  
> **核心 Shader**：[Chu2u_PixelFacePlate.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelFacePlate.shader)、[Chu2u_PixelToonLit.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelToonLit.shader)  
> **运行时动画器**：[ChibiArticulatedRig.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/ChibiArticulatedRig.cs)

---

## 一、核心设计思想（单人开发超高性价比管线）

1. **三视图 + Smart Mesh P2 原生拓扑岛拆分（0 额外拆分额度）**：
   - 将角色设定四视图裁切为同基线正方形 `front` / `back` / `left`（主体自身左侧，人物朝画左）上传至 Tripo Studio MCP；
   - 使用 `tripo_multiview_to_model`：`family = "smart_mesh"`、`model_version = "Nexus-v2.0-20260801"`（P2）、`quad = true`、`face_limit = 2500~3500`、`texture = true`、`delight = true`（不对称饰品务必省略 `symmetry`）；
   - 利用块面 Q 版 + **极细火柴棍手脚**设计，Smart Mesh P2 会原生输出完全独立的水密拓扑岛（头、发、帽饰、躯干、左臂+手、右臂+手、左腿+靴、右腿+靴），无需再调用 `tripo_segment_model` 或 `tripo_rig_model`。

2. **极简纯色调色板 UV（`276 KB → 126 B`，降幅 99.95%）**：
   - 彻底抛弃 AI 自动展开的 `1024×1024` 杂乱贴图，消除接缝渗色与旋转纹理抖动；
   - 由 `process_tripo_chibi.py` 按拓扑岛语义 + 邻面抗噪平滑将全部面片量化映射至 `16×16` 纯色调色板贴图（`FilterMode.Point`，每面 UV 严格落于对应色块像素中心）；
   - `Head`（头部网格）强制刷为纯净肤色，彻底剥离烘焙五官，面部表现 100% 交由独立 `FacePlate` 负责。

3. **独立面部表情贴片 + Stencil 头发前置渲染（Eyes-Through-Hair）**：
   - 从 `Head` 前表面自动拟合微曲面的独立 `Part_FacePlate.obj`（外偏 `+11mm`，零穿模零浮空），绑定 `128×64`（`4×2 = 8` 套像素表情：`Idle / Blink / Happy / Battle / Surprised / Hurt / Sleepy / Smug`，仅 ~`600 B`）；
   - **Stencil 严格隔离机制**：
     - 全项目默认 `Chu2u/PixelToonLit` 与 `Chu2u/PixelToonWallLit` 均配置 `Stencil { Ref [_StencilRef], Comp Always, Pass Replace }`，默认值 `_StencilRef = 0`（墙体/地面/身体/帽饰全部写 `0`）；
     - **唯有头发材质 `M_<Char>_Hair` 设置 `_StencilRef = 4`**；
     - `Chu2u/PixelFacePlate` 在 `Queue = Transparent-20` 执行双 Pass：
       - **Pass 1 (`UniversalForward`, `ZTest LEqual`)**：正常绘制整张脸（眼+腮红+嘴）；
       - **Pass 2 (`SRPDefaultUnlit`, `ZTest Always`, `Stencil { Ref 4, Comp Equal }`, `Cull Back`)**：仅将上半眼眉区（`localUv.y >= 0.36`）以 `94%` 不透明度叠加在刘海头发之前；转身背对镜头时 `Cull Back` 零透穿，被墙体遮挡时墙体将 Stencil 写回 `0` 零透穿！

4. **两层分离 · 12 FPS 程序化火柴关节动画（零蒙皮畸变）**：
   - 9 个分件在导出 OBJ 时即已将各自局部原点 `(0,0,0)` 置于精确解剖关节轴心（`Torso` 腰心、`Head/Hair/HeadAcc/FacePlate` 颈轴、`ArmL/R` 肩窝、`LegL/R` 髋窝），`rig_manifest.json` 记录 Unity 左手系轴心位置；
   - Unity 组装层级：`Visuals (PixelPolicyNode: SnapToCameraGrid + Quantized16Dir)` → `TorsoPivot`（含 `HeadPivot`、`ArmLPivot`、`ArmRPivot` 随呼吸同步微动）+ 脚部贴地的 `LegLPivot` / `LegRPivot`；
   - `ChibiArticulatedRig` 严格遵守「Layer 1 顶层仅平滑 XZ 位移 + Layer 2 全部关节旋转与眨眼/切表情锁死同一 `12 FPS` 拍点与量化角度」铁律，零帧间异步蠕动。

---

## 二、新角色量产操作命令

```powershell
# 1. 从 Tripo Smart Mesh P2 导出 OBJ+JPG 后，一行命令完成拆分 + 调色板UV + 表情贴片 + 轴心清单
python Tools/process_tripo_chibi.py --obj <tripo.obj> --tex <tripo_albedo.jpg> --out UnityProject/Assets/_Project/Art/Models/Characters/<CharName> --height 1.14

# 2. 运行 Unity 批处理构建器自动导入分件、绑定 Stencil 头发与 FacePlate、生成 Prefab 并审计 0 报错
#    Chu2uDungeon.Editor.DungeonFloor01Builder.BatchRebuildAndBuildWebGL
```


---

## 6. 黄金基准定档参数（小松绿归档验收标准 · 后续角色迁移模板）

- **全局像素密度定档**：`53 px/m`（`1060×596`, `PixelGrid.WorldPixelsPerMeter = 53f`），每个角色立绘级像素画布高度约 `63~68 px`。
- **描边算法定档**：**4 邻域内描边（零发胖）**，线性墨度 `lineDarken = 0.20`（≈ sRGB `0.48`），尖角/1px 细肢体 `0.48×` 二次深化并混入 `18%` 深暖墨锚点 `(0.018, 0.012, 0.024)`；材质关闭外扩（`_OutlineWidth = 0`），`_ShadowTint = (0.64, 0.68, 0.82)`。
- **头身比例与法线定档**（`Tools/process_tripo_chibi.py`）：
  - 基础身高 `--height 1.18`，躯干/细肢/靴子保持原比例不变；
  - 头部抗斜下压缩与圆润纵深补偿：`--head-scale-x 1.00 --head-scale-y 1.20 --head-scale-z 1.20 --head-lift 0.022`（头骨 `Z/Y ≈ 1.006`，四向体量均匀不扁头）；
  - 身体与头发采用 **Faceted 硬面法线**，`FacePlate` 采用平滑曲面并外偏 `+0.015m`。
- **8 表情 `FacePlate` 图集定档**：
  - `256×128`（`4×2`, 单格 `64×64`）超采样矢量转像素图集（`Tools/generate_komatsu_face_sheet.py`，或由 `Tools/extract_face_atlas.py` 从任意平涂肤底 `4×2` 表情排图自动扣底生成）；
  - 眼睛大块亮色表现，嘴巴自然下位纤细勾线，`_EyeMaskMinY = 0.42`、`_OverHairAlpha = 0.58`。
- **严格整像素离散动画定档**（`ChibiArticulatedRig`）：
  - 所有上下起伏严格为 `1/53 m` 整数像素倍，Idle/Walk/Battle 锁死头部 `0°` 零微抖；转台每 `0.5s`（6 拍）离散步进 `22.5°`。
- **黄金归档图**：
  - 多视图归档（高清正交 + `53 px/m` 实拍）：`Docs/Design/CharacterArchive/KomatsuMidori_Golden_MultiView_Archive.png`
  - 全 8 套表情实机展示（`53 px/m` + 高清）：`Docs/Design/CharacterArchive/KomatsuMidori_8Expressions_Live_Showcase.png`
