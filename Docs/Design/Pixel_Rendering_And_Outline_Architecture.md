# Chu2uDungeon 像素稳定渲染与材质驱动描边架构规范（Architecture Spec v1.0）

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
| **`0.25`** | `[0.125, 0.375)` | `SoftChromaticActor` | **柔和同色系浅加深外轮廓**（`color * 0.58`，无纯黑锚点，亮暗地板均清晰） | **关闭** | **关闭** | **`1`**（零地板外环） | 浅色光滑/毛绒/圆润小怪（防纯白地板融边时可选） |
| **`0.50`** | `[0.375, 0.750)` | `LuminousWhiteActor` | **高明度奶白/微同色亮白外轮廓**（`lerp(color*1.15, white, 0.86~0.94)`） | **关闭**（绝不勾中间黑圈） | **关闭** | **`1`**（零地板外环） | **宇宙猫（实心果冻）、幽灵、电波/荧光/能量体生物** |
| **`1.00`** | `>= 0.750` | `ArticulatedCharacter` | 标准深色内描边（`color * _Ink.x` + 深紫黑锚点） | **开启**（项目锁定 `柔和内线 0.65`） | 开启 | **`1`**（零地板外环） | **所有 Q 版人形角色**（羽啾、小松绿、枝堇） |

### 2.3 三层合成与防渗色保护规则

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

## 四、关联规范文档

- 美术总体管线：[ART_PIPELINE.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/ART_PIPELINE.md)
- 人形角色 SOP：[Tripo_Chibi_Articulated_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md)
- 粉丝/怪物 SOP：[Tripo_Monster_Mascot_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Monster_Mascot_Pipeline_Spec.md)
- 战斗场地展开规范：[Battle_Arena_Expansion_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Battle_Arena_Expansion_Spec.md)
