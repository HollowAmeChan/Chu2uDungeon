# Chu2uDungeon 粉丝 / 怪物（Mascot & Monster）资产自动化生产规范（SOP v1.2）

> **生效状态**：正式生产规范（已由「宇宙猫 CosmicCat」全链路实机验证通过；v1.2 落地 `_CameraNormalsTexture.a` 四档描边架构 `0.50` 亮白果冻外轮廓 + 清透深一阶糖果大眼）  
> **适用范围**：所有非人形粉丝、吉祥物、小怪与 Boss（如宇宙猫、叶绿素肥鸡、小粉螈美西螈等）  
> **关联架构规范**：像素密度（`53 px/m` / `1060×596`）、4 邻域内描边与 `_CameraNormalsTexture.a` 四档材质描边配置见 [Pixel_Rendering_And_Outline_Architecture.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Pixel_Rendering_And_Outline_Architecture.md)；人形角色关节与动画同步律见 [Tripo_Chibi_Articulated_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md)。  
> **宇宙猫黄金实机归档**：[CosmicCat_SolidJelly_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/CosmicCat_SolidJelly_Live_Showcase.png)

---

## 一、核心原则：形体靠 Tripo、质感靠 Shader、表情与特效靠独立贴片

与人形角色不同，粉丝/怪物往往具备**特殊材质质感**（实心果冻、绒毛、湿润皮肤、发光体等）和**多色变体**（绿/蓝/紫/红 Boss/黄），因此生产管线严格解耦为 4 层：

1. **Stage 0 输入图必须是「高对比纯净哑光形体四视图」**：
   - **严禁**把强烈的 MatCap 反光斑、碎星点或低对比度浅色眼睛画进喂给 Tripo 的参考图里——反光与花纹会干扰 Tripo 重建几何轮廓；
   - 每个关键结构区（如猫耳圆顶 / 飞碟裙檐 / 8 瓣底裙 / 超大外星眼）必须用**纯净哑光光照 + 高对比色块**拉开边界，确保 Tripo Smart Mesh P2 把大眼、耳朵、裙边等立体结构精确雕塑出来；
   - 完成后先交人工审核四视图形体，过审后再进入 Stage 1 调用 Tripo。
2. **Stage 1：Tripo Smart Mesh P2 低模建模**：
   - 将审核通过的四视图等基线裁切为正方形 `front`、`back`、`left`（朝画左）；
   - 调用 `tripo_multiview_to_model`：`family = "smart_mesh"`、`model_version = "Nexus-v2.0-20260801"`、`quad = true`、`face_limit = 1500~2200`、`texture = true`、`delight = true`；左右完全对称的吉祥物开启 **`symmetry = true`**（保证耳朵、双目、底裙 100% 镜像对称）。
   - 导出 `OBJ + JPG` 保留至 `UnityProject/Assets/_Project/Art/Models/Characters/<MonsterName>/RawBaseline/`。
3. **Stage 2：自动化清理、拆件与贴片生成（参考 `Tools/process_tripo_cosmic_cat.py`）**：
   - **体量定档**：
     - 普通粉丝 / 伴随小怪：身高 **`0.60 ~ 0.68 m`**（约为人形角色 `1.18m` 的一半，在 `53 px/m` 下占 `32~38 px`，读图极清）；
     - 精英 / Boss 变体：通过 Prefab/场景缩放至 **`1.55 ~ 1.70×`**（约 `1.00 ~ 1.10 m`），零额外建模成本；
   - **嘴坑抹平 + 独立部件拆分**：
     - 若原模面部带烘焙小嘴凹痕，脚本对嘴部局部做 Laplacian 平滑修复，保证替换表情时脸颊 100% 光洁；
     - 依据高对比反照率 + 对称性自动抽离独立高对比眼睛网格 `Part_Eyes.obj`（沿法线外推 `+4.5mm`，保证零穿模与清晰眼眶）；主体 `Part_Body.obj` 保持水密并按 **`52°` 折角平滑法线**导出（果冻/光滑生物用折角平滑法线吃满 MatCap；硬块机械怪改用 Faceted 硬面法线）；
     - 自动拟合曲面独立嘴部表情贴片 `Part_MouthPlate.obj`（外偏 `+10mm`）与头顶情绪/技能特效面片 `Part_SignalWave.obj`（支持水平 Billboard 始终正对相机）。
4. **Stage 3：单 Shader 驱动多色变体 + 通用白底染色表情/特效图集**：
   - **实心果冻 MatCap Shader（`Chu2u/CosmicCatSolidJelly.shader`）**：
     - **100% 不透明实心渲染**（兼容 `DepthNormals` 与 4 邻域内描边，零半透明深度排序 bug，WebGL2 GLES3x 0 报错）；
     - **Root 锚定屏幕/视图空间采样**（`relScreenM = (TransformWorldToView(posWS).xy - TransformWorldToView(rootWS).xy) / objScale`）：
       - 完美复刻 `BREAK_URP` 原工程的平铺动漫画感——下摆**粉彩果冻×奶白高对比菱形格裙边**（`_DiamondScale = 5.6`, `_DiamondStrength = 0.86`）与上部 **45° 斜向点状网点线**（`_DotScale = 14.0`, `_DotStrength = 0.34`）严格对齐屏幕平面、零曲面 UV 挤压；
       - 通过减去角色自身原点（`rootVS.xy`）并按模型缩放归一化，镜头平移、角色整像素弹跳与 Boss `1.65×` 放大时花纹 100% 跟随角色锁死，**完全消除普通屏幕空间采样的"泳动/贴纸漂移"问题**；
     - **黑底加色多点气泡果冻 MatCap（`Tex_MatCap_SolidJelly.png`）**：参考原工程 `Metal_Matcap (3).png`，含左上大面积果冻柔光窗 + 右上硬朗纯白胶囊高光 + 散落微气泡星点 + 玻璃感边缘光圈，配 `_RimPower = 2.9` 菲涅尔果冻白边，并对最底部裙摆轻度衰减以保证菱形格图案锐利不被冲白；
     - **纯色清透深一阶大眼模式（`_IsEye = 1`）**：取消厚重暗色垂直渐变，采用比机身**仅深约 18%~25%、保持高纯度糖果明度**的同色系纯色 `_EyeColor`（切忌压成暗绿/暗棕/暗枣红）+ 聚焦加色 MatCap 高光点缀（`pow(mc, 1.75) * _EyeMatCapStrength`）+ 均匀细锐奶白外轮廓（`smoothstep(0.56, 0.74, fres)`）；配合 `0.50` 描边档关闭内部黑线后，白边与清透糖果眼在 `53 px/m` 下通透立体且 100% 贴合 `BREAK_URP` 原版观感；
     - **材质描边配置档 `_InternalOutlineMask = 0.50`（亮白果冻外轮廓 + 关闭内线）**：机身与 `Part_Eyes` 均写入 `0.50` 至 `_CameraNormalsTexture.a`（详见 [Pixel_Rendering_And_Outline_Architecture.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Pixel_Rendering_And_Outline_Architecture.md)），实现 **1px 奶白果冻贴纸外轮廓**，彻底消除眼眶/飞碟裙檐处的「中间黑圈」，同时保留对周边地板 0 渗色屏蔽（若未来制作怕在纯白地板融边的圆润普通小怪，可改用 `0.25` 柔和同色无黑锚点档位）；
     - **单 Shader 参数切换 5 色**（薄荷绿 / 天蓝 / 薰衣草紫 / 草莓红 Boss / 柠檬黄）。
   - **白底染色 8 嘴型图集（`Tex_Face_CosmicCat_Mouths.png`, `256×128`, `4×2`）**：
     - 纯白笔画 + Alpha 通道，由各变体材质的 `_BaseColor` 自动染成对应深色墨线（一份贴图服务全部 5 色！）；
     - 标准前 4 槽：`0: ^ 倒V嘴`、`1: — 一字嘴`、`2: w 猫猫嘴`、`3: o 发电波嘴`（其余预留 `4: D 开心`、`5: ∩ 受击`、`6: • 困倦`、`7: :3 得意`）。
   - **白底染色 12 FPS 像素特效条（`Tex_CosmicCat_SignalWave.png`, `384×64`, `6×1`）**：
     - `Chu2u/PixelSpriteStripUnlit.shader` + `MaterialPropertyBlock` 零 GC 驱动 6 帧阶跃扩散电波弧，与机身压扁蓄力 / 整像素（`1/53m`）弹跳 / `±5°` 离散微摆严格锁死在同一 `12 FPS ActorAnimationClock` 上。

---

## 二、快速生产与重建命令

```powershell
# 1. 生成 MatCap / 白底 8 嘴型图集 / 6 帧 12 FPS 电波条
python Tools/generate_cosmic_cat_assets.py

# 2. 将 Tripo Smart Mesh P2 原模拆分为 Body / Eyes / MouthPlate / SignalWave
python Tools/process_tripo_cosmic_cat.py `
  --obj UnityProject/Assets/_Project/Art/Models/Characters/CosmicCat/RawBaseline/Mesh_CosmicCat_RawTripo.obj `
  --tex UnityProject/Assets/_Project/Art/Models/Characters/CosmicCat/RawBaseline/Tex_CosmicCat_RawTripo.jpg `
  --out UnityProject/Assets/_Project/Art/Models/Characters/CosmicCat `
  --height 0.64

# 3. Unity 内一键校验 WebGL2 Shader + 重建 6 色 Prefab + 重建 PixelStabilityLab 粉丝区
#    Chu2uCoreAssetsBuilder.RebuildCosmicCatPrefabs()
#    PixelStabilityLabBuilder.RebuildLab()
```

---

## 三、粉丝/怪物入库验收清单（Lab `Zone2_FansAndMonsters`）

- [ ] **WebGL2 编译 0 报错**：`PixelStabilityLabBuilder.CheckShaders()` 全通过；
- [ ] **实心果冻与大眼可读性**：`53 px/m` 下多点气泡 MatCap 高光通透有果冻感、Root 锚定屏幕空间菱形格裙边与 45° 网点线无平移/弹跳漂移、纯色清透深一阶大眼（不过度发黑、无渐变）与薄白边清晰锐利；
- [ ] **材质描边档与地板 0 渗色**：果冻/发光生物写入 `_InternalOutlineMask = 0.50`（1px 亮白果冻外轮廓、零眼眶/裙檐中间黑圈），且周边地板零浅灰外环、人形角色 `1.00` 档位零回归；
- [ ] **表情与特效联动**：`^` / `—` / `w` / `o` 嘴型在探索距离与特写下清晰可读；发电波动画的压扁、整像素弹跳与电波弧严格锁死 `12 FPS` 无蠕动；
- [ ] **兼容主线地下城**：保留 `PF_Mascot_CosmicCat_*` 的既有 `ProceduralBounceMotion` 与 `ContactShadow`，EditMode 回归测试全绿（`57/57` PASS）。
