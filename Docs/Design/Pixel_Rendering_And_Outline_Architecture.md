# Chu2uDungeon 像素稳定渲染与材质驱动描边架构规范（Architecture Spec v1.2）

> **生效状态**：核心渲染架构铁律（已通过主线地下城与 `PixelStabilityLab` 全量实机验收 + WebGL2 GLES3x 零报错编译校验）  
> **适用引擎**：Unity `6000.3.15f1` 原生 URP `17.3.0`（Forward+，Render Graph API，WebGL2 GLES3x 目标）  
> **核心代码**：[Chu2u_DepthNormals.hlsl](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_DepthNormals.hlsl)、[Chu2u_PixelOutlineComposite.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelOutlineComposite.shader)、[PixelOutlineRendererFeature.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelOutlineRendererFeature.cs)

---

## 一、核心渲染基准（实验 E 完全体 · 锁死参数）

| 渲染层 | 标准规范 | 说明 |
|---|---|---|
| **世界锁定像素密度** | **`53 px/m`**（`1060×596` 逻辑像素画幅） | 像素尺度严格绑定世界坐标而非屏幕尺寸，离散缩放档位不改变世界像素均一性，彻底抑制蠕动 |
| **投影与亚像素补偿** | 正交相机 + 整像素步进原点对齐 + 亚像素显示补偿 | 镜头平移、4 向旋转吸附、进出战斗缩放均无像素闪烁/锯齿爬行 |
| **光影阶梯** | 4 阶 Toon Ramp + 世界网格对齐阴影采样（`Chu2u_ShadowGrid.hlsl`） | 保持明亮通透动漫色调，阴影边界无高频闪烁 |
| **描边架构** | **4 邻域内描边（Inner Silhouette）+ 材质语义化 4 档配置（Profile ID）** | 杜绝传统 8 邻域外扩导致的细手细脚变胖问题，并支持不同材质自定义描边色语义与内线开关 |
| **动画同步律** | **两层分离**：美术部件动画统一锁死 `12 FPS`（`ActorAnimationClock`）；程序化整像素位姿/相机平滑独立 | 角色关节、表情、怪物弹跳、电波特效全部同步抽帧，零微蠕动 |

---

## 二、材质驱动描边架构：`_CameraNormalsTexture.a` 四档配置编码

### 2.1 设计动机与零开销优势

在像素化 3D 渲染中，不同资产对描边的视觉需求存在本质差异：
- **人形角色**（小松绿、枝堇、羽啾）：需要**深墨色外轮廓** + **角色内部柔和折角/层次内线（`0.65`）**来勾勒刘海、贝雷帽、衣领和背包，但绝对不能把内线渗漏到脚底周边地板上；
- **实心果冻 / 发光能量体 / 灵体怪物**（如宇宙猫 CosmicCat）：需要**亮白发光外轮廓**且必须**关闭内部法向/深度黑线**（否则会在大眼边缘与飞碟裙檐折痕处勾出难看的「中间黑圈」）；
- **场景地板与墙壁**：需要标准深色外轮廓，但必须**关闭内部法向描边**，且紧贴任何角色的边缘地板像素必须被屏蔽，避免出现浅灰外环。

如果为「任意材质自定义 RGB 描边色」新增一张全屏 G-Buffer RenderTexture，会额外增加一次全场景绘制或 MRT 带宽，对 WebGL2 性能极不友好，也容易导致画面描边颜色失控。

因此，本架构采用**零额外 RT、零额外 DrawCall、WebGL2 原生满速**的方案：  
URP Forward+ 的 `_CameraNormalsTexture` 底层格式为 `R8G8B8A8_SNorm`（或 `R16G16B16A16_SFloat` / `R32G32B32A32_SFloat` 回退，以及 `_GBUFFER_NORMALS_OCT` 下的 `R8G8B8A8_UNorm`），其 `.a` 通道在全平台均具备 **≥ 7-bit 正向精度**。我们在每个 Shader 的 `DepthNormals` Pass 中通过 `EncodePixelNormals(normalWS, _InternalOutlineMask)` 将**材质描边配置档（Outline Profile ID）**写入 `.a` 通道，并由全屏合成 Pass [Chu2u_PixelOutlineComposite.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelOutlineComposite.shader) 单次解码执行。

### 2.2 四档编码表（全项目统一协议）

解码区间以 `0.25` 间隔划定，具备 `±0.125` 宽抗量化安全裕量（无视 7-bit/8-bit 精度截断误差）：

| 材质属性 `_InternalOutlineMask` | Composite 解码区间 | 语义档位名 | Layer 1 外轮廓（4 邻域内收 1px） | Layer 2 内部深度跳变/凹法向内线 | Layer 3 凸折角高光 | `isActor` 地板防渗色屏蔽 | 典型适用资产 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`0.00`** | `< 0.125` | `Scene`（默认） | 标准深色内描边（`color * _Ink.x` + 深紫黑锚点） | **关闭** | 开启（远离角色处） | `0`（被 Actor 保护） | 地板、墙体、场景家具、静态道具 |
| **`0.25`** | `[0.125, 0.375)` | `SoftChromaticActor` | **柔和同色系浅加深外轮廓**（`color * 0.58`，无纯黑锚点，亮暗地板均清晰） | **关闭** | **关闭** | **`1`**（零地板外环） | **毛绒/纯白/深炭黑圆润粉丝与小怪**（叶绿素、小粉螈、满区、小博兔、胡萝卜、雅团子、澪拒离、绿冻头顶蛋糕）+ **多切面水晶宝石专武**（弥月 `PrimogemCrystal`，防黑线割裂宝石切面） |
| **`0.50`** | `[0.375, 0.750)` | `LuminousWhiteActor` | **高明度奶白/微同色亮白外轮廓**（`lerp(color*1.15, white, 0.86~0.94)`） | **关闭**（绝不勾中间黑圈） | **关闭** | **`1`**（零地板外环） | **宇宙猫（图案实心果冻 `CosmicCatSolidJelly`）、绿冻（无渐变多层菲涅尔果冻 `LvdongSolidJelly`）、发光圣光背环（克罗雅 `M_Kloa_BackHalo`，环宽 ≥ 6 cm 约 3.5 px 包住金渐层核心，禁误设 `0.00` 黑边）、幽灵/电波/能量体** |
| **`0.85`** | `[0.750, 0.920]` | `ArticulatedAccent` | 标准深色内描边（`color * _Ink.x` + 深紫黑锚点） | **开启 + 跨材质边界 1px 强描边**（与 `1.00` 角色本体交界处自动勾出干净 1px 暗线） | 开启 | **`1`**（零地板外环） | **贴合亮发/浅衣的高亮头饰**（如柚雨 `M_Kioi_HairFlower` 纯白四瓣发花，彻底杜绝黑色几何壳穿模） |
| **`1.00`** | `> 0.920` | `ArticulatedCharacter` | 标准深色内描边（`color * _Ink.x` + 深紫黑锚点） | **开启**（项目锁定 `柔和内线 0.65`） | 开启 | **`1`**（零地板外环） | **所有 Q 版人形角色**（羽啾、小松绿、枝堇） |

### 2.3 三层合成、透明贴片遮挡与防渗色保护规则

- **注入时机铁律（`RenderPassEvent.BeforeRenderingTransparents`）**：
  - [PixelOutlineRendererFeature.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelOutlineRendererFeature.cs) 严格在不透明与天空盒之后、**所有透明渲染（`DrawTransparentObjects`）之前**执行屏幕空间描边合成；
  - 合成结果写入同格式无深度临时颜色目标并替换 `resources.cameraColor`（**绝不提前调用 `SwitchActiveTexturesToBackbuffer()`**），确保原始 `resources.cameraDepth`（含不透明深度与头发 `Stencil Ref 4`）完整保留给随后的透明 Pass；
  - **零额外掩码 RT、零额外 DrawCall 一举解决三类透明贴片叠加问题**：
    1. **情绪泡泡 / 刀光 / 电波弧等实心像素贴片（`Chu2u/PixelSpriteStripUnlit`）**：经硬件 `ZTest LEqual` 绘制在已描边场景之上，当泡泡位于角色/物体前方时 **100% 干净遮挡后处理描边**（零黑/白描边疤痕透穿泡泡），当位于更近前景角色后方时仍被前景角色及其描边自然遮挡；
    2. **半透明头纱 / 能量护盾 / 噪波火焰与光柱（`PixelTranslucentVeil`、`PixelGuardBarrierVfx`、`PixelAuraNoiseVfx`、`CosmicJelly`）**：平滑叠加在已描边角色之上（既保留纱/盾后角色剪影，又绝不会在亮白盾边/火焰/薄纱表面盖上黑描边）；
    3. **表情贴片与透刘海眉眼（`Chu2u/PixelFacePlate`）**：头发 `Stencil Ref 4` 完整保留，眉眼在刘海内线之后叠加，彻底杜绝刘海内部折线切穿眼球。

在 [Chu2u_PixelOutlineComposite.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelOutlineComposite.shader#L56-L145) 中，每个像素严格按以下顺序判定：

1. **Layer 1（外轮廓 Silhouette，`hits > 0.5`）**：
   - 仅当当前像素比 4 邻域（左/右/上/下）更靠近相机且深度差超过自适应掠射阈值时命中（永远向物体内部收 1px，绝不向外膨胀变胖）；
   - 按 `profileC` 分发外轮廓色：`0.50` 走亮白果冻边，`0.25` 走无黑锚点柔彩边，`0.00` 与 `1.00` 走标准深墨边。
2. **Layer 2（角色专属内线，`intC = step(0.75, profileC)`）**：
   - 只有 `profile >= 0.75`（即 `1.00` 人形角色）才执行二阶深度跳变（捕捉 `2.5cm+` 刘海/帽子/背包重叠）与连续表面凹法向谷（捕捉领口/袖口/帽檐折痕），且邻域必须同属 `>= 0.75`，确保 **100% 排除场景地板与圆润果冻怪**。
3. **Layer 3（场景凸折角提亮 + `sceneNextToActor` 屏蔽）**：
   - 凡任意角色档位（`isActor = step(0.125, profile)`，包含 `0.25 / 0.50 / 1.00`）均会屏蔽紧邻场景像素的 Layer 3 折角计算，彻底杜绝角色外围地板出现 1px 浅灰/亮灰光晕；
   - `0.25` 与 `0.50` 档位自身跳过 Layer 3，保证光滑果冻/曲面 MatCap 表面 100% 纯净无后处理杂线。

---

## 三、新增自定义 Shader 接入检查清单

今后为项目编写任何新的不透明自定义 Shader 时，必须遵守以下 4 条接入铁律：

1. **必须提供 `DepthNormals` Pass** 并 `#include "Chu2u_DepthNormals.hlsl"`，在片元中先执行 `clip(_Chu2uEnablePixelDepthNormals - 0.5);`，再返回 `EncodePixelNormals(i.nWS, _InternalOutlineMask);`。
2. **必须暴露属性 `_InternalOutlineMask`**（并放入 `CBUFFER_START(UnityPerMaterial)` 保证 SRP Batcher 兼容）：
   - 场景/道具材质固定设为 `0.00`；
   - 人形角色身体/头发/饰品设为 `1.00`（面部贴片 `Chu2u/PixelFacePlate` 不写 `DepthNormals`，避免干扰五官）；
   - 实心果冻/发光能量体（含其独立大眼子件 `Part_Eyes`）全套统一设为 `0.50`（确保 3/4 视角下外眼轮廓也保持完整亮白，不出现黑缺口）；
   - 圆润无内线普通生物设为 `0.25`。
3. **透明/特效贴片不写 `DepthNormals`**（如 `Chu2u/CosmicJelly` 虚影、`Chu2u/PixelSpriteStripUnlit` 电波弧、`Chu2u/PixelDecalTransparent` 脚底接触影），避免把半透明面片错误勾成实心像素框。
4. **必须通过严格 WebGL2 GLES3x 校验**：所有新建/修改 Shader 须通过 `PixelStabilityLabBuilder.CheckShaders()` 编译校验且 0 报错。

---

## 四、轻量 12 FPS 二次物理架构：`PixelSpringBone`（双马尾 / 尾巴 / 触手 / 飘带统一规范）

为了避免引入重型第三方物理插件（Burst/Jobs/PhysX 碰撞体在 WebGL2 单线程 WASM 下负担过重，且 60 FPS 连续插值会破坏项目「两层 12 FPS 离散同步律」产生微蠕动），全项目软体部件统一采用自研零 GC 组件 [PixelSpringBone.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelSpringBone.cs)（`[DefaultExecutionOrder(45)]`）：

### 4.1 核心算法与架构特点

1. **无条件稳定辛欧拉质点弹簧（Symplectic Spring-Damper + 定长约束 + 锥角限位）**：
   - 内部按帧率无关的子步（`subDt <= 1/60s`）在世界空间积分末端质点 `tipPosWS`，使用无量纲阻尼比 `drag`（$\zeta$：`0.25` 弹润双马尾、`0.35~0.45` 丝滑尾巴、`0.85+` 厚重披风/触手）与角频率 $\omega = \text{stiffness} \times 24$；
   - 每子步强制执行精确骨长投影（永不拉伸）、相对静止朝向的锥角限位 `maxAngleDeg`（永不反折），以及可选零 PhysX 开销的**球体排斥推离** `repelColliders`（防止双马尾/尾巴穿入躯干肩膀）；
   - 内置**瞬移保护** `maxTeleportDistance`（进出战斗场地/切换楼层大位移时刚性平移质点并清零冲量，绝不炸飞）。
2. **严格遵守 12 FPS 统一拍点提交（零 60 FPS 微蠕动）**：
   - 物理在连续时间平稳积分，但骨骼 `localRotation` 仅在 `ActorAnimationClock`（默认 `12 FPS`）推进新拍点时才提交写入；
   - 在 `PixelStabilityLab` 中受 HUD 帧率开关统一同步（支持 `60 / 15 / 12 / 10 / 8 FPS` 实时对比）。
3. **单骨摆锤 & 多骨软体链双模式 + 「只 K 根部」动画叠加**：
   - **单骨摆锤模式**（默认：`bones` 留空或 1 根，配合 `tipLocalOffset`，留零可自动按子网格最远顶点估算）：适用于轻量单段缎带、呆毛、耳朵；
   - **多骨链模式**（`bones[]` 或 `autoCollectChildChain = true`，支持 `tipStiffnessScale < 1` 逐节变软）：适用于 3 段双马尾（`TwinTailLPivot_0 -> _1 -> _2`）、2 段软体尾巴（`TailPivot -> TailPivot_1`）、触手、长辫子、围巾、披风；
   - **只 K 根部工作流**：默认开启 `layerOverAnimation = true`（自动识别并保留 `ChibiArticulatedRig` 或 Unity `Animator` 每帧 K 出的根部旋转，把物理惯性/阻尼拖尾叠加在其上方；多骨链还可勾选 `excludeRootFromSimulation = true` 让根骨 100% 锁死 K 帧、子链全程自动软体跟随！）。

### 4.2 项目推荐参数预设

| 挂件类型 | `stiffness` | `drag` ($\zeta$) | `gravityPower` | `maxAngleDeg` | `tipStiffnessScale` | `breezeAmplitude` | 典型实例 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **3 段 Q 版大双马尾** | `0.31` | `0.23` | `0.85` | `32°` | `0.42` | `0.72` | 羽啾 `TwinTailLPivot_0..2` / `TwinTailRPivot_0..2`（`TorsoPivot` `r=0.22m` 排斥球，S 形波浪甩尾） |
| **2 段柔韧活力尾巴** | `0.25` | `0.21` | `0.12` | `40°` | `0.46` | `0.90` | 羽啾电线尾 & 枝堇紫叶尾 `TailPivot -> TailPivot_1`（柔顺大幅摆动，零僵硬） |
| **多节软体触手 / 长尾** | `0.30~0.40` | `0.25~0.42` | `0.40~1.00` | `35°~45°` | `0.45` | `0.50` | 未来触手/长辫/丝带资产（只 K `bones[0]`，`excludeRootFromSimulation=true`） |
| **厚重披风 / 围巾** | `0.55` | `0.75~0.90` | `2.20` | `24°` | `0.65` | `0.20` | 高阻尼低回弹衣摆/挂饰 |

### 4.3 地面防穿透平面约束（`floorPlaneY`）
- `PixelSpringBone` 默认开启地面约束：`enableFloorCollision = true`、`floorPlaneY = 0.02f`、`floorReferenceTransform` 默认绑定角色根 `Transform`（若未显式绑定，则回退查找 `IPixelChibiRig` 或 `transform.root`）。
- 每步积分在长度约束之前先把质点尖端钳制于 `floorY + tipRadius` 以上，并配合球冠最小安全方向高度约束，保证 `Defeat / Faint / Sleep` 倒地或低伏演出时双马尾与尾巴平铺地面而不穿透地板。

### 4.4 12 FPS 数据驱动动作、双图集表情与情绪泡泡规范
- 全人形角色复用 `ChibiAnimClip`（`ScriptableObject`）/ `ChibiAnimLibrary`（20 套通用动作 `0..19`）/ `ChibiAnimOverrideSet` 单角色覆写表，驱动嵌套于 `Visuals` 下的 `RigRoot` 执行 `rootOffsetLocal`（纵向偏移按 `Texel = 1f / PixelGrid.WorldPixelsPerMeter` 整像素量化）与局部旋转，规避 `PixelPolicyNode` 朝向量化下的万向节锁定并直接向 `PixelSpringBone` 传递惯性冲量。
- 表情系统由 `Chu2u_PixelFacePlate.shader` 单材质零切换实现：`_ExprIndex < _CommonCount`（16）采样 `_BaseMap`（4×4 通用表），`>= _CommonCount` 自动采样 `_UniqueMap`（4×2 角色特化表），严格保留 Eyes-Through-Hair Stencil `4` 规则与 WebGL2 GLES3x 单 `UnityPerMaterial` 常量缓冲区兼容性。
- 头顶动态情绪泡泡（`OverheadEmotionBubble`）与战斗刀光/尘土等特效贴片统一采用 `Chu2u/PixelSpriteStripUnlit`（支持多行图集 `_Rows` / `_RowIndex`，不写 `DepthNormals`），并受 `ActorAnimationClock` `12 FPS` 拍点驱动。

### 4.5 UI 内嵌高密度像素 3D 预览规范（`RosterStudioPreviewController`）
- 选角与角色总览界面的 3D 预览窗**严禁**使用普通高清 MSAA/Bilinear 渲染（会撕裂全作像素美术风格），必须作为高一档像素密度的次级像素相机接入同一渲染管线：
  - 注册为 `IPixelCameraSource`（`PixelCameraRegistry`），使用正交微俯视相机 + **`FilterMode.Point` 无抗锯齿 `136×152` 低分画布**（等效精度约 `~86~97 px/m`，比主世界 `53 px/m` 高约 `1.6×`）；
  - 开启完整实验 E 管线（4 阶 Toon + `PixelOutlineMode.DepthAndCrease` + 四档材质描边配置自动生效：人形深墨内线 / 宇宙猫亮白果冻轮廓 / 粉丝柔彩轮廓）与 `12 FPS` 离散量化旋转（详见 [UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md)）。

### 4.6 12 FPS 悬浮软跟随动力学全家桶（`PixelFloatingFollowNode` & `PixelFloatingGemMotion`，v1.2 新增）
除铰链摆动型的 `PixelSpringBone` 外，项目已扩展两套零 GC、锁步 `ActorAnimationClock` `12 FPS` 的悬浮组件（WebGL2 原生满速，内置瞬移保护与地面防穿透）：
- **`PixelFloatingFollowNode.cs`**（悬浮头饰 / 机械兔耳 / 恶魔光环 / 浮空随行件）：世界空间平移弹簧滞后跟随目标锚点 + 错相磁悬浮上下呼吸 + 速度惯性微倾（应用于 `Mizuki` 悬浮机械兔耳、`Yatuanzi` 哥特悬浮光环、`Kloa` 头顶悬浮光环与头后光环特效）；
- **`PixelFloatingGemMotion.cs`**（急跟随悬浮宝石/浮游炮专武）：高响应急跟随（`stiffness = 24, damping = 0.78`）+ 解除手腕剧烈旋转、自动朝向俯视像素相机微仰 `-26°` + 副晶粒同平面 12 FPS 环绕（应用于 `Mizuki` 原石星晶 `PrimogemCrystal`）；
- **超大粗尾防断缝规范**：对于半径 `~0.20 m+` 的粗大 3 段软尾（如 `Izayoi` 浣熊尾），必须配合**色环交界错径嵌套球窝**（重叠 `≥ 10 cm`）并将单节 `maxAngleDeg` 收敛至 `≤ 14°`，避免外缘拉伸超重叠深度拉裂露黑缝。

---

## 五、关联规范文档

- 官方术语库（SSOT）：[World_And_System_Glossary.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/World_And_System_Glossary.md)
- UI 灰框调试优先与像素 3D 预览规范：[UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md)
- 美术总体管线：[ART_PIPELINE.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/ART_PIPELINE.md)
- 人形角色 SOP：[Tripo_Chibi_Articulated_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md)
- 粉丝/怪物 SOP：[Tripo_Monster_Mascot_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Monster_Mascot_Pipeline_Spec.md)
- 战斗场地展开规范：[Battle_Arena_Expansion_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Battle_Arena_Expansion_Spec.md)
