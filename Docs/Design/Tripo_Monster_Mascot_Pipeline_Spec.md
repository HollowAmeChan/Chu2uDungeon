# Chu2uDungeon 粉丝 / 怪物（Mascot & Monster）资产自动化生产规范（SOP v2.0 · 9 物种量产实战版）

> **生效状态**：正式生产规范 v2.0（已覆盖 **9 大粉丝/怪物物种**全链路实机验证：`CosmicCat 宇宙猫 / Chlorophyll 叶绿素 / PinkAxolotl 小粉螈 / Lvdong 绿冻 / Manqu 满区 / Xiaobotu 小博兔 / Huluobo 胡萝卜 / Yatuanzi 雅团子 / Lingjuli 澪拒离`）  
> **适用范围**：所有非人形粉丝、吉祥物、多形态/多色变体、小怪与 Boss  
> **关联架构规范**：像素密度（`53 px/m` / `1060×596`）、4 邻域内描边与 `_CameraNormalsTexture.a` 四档材质描边配置见 [Pixel_Rendering_And_Outline_Architecture.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Pixel_Rendering_And_Outline_Architecture.md)；人形角色 SOP 见 [Tripo_Chibi_Articulated_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md)；自由沙盒接入见 [PixelLab_FreeSandbox_Architecture_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/PixelLab_FreeSandbox_Architecture_Spec.md)。  
> **实机归档示例**：[CosmicCat_SolidJelly_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/CosmicCat_SolidJelly_Live_Showcase.png) · [Lvdong_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Lvdong_Live_Showcase.png) · [Manqu_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Manqu_Live_Showcase.png) · [Xiaobotu_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Xiaobotu_Live_Showcase.png) · [Huluobo_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Huluobo_Live_Showcase.png) · [Yatuanzi_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Yatuanzi_Live_Showcase.png) · [Lingjuli_Live_Showcase.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/Lingjuli_Live_Showcase.png)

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
- [ ] **兼容主线地下城与自由区（SOP v2.0 强制）**：保留既有 `ProceduralBounceMotion` 与 `ContactShadow`，所有新粉丝 `*PixelMotion` 必须实现 `ISandboxMascotRig`（显式将动作索引 `0` 映射为原地待机，暴露准确 `DefaultSpecialToggleA/B` 避免默认态被覆盖），并在 `SandboxCatalogBuilder` 注册归属主播 `affiliatedStreamerId`；EditMode 回归测试全绿。

---

## 四、9 物种量产实战经验沉淀（SOP v2.0 避坑与进阶法则）

以下法则提炼自 `Lvdong / Manqu / Xiaobotu / Huluobo / Yatuanzi / Lingjuli` 全链路实机打磨与用户返工修正，后续新增任何粉丝或怪物必须直接沿用：

### 1. 建模路线择优：Tripo Smart Mesh P2 vs Python 程序化直出
- **有机软萌体态 / 复杂不对称造型**（`Lvdong / Manqu / Xiaobotu / Huluobo / Lingjuli`）：优先走 **Stage 0A Clay-LowPoly 四视图 → Tripo Smart Mesh P2**；Stage 0A 必须主动拉开**同类动物的剪影区分度**（如 `Xiaobotu` 采用**无腰圆筒麻薯 + 超短肉手**以区分梨形收腰的 `Lvdong`、`Huluobo` 采用宽脸颊蹲坐露橙肉垫）。
- **规则几何体 + 精密悬浮镂空件**（如 `Yatuanzi` 球体 + 螺旋卷角 + 真 3D 镂空哥特光环 + 蝠翼 + 心尖红宝石尾）：推荐直接 **Python 程序化精密低模直出**（[build_yatuanzi_meshes.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/build_yatuanzi_meshes.py)），可精准锁死 `53 px/m` 最小抗吞线厚度、天然产出独立水密骨骼、0 Tripo 消耗且改参数秒级重出。
- **网络故障排查**：若 Tripo MCP 报错连接不可达 IPv6（如 `oauth.tripo3d.ai` 解析到异常 IPv6），先提示用户开启代理 TUN 模式重试，切勿盲目替换劣质底模。

### 2. 🚨 倾斜帽檐/程序化几何法线绕序铁律（`Xiaobotu` `da15168` 血泪教训）
- **踩坑根因**：为避免宽檐魔女帽在俯视角遮挡眼睛而将帽檐后仰 `-11.5°` 时，若顶/底面绕序判定仍使用未旋转的水平参考点 `core.y`，后半圈顶面高度落至 `core.y` 以下会导致法线翻朝下，在标准单面剔除（`_Cull = 2`）下背面大帽檐直接**透空消失**！
- **铁律**：所有带倾斜角 `(tilt_x, tilt_z)` 的程序化帽檐/片体，必须用同步旋转后的精确法向矢量 `brim_up` 约束顶/底/外/内四面绕序；导出前强制执行自动化流形与体积自检（**`inconsistent_halfedges == 0` 且有向体积严格 `> 0`**），并在实机验收中**必看正背面与 3/4 背面**！

### 3. 材质分层与毛色明度锚定铁律
- **无渐变多层菲涅尔纯色果冻（`Chu2u_LvdongSolidJelly.shader`）**：并非所有果冻怪都适合宇宙猫的屏幕空间菱形格/竖向渐变；纯色果冻生物（`Lvdong`）应去掉肚皮/下半身竖向渐变，以**核心厚薄透色 + 宽幅次表面菲涅尔 + 锐利玻璃外菲涅尔 + 多点气泡 MatCap** 表现果冻感（`_InternalOutlineMask = 0.50`），头顶不透明配件（如奶油樱桃小蛋糕 `Part_CrownCake`）独立拆件走 `Chu2u/PixelToonLit`（`_InternalOutlineMask = 0.25`）形成清晰材质分层。
- **深炭黑 & 纯白防吞边明度区间**：
  - 暖深炭黑系（`Huluobo`、`Yatuanzi_Black`）：主基色锁在 **`#484245 ~ #524A44`**（严禁纯黑 `#000000`），配合 `_InternalOutlineMask = 0.25` 保留 4 阶明暗与清晰外轮廓；
  - 纯白系（`Xiaobotu`、`Lingjuli`）：主基色锁暖奶白 **`#F7F5F2`** + `_InternalOutlineMask = 0.25`（柔彩外轮廓），亮暗地板均不融边、零黑圈杂线。

### 4. 🚨 超小画幅（`4×5 px` 眼睛）表情、眉毛与刘海透显调校铁律（`Manqu` 5 轮精修沉淀）
- **小画幅眼部高光克制法则**：单只眼在 `53 px/m` 下仅占 `4×5 px` 时，纯白刺眼高光点会显得诡异失真；若原设确需保留粘土月牙眼高光（如 `Manqu` 参照 `manqu_07`），高光亮度必须压柔至**淡灰天蓝（如 `RGB(126,158,186)`）且面积 `≤ 22%`**；其余标准粉丝延续无高光哑光大眼。
- **眼间距 + 高位分离塑形眉 + 严格忠实眉形弧度**：
  - 切忌眼距过窄造成对眼感，也切忌把粗眉弧紧贴在眼眶上沿（会像惊愕圆眉）；
  - 将加粗加深的眉毛抬高至额头高位与眼睛彻底解耦，并**严格还原原设眉尾走势**（如 `Manqu` 的外眼角耷拉斜弧 `╭ ╮`，绝不偷懒画成千篇一律的耸起拱眉 `∩ ∩`！）。
- **俯视透眉阈值与 10× 逐像素对比工作流**：
  - 含前刘海的 Q 版粉丝开启 `EyesOverHair`（Stencil `4`）时，`_EyeMaskMinY` 过高（`0.64`）会在 `34°~45°` 俯视下把外垂眉尾切掉；实机需调优至 **`_EyeMaskMinY ≈ 0.50`、`_OverHairAlpha ≈ 0.88`**，既完整透出耷拉斜眉又让颊侧腮红与小嘴自然藏在内翘包脸鬓发后方；
  - 微调小脸五官时，务必把实机 `53 px/m` 截图与降采样至同分辨率的原图并排放大 **`10×`** 逐像素对照（同步校验 `PixelToonLit` 光照增益下的真发色与暖桃粉肤色，避免浅灰发被光照冲成过曝纯白）。
- **俯视贴片上移 & 单槽眨眼复用**：矮萌蹲坐或浮空圆球粉丝在 `34°` 俯视下可将 `FacePlate` 适当上移 `+3~4 cm` 居中显示；若 8 格图集全部用于官方高萌表情（如 `Huluobo / Lingjuli / PinkAxolotl`），自动眨眼直接复用 `Sleepy / CozySmile` 槽位，不浪费独立槽位。

### 5. 多形态 / 多体型 / 持续浮空架构规范
- **先校准迷你/默认形态的矮萌体量**：多体型粉丝（如 `Manqu`）切忌把初版小号做得过高过长——先把最萌矮胖版定为 `Small`（`~0.52~0.58 m`），再通过**共享头部 + 模块化半球嵌套奶油环**往上叠出 `Large`（`~0.74 m`）与 `GiantBoss`（`~1.06 m`，挂直立 `gravity=0` `PixelSpringBone` 链），并保留默认闭合可爱小嘴（张大嘴留给 `HappyD` 表情槽）。
- **共享主体换帽 / 换挂件零成本多变体**：`Xiaobotu`（博士帽金流苏 vs 魔女帽四角星+2段弹簧尖）、`Huluobo`（双荧光棒打 Call vs 橙色大耳机）、`Yatuanzi`（6 色恶魔球 + Boss）与 `Lingjuli`（棕立耳翘尾白猫 vs 白垂耳短尾小狗）均验证了高复用变体管线。
- **持续浮空型粉丝规范（`Yatuanzi`）**：球底常驻离地 `~0.30 m`，地面同步配随高度反比缩放的 `ContactShadow` + 实时投影凸显悬空感，双翼挂独立肩轴 `12 FPS` 扑扇，悬浮光环挂 `PixelFloatingFollowNode` 错拍微漂。
