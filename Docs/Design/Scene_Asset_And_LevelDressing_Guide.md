# Chu2uDungeon 场景资产方案与地编准则（Asset & Level-Dressing Bible）

> **定位**：单人开发可控、高复用、强氛围的场景地编与美术生产规范。  
> **视觉基准**：融合《棕色尘埃 2（Brown Dust 2）》的**大/中/小分块地面、渐变噪声破格、多层贴花与高密度边缘生活道具** + 《魔界战记 7》的**清晰体积、墙顶下挂裙边、低多边形 3D 比例** + Chu2uDungeon 独有的 **Zero-Bayer 点彩像素块工艺**。

---

## 一、贴图与材质铁律（Zero-Bayer 点彩像素块流程）

所有新场景贴图必须经由 [`Tools/ArtPipeline/cluster_stipple_pixelizer.py`](../../Tools/ArtPipeline/cluster_stipple_pixelizer.py) 处理，严格执行以下 4 条准则：

1. **彻底禁用拜耳（Bayer 4×4）规则网点**：禁止在贴图纹理表面使用规则棋盘格或机械交叉网点。
2. **保结构、仅扩散纹理**：
   - 木板拼缝、石板倒角、窗框竖梃、家具轮廓、地面镶边等**结构线**由 `structure_mask` / Scharr 边缘检测锁死，保持 1–2px 锐利原状，绝不打散。
   - **仅在材质内部纹理区域**使用有机小像素块集群（`2×1`、`1×2`、`2×2`、`3px L 形`、`3×1` 笔触块）进行点彩式扩散，并做孤立 1px 杂点清理（despeckle）。
3. **强化二分（Cel Two-Tone）**：先经保边双边滤波压平脏灰过渡，再以 `cel_contrast ≈ 1.40–1.48`、`cel_lock ≈ 0.20–0.24` 拉开亮面与暗面的清晰块面，保证远看体积硬朗。
4. **冷暖色阶丰富（Hue-Shifted Ramps）**：禁止纯黑白加减明度；所有材质采用 5 阶色相偏移色带：
   - **受光高光**：偏暖/微奶油或柔薄荷提亮；
   - **固有中调**：饱和稳定、不抢角色；
   - **暗部阴影**：向冷色（深靛蓝、暗紫李、深青绿、暖棕红）偏移，暗部有色彩呼吸感。

---

## 二、地面系统设计（借鉴《棕色尘埃 2》破除“格子瓷砖感”）

针对传统 DRPG 地板容易出现“死板纵横瓷砖线”的问题，采用 **4 层复合地面方案**：

### 1. S/M/L 大中小层次分块 + 渐变噪声断缝
- 室内硬质地面（卧室、公司大楼、实验室）禁止 `1×1` 均匀方砖，改用 **大/中/小（L + M + S）复合板块**（如 1 块 `2×2` 大板 + 2 块 `2×1` 中板 + 4 块 `1×1` 小板），在隐约有序的几何节奏中打破单调感。
- 贴图接缝处乘以**低频渐变磨损噪声**，让部分接缝淡化/消融，视觉上弱化“像素格子”边界。

### 2. 大地图转大尺度平铺（Macro World-Space Tiling）
- 野外、植物园、溶洞等大面积地图**直接避免做瓷砖**，改为 `4m–8m`（2–4 个逻辑格）大尺度无缝连续贴图（泥土、苔藓地、水蚀岩面、木纹长条板），并在 `Chu2u_PixelToonLit` 中叠加世界空间低频 `_MacroMap` 明暗与色温漂移，彻底消除重复感。

### 3. 混合地形表面（每张地图至少 2–3 种地面语言）
每层地图按**功能区**混排地面（而非全图同一种地砖）：
- **主通行带**（如走廊地毯、石板主道、木地板）：低对比度、脚感清晰；
- **功能/边缘区**（如休息区瓷砖、苔藓土坡、浅水洼、地毯镶边）：色温或肌理与主道形成温和区分；
- **视觉焦点区**（如卧室中庭凹陷地砖/地毯、植物园水池中心、实验室核心试验区）：局部专用地砖或贴花组合。

### 4. 三层挂点贴花堆叠（复用现有 `DungeonModuleSockets`）
利用已建好的 **9 个地面挂点**（`FloorCenter`、`FloorCornerNE/NW/SE/SW`、`FloorEdgeN/S/E/W`）和 **6 个墙面挂点**（`WallTopHang`、`WallCenter`、`WallLeft/Right`、`WallBaseLeft/Right`），用 3 层零冲突高度偏移实现《棕色尘埃 2》级别的“特调地面”质感：

| 贴花层 | 高度偏移 (`y`) | 挂载点 | 负责内容 |
| :--- | :---: | :--- | :--- |
| **Layer 1：大面积氛围/材质过渡** | `+0.005m` | `FloorCenter` | 卧室地毯、地砖嵌花、大片苔藓床、地面反光水洼、实验室安全警戒框 |
| **Layer 2：墙脚/边角破界过渡** | `+0.010m` | `FloorEdge*` / `FloorCorner*` | 墙根苔藓爬藤、走廊踢脚线阴影脏迹、落叶/泥土渗边、窗下阳光投影斑块 |
| **Layer 3：微观叙事散落层** | `+0.015m` | `FloorCorner*` / `FloorCenter` | 散乱的报纸、A4 文件纸、碎瓦砾粉尘、脚印/咖啡渍、地面理线槽 |

---

## 三、地编摆件四大黄金准则（Level-Dressing Rules）

参照《棕色尘埃 2》My Room、Glupy Diner 与 Field 地图的布局规律：

1. **75% 靠墙锚定，保证中央 1–2 格净空**：
   - 大多数家具、立柱、窗帘、告示、杂物堆紧贴 `WallBase*` / `WallCenter` / `FloorCorner*` 摆放；
   - 走廊与房间中央保留清晰行走动线和无缝展开战斗场地的呼吸空间（绝不在主路中间塞碍眼的碎物件）。
2. **S + M + L 叙事微景群组（Vignette Clustering）**：
   - 严禁“全图等距撒胡椒面”。摆件永远按 **1 大（L）+ 1 中（M）+ 1–2 小/贴花（S）** 组成生活小场景：
     - 例（卧室）：`床 (L)` + `床头柜/台灯 (M)` + `地毯与散落抱枕/杂志 (S)`；
     - 例（公司）：`隔断+电脑桌 (L)` + `垃圾桶/文件筐 (M)` + `散乱报纸与墙上告示 (S)`；
     - 例（溶洞）：`大石头/钟乳柱 (L)` + `瓦砾堆 (M)` + `荧光苔藓贴花与浅水洼 (S)`。
3. **墙面三段式层次（顶挂 + 中景 + 踢脚）**：
   - `WallTopHang`：Disgaea 7 式墙顶下挂裙边 / 垂吊藤蔓贴花 / 管道或警示灯；
   - `WallCenter/Left/Right`：窗户窗帘（带来强烈方向光感）、贴墙告示/海报/白板；
   - `WallBaseLeft/Right`：落地家具、花盆、打印机、瓦砾堆，彻底消除“直挺挺一面光秃秃立方体墙”的廉价感。
4. **冷暖双色温局部光池**：
   - 每张地图设定 **1 个环境冷/中性基底光 + 1–2 处局部暖色/特色光点**（如卧室窗边斜射午后暖阳、公司日光灯冷白 vs 饮水机/电视暖光、实验室青绿培养皿光、溶洞幽蓝结晶冷光）。

---

## 四、六大故事空间模块化资产清单（每图 8–13 种，高跨图复用）

> **策略**：每张地图严格控制在 **5–15 种核心资产**（包含 3D 体积道具 + 2D 纸片/贴花），同时通过**跨层通用基础库（Shared Kit）**让单人开发总制作量减半！

### 0. 跨图通用基础资产库（Shared Core Kit — 8 种，按 Biome 换点彩贴图复用）
| 资产 ID | 名称 | 体量 | 挂载槽位 | 复用楼层 |
| :--- | :--- | :---: | :--- | :--- |
| `Prop_Pillar_Base` | **柱子**（方柱/圆柱/石柱变体） | L | `FloorCorner*` / 墙转角 | 1F, 2A, 2B, 3A |
| `Decal_FloorDirt` | **地板脏迹/磨损贴花**（3 张变体） | S | `FloorCenter` / `FloorEdge*` | 全 6 层 |
| `Decal_MossPatch` | **苔藓贴花**（地面/墙角双用） | S | `FloorCorner*` / `WallBase*` | 2A, 3A, 3B |
| `Decal_VineHang` | **藤蔓贴花**（墙顶下挂 + 爬墙） | S | `WallTopHang` / `WallCenter` | 2A, 3A, 3B |
| `Decal_WallNotice` | **贴墙上的告示 / 海报群**（2D 平面+薄框） | S | `WallCenter` / `WallLeft/Right` | 0F, 1F, 2B, 3B |
| `Decal_ScatteredPaper` | **散乱的报纸 / 文件纸堆** | S | `FloorCenter` / `FloorCorner*` | 0F, 1F, 2B |
| `Prop_TrashBin` | **垃圾桶**（室内塑料/办公铁桶变体） | M | `WallBase*` / `FloorCorner*` | 0F, 1F, 2B |
| `Prop_ClutterPile` | **杂物堆 / 纸箱堆**（按层换贴图：快递箱/档案箱/农具箱） | M | `WallBase*` / `FloorCorner*` | 0F, 1F, 2A, 2B, 3B |

---

### 1. `0F 羽啾的卧室`（初始安全屋 · 暖木与宅家直播日常）— 11 种专属/组合资产
- **地面方案**：暖色长条木地板（保结构木缝 + 午后斜窗阳光点彩）+ 中央针织圆/方地毯贴花 + 门廊入户小砖过渡。
- **资产清单**：
  1. `Bed_Chu2u`（**床**，L，`WallBase*`）— 羽啾的柔软单人床+青柠/浅白被褥
  2. `Desk_StreamerPC`（**电脑桌**，L，`WallBase*`）— 双屏直播桌+麦克风支架+电竞椅
  3. `Prop_RetroTV`（**电视**，M，`WallBase*`）— 卧室小电视柜/主机游戏角
  4. `Wall_WindowCurtain`（**窗户与窗帘**，L，`WallCenter`）— 带飘逸窗帘与斜射阳光光柱贴花
  5. `Decal_WallNotice`（**墙上海报与霓虹贴纸**，S，`WallLeft/Right`）— 直播日程表、宇宙猫贴纸
  6. `Prop_FlowerPot`（**窗边小花盆**，S，`WallBase*`）— 桌面/地面绿植盆栽
  7. `Prop_ClutterPile`（**周边快递杂物堆**，M，`FloorCorner*`）— 拆封纸箱与抱枕
  8. `Decal_ScatteredPaper`（**散乱台本/报纸杂志**，S，`FloorCenter`）— 地板零散杂志
  9. `Prop_TrashBin`（**卧室小垃圾桶**，S，`WallBase*`）— 桌旁带揉皱纸团
  10. `Decal_FloorRug`（**卧室地毯贴花**，L-Decal，`FloorCenter`）— 打破木地板单调感
  11. `Prop_StandingLamp`（**暖光落地灯**，M，`FloorCorner*`）— 局部暖色光池核心

---

### 2. `1F 公司大楼异常走廊`（出卧室即达 · 异常办公空间）— 12 种资产
- **地面方案**：S/M/L 大中小层次水磨石/哑光办公方块地毯（渐变噪声断缝）+ 走廊中线引导条 + 咖啡渍/磨损脏迹贴花。
- **资产清单**：
  1. `Prop_Pillar_Office`（**公司结构柱子**，L，`FloorCorner*`）— 带楼层号牌与青柠/警示灯带
  2. `Prop_OfficePartition`（**办公隔断屏风**，L，`FloorEdge*`）— 划分工位与走廊节奏
  3. `Desk_OfficePC`（**办公电脑桌**，L，`WallBase*`）— CRT/液晶显示器+键盘+工牌
  4. `Prop_PrinterCopier`（**大型打印机/复印机**，L，`WallBase*`）— 走廊茶水间标志性道具
  5. `Prop_LoungeTV`（**大厅壁挂/立式电视**，M，`WallCenter`/`WallBase*`）— 播放异常雪花电波画面
  6. `Wall_OfficeWindow`（**百叶窗与窗帘**，L，`WallCenter`）— 露出窗外异常高空/异色天空
  7. `Decal_WallNotice`（**公司公告栏与贴墙告示**，S，`WallCenter`/`WallLeft`）— 加班通知、空间异常警告单
  8. `Prop_TrashBin`（**办公垃圾桶**，S，`WallBase*`）— 打印机与工位旁
  9. `Prop_ClutterPile`（**档案箱杂物堆**，M，`FloorCorner*`）— 歪斜的文件箱堆叠
  10. `Decal_ScatteredPaper`（**散乱报纸与打印废纸**，S，`FloorCenter`/`FloorCorner*`）— 从打印机一路散落到过道
  11. `Prop_FlowerPot`（**公司大号龟背竹花盆**，M，`FloorCorner*`）— 电梯口/走廊转角绿色点缀
  12. `Decal_FloorDirt`（**地面脏迹/地毯磨损/咖啡渍贴花**，S，`FloorCenter`/`FloorEdge*`）

---

### 3. `2A 小松绿 · 植物园温室`（同期特色区 A · 阳光玻璃与繁茂植栽）— 10 种资产
- **地面方案**：无瓷砖大尺度湿润园艺泥土/苔藓地面 + 局部不规则**石板小径**混合 + 浅水洼与落叶贴花。
- **资产清单**：
  1. `Prop_Pillar_IronArch`（**铸铁温室立柱**，L，`FloorCorner*`）— 暗绿烤漆细柱支撑空间秩序
  2. `Wall_GlassWindow`（**温室格子大窗与半卷遮阳帘**，L，`WallCenter`）— 透入暖绿天光
  3. `Prop_FlowerPot_Cluster`（**陶土花盆群**，M，`WallBase*`）— 大小错落的赤陶盆栽
  4. `Prop_FlowerBasket`（**编织花篮/吊篮**，M，`WallTopHang`/`WallBase*`）— 垂坠开花植物
  5. `Prop_Bush_Lush`（**灌木丛**，L/M，`WallBase*`/`FloorCorner*`）— 柔和球团状低模+点彩叶片，紧贴墙脚与转角
  6. `Prop_GardenRock`（**园艺造景大石头**，L，`FloorCorner*`）— 搭配灌木与水池边构成微景
  7. `Prop_GardenBench`（**木条花架/长椅**，L，`WallBase*`）— 摆放小盆栽与浇水壶
  8. `Prop_ClutterPile_Garden`（**泥炭土袋与园艺杂物堆**，M，`WallBase*`）
  9. `Decal_MossPatch`（**多层苔藓贴花**，S，`FloorEdge*`/`FloorCorner*`）— 从墙脚爬向石板边缘
  10. `Decal_VineHang`（**垂挂藤蔓贴花**，S，`WallTopHang`/`WallCenter`）— 强化 Disgaea 7 式墙顶层次

---

### 4. `2B 小松绿 · 研究生实验室`（同期特色区 B · 清冷科研与培养槽）— 11 种资产
- **地面方案**：无接缝倾倒式环氧树脂地面（大尺度微妙冷灰光晕）+ 极细伸缩缝 + 实验台脚下污渍/警示贴花。
- **资产清单**：
  1. `Prop_LabBench`（**实验台**，L，`WallBase*`/`FloorEdge*`）— 黑色耐酸台面+试管架+显微镜+绿光培养瓶
  2. `Prop_LabPartition`（**玻璃/磨砂隔断**，L，`FloorEdge*`）— 划分洁净区与采样区
  3. `Prop_Pillar_LabPipe`（**实验柱子与外露管线**，L，`FloorCorner*`）
  4. `Desk_LabTerminal`（**数据记录电脑桌**，L，`WallBase*`）— 波形监视器+实验记录本
  5. `Prop_Printer_Lab`（**热敏数据打印机**，M，`WallBase*`）— 吐出长条实验纸带
  6. `Prop_SpecimenPot`（**植物样本培育缸/实验花盆**，M，`WallBase*`）— 呼应植物园主题的透明培养罩
  7. `Decal_WallNotice`（**实验安全规范/贴墙告示与白板**，S，`WallCenter`/`WallLeft`）— 手写公式与生物安全贴纸
  8. `Prop_ClutterPile_Lab`（**试剂箱与耗材杂物堆**，M，`FloorCorner*`）
  9. `Prop_TrashBin_Bio`（**脚踏分类垃圾桶**，S，`WallBase*`）
  10. `Decal_ScatteredPaper`（**散乱论文打印稿与实验数据表**，S，`FloorCenter`/`FloorCorner*`）
  11. `Decal_FloorDirt`（**试剂水渍/地面脏迹与黄黑警戒线贴花**，S，`FloorEdge*`/`FloorCenter`）

---

### 5. `3A 枝堇 · 幽蓝溶洞洞穴`（同期特色区 C · 延续暮蓝圣庭神秘感）— 9 种资产
- **地面方案**：无瓷砖大尺度水蚀层状石灰岩（蓝紫暗部+青白水脉点彩）+ 局部浅水洼贴花 + 岩壁底部水汽脏迹。
- **资产清单**：
  1. `Prop_CavePillar`（**天然钟乳石柱子**，L，`FloorCorner*`）— 顶部收窄、底部厚重扎根地面
  2. `Prop_Boulder_Large`（**大石头/溶洞巨岩**，L，`WallBase*`/`FloorCorner*`）— 2–3 个不规则斜面低模变体
  3. `Prop_RubblePile`（**瓦砾堆/崩落碎石堆**，M，`WallBase*`/`FloorCorner*`）— 衔接岩壁与平地的自然坡度
  4. `Prop_CrystalCluster`（**幽蓝紫晶簇**，M，`WallBase*`/`FloorCorner*`）— 局部冷青/淡紫自发光光池
  5. `Prop_CaveShrub`（**洞穴荧光小灌木/菌丛**，M，`WallBase*`）— 点缀岩石缝隙
  6. `Prop_ExpeditionClutter`（**遗留探险杂物堆**，M，`FloorCorner*`）— 破旧木箱、露营灯（叙事线索）
  7. `Decal_MossPatch_Cave`（**幽绿/靛蓝湿苔藓贴花**，S，`FloorEdge*`/`FloorCorner*`）
  8. `Decal_VineHang_Root`（**洞顶垂根与藤蔓贴花**，S，`WallTopHang`）
  9. `Decal_FloorDirt_Puddle`（**溶洞浅水洼与泥渍贴花**，S，`FloorCenter`/`FloorEdge*`）

---

### 6. `3B 枝堇 · 阴天野外村落`（同期特色区 D · 湿润冷灰天与乡野遗迹）— 11 种资产
- **地面方案**：无瓷砖大尺度潮湿压实泥土路 + 局部碎石铺路过渡 + 路缘野草/泥泞水洼贴花。
- **资产清单**：
  1. `Wall_VillageWindow`（**木格村屋窗户与褪色窗帘**，L，`WallCenter`）— 暖黄微弱室内灯光对比阴天冷灰
  2. `Prop_VillagePillar`（**斑驳木柱/石砌门柱**，L，`FloorCorner*`）
  3. `Prop_VillageFence`（**木栅栏/低矮石墙隔断**，L，`FloorEdge*`）— 替代部分冰冷高墙，透出远景阴云
  4. `Prop_Boulder_Mossy`（**长满青苔的路边大石头**，L，`FloorCorner*`）
  5. `Prop_RubblePile_Brick`（**老屋砖石瓦砾堆**，M，`WallBase*`）
  6. `Prop_Bush_Wild`（**野生灌木丛**，L/M，`WallBase*`/`FloorCorner*`）— 阴天偏冷橄榄绿+深青暗部
  7. `Prop_FlowerBasket_Porch`（**门廊花篮与木花盆**，M，`WallBase*`）— 局部暗红/淡紫野花提亮画面
  8. `Prop_ClutterPile_Village`（**柴火/旧木桶杂物堆**，M，`WallBase*`）
  9. `Decal_WallNotice_Village`（**村口布告栏与褪色贴墙告示**，S，`WallCenter`）
  10. `Decal_MossPatch` + `Decal_VineHang`（**老墙爬山虎藤蔓与墙角苔藓贴花**，S，`WallTopHang`/`FloorEdge*`）
  11. `Decal_FloorDirt_Mud`（**泥泞车辙与积水脏迹贴花**，S，`FloorCenter`/`FloorEdge*`）

---

## 五、`RawTripo` 静态原模二次复用规范（雕像 / 石像 / 手办 / 玩偶环境摆件）

每个角色与粉丝生产流程中归档在 `UnityProject/Assets/_Project/Art/Models/Characters/<CharName>/RawBaseline/Mesh_<CharName>_RawTripo.obj` 的 Tripo 原始一体静态低模，与引擎终版分件角色相比天然带有一种**「相近但比例/表情细节微妙不同」的雕塑手办味**，零额外建模成本即可二次复用为极富叙事感与彩蛋感的场景地编摆件：

### 1. 典型应用场景与换材质变体
| 摆件用途 | 材质 / 渲染方案（`Chu2u/PixelToonLit`） | 描边档位 `_InternalOutlineMask` | 典型摆放楼层 |
| :--- | :--- | :---: | :--- |
| **手办 / 黏土玩偶 / 桌面摆件** | 直接使用原 `Tex_<Char>_RawTripo.jpg`（缩放到 `0.25~0.45 m` 桌面体量，或 `1.0×` 落地人形立牌/等身手办） | **`0.00`**（Scene 档位） | `0F 卧室`、`1F 公司工位`、`安全楼层` |
| **迷宫石像 / 风化石雕** | 替换为低饱和冷灰/苔绿石材纯色贴图 + 轻微石纹点彩（`1.2~2.2 m` 落地雕像，可搭底座） | **`0.00`** | `2A 植物园`、`3A 幽蓝溶洞`、`3B 阴天村落` |
| **房间软偶 / 抱枕摆件** | 替换为柔和粉彩/针织面料色板（可略微压扁或斜靠墙角/床边） | **`0.00`** 或 **`0.25`** | `0F 卧室`、`休息室`、`自由区 POI` |
| **全息投影 / 水晶纪念像** | 替换为半透能量/水晶材质或 `LvdongSolidJelly` 菲涅尔材质 | **`0.25`** 或 **`0.50`** | `2B 实验室`、`数字空间`枢纽 |

### 2. 朝向与原点标准化铁律（避开 RawTripo 摆反 180° 坑！）
- **根因备忘**：Tripo Smart Mesh P2 直出的 `RawTripo.obj` 原文件在 OBJ 右手系下朝 `+X`（`KomatsuMidori` 例外为 `+Z`），导入 Unity 左手系后正面固定为 **`-X`**，高度归一化在 `1.00 m`。
- **封装标准（`PF_Prop_Statue_<Char>.prefab`）**：
  1. **不修改原始 `RawBaseline/*.obj`**（避免破坏各角色 `Tools/process_*_chibi.py` 的 `+X -> +Z` 旋转输入）；
  2. 所有用于地编的雕像/摆件 Prefab 必须在内部子节点**一次性固化 `localRotation = Quaternion.Euler(0f, +90f, 0f)`**（`KomatsuMidori` 为 `0°`），使 Prefab **根节点的 `+Z` 轴严格等于雕像正脸朝向**、**原点 `(0, 0, 0)` 严格位于脚底几何中心**，确保挂载至 `DungeonModuleSockets` 或未来自由区 POI 时 `0° / 90° / 180° / 270°` 朝向 100% 符合直觉；
  3. 静态场景雕像材质默认使用 **`_InternalOutlineMask = 0.00`**（普通场景道具档位，禁止误设为人形 `1.00`），保持静态摆件与可动主角在视觉层级上的清晰区隔。

---

## 六、分阶段落地路线（建议顺序）

1. **已完成 / 当前验收**：UI V2 斜切破框与区域框定 + `Zpix` 像素字体 + 《棕色尘埃 2》式战斗四角发光括号 + Zero-Bayer 点彩像素块管线。
2. **下一里程碑（垂直切片首图）**：优先做出 **`0F 羽啾的卧室` + `1F 公司大楼异常走廊`**（共用 60% 室内资产库！），在 Unity 中实装 S/M/L 破格地板 + 3 层贴花挂点 + 10 件核心低模点彩道具，作为整套地编系统的标杆样板。
3. **后续扩展**：用同一套挂点与点彩管线依次快速铺开 `2A 植物园` / `2B 实验室` / `3A 溶洞` / `3B 阴天村落`，并参照官方立绘与 `BREAK_URP` 高模迭代 3D 低模角色与宇宙猫。
