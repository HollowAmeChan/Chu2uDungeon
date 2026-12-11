# Chu2uDungeon 角色专属武器、防御力场与软体物理规范（v1.6 · 全队 10 把专武 + 悬浮宝石实战版）

> **状态**：**Phase 1 + Phase 2 已扩展至全队 10 把正式专武**（新增灰泽满大喇叭 `Megaphone`、十六萤太刀 `IzayoiKatana` + 背挂刀鞘/和伞、弥月原石星晶 `PrimogemCrystal` 急跟随悬浮宝石、莉蔻简化版外星手枪 `LikoAlienPistol`；克罗雅/久远澪/小澪暂无专武回退 `PlaceholderWand`）；Phase 3（专属技能粒子/音效扩展）已预留完整接口契约。  
> **核心铁律**：
> 1. **并非所有角色都必须硬塞专武**：未来暂未确定专属武器的新角色默认干净回退至通用占位手杖 `PlaceholderWand`（`Mesh_Prop_StarWand.asset`）。
> 2. **防御绝不挂实体左手盾牌**：`Guard` 统一采用**双手交叉护身 + 前方半透六边形数字力场护盾（`Chu2u/PixelGuardBarrierVfx`）**，避免实体副手盾与大袖、双马尾、裙摆叠挤显脏；`HandLSocket` 默认留空（仅保留可选双持挂点）。
> 3. **展示动作与庆祝动作分离**：`Victory` 高兴动作一律不持械（`showDuringVictory = false`），专武统一在 **专武待机（`WeaponShowcase` / Lab Zone 1 第 7 列）** 与 **战斗动作（`BattleIdle / AttackMelee / SkillCast`）** 中展示。

---

## 一、全角色正式专武定稿表（1:1 对照官方设定与主创定案）

| 角色 / 形态 | 主手专武（`HandRSocket`） | 副手（`HandLSocket`） | 对应 Prefab / Mesh | 低模像素体量、材质与物理要点（`53 px/m` 抗吞线） | 演出与技能联动 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **羽啾 `Chu2u`（含 `Chu2uAlien` 外星人外套）** | **大宇宙猫无重力抱枕 `CosmicCatPillow`** ⭐ | 空（防御用前方力场护盾） | `PF_Weapon_CosmicCatPillow.prefab` | 对照 `Ref_Chu2u_CosmicCatPillow.png`：**光滑解析法线软枕（消除枕面 `InnerCrease` 竖线）** + 专用 `128×128` 点滤印花 `Tex_Weapon_CosmicCatPillow.png`（斜椭圆 `\  /` 淡绿外星猫眼、`ω` 猫嘴、发光星点、底部 `/` 斜环土星、背面星空）+ 单件顺滑三角猫耳 + 双嫩绿球头触角；5 段球窝无缝嵌套 + **4 组 `gravity=0` 无重力 3D 飘浮 `PixelSpringBone`（充棉挺括刚度 `0.50~0.52`、单段限角 `11~12°`）** + `PixelZeroGPlushMotion`（12 FPS 轻漂与 `±7%` 充棉挤伸）；外斜持握避让眼镜与外星人大袖 | 专武待机失重轻漂、移动克制软弯、普攻嫩绿挥枕拍击（`sfx_pillow_poof`） |
| **小松绿 `KomatsuMidori`** | **白绿雏菊园艺花洒 `WateringCan`** | 空 | `PF_Weapon_WateringCan.prefab` | 对照 `Ref_Komatsu_WateringCan.png`：乳白圆鼓壶身 + 淡绿底边 + 粉蓝侧花 + 嫩绿藤蔓握柄（天蓝蝴蝶结）+ 长壶嘴 + **白瓣黄芯雏菊花洒喷头** | 嫩绿水光挥击、植物园治疗/滋养施法（`sfx_watering_splash`） |
| **枝堇 `Sumire`** | **紫藤魔法书 `WisteriaGrimoire`** | 空 | `PF_Weapon_WisteriaGrimoire.prefab` | 对照 `Ref_Sumire_Grimoire.png` 像素提亮精简版：提亮为清晰可读的**哥特深梅紫硬壳（`(96,78,134)`，告别发黑）** + 去除过小杂碎徽章 + 银白书脊/页框 + 乳白内页 + 竖向紫藤束带与简洁银紫菱形魔纹 | 紫藤魔法斩击、暗夜召唤/咒法施法（`sfx_grimoire_cast`） |
| **丢丢不丢丢 `Diudiu`（SP隐藏）** | **巨大铁饭勺 `GiantSteelSpoon`** | 空 | `PF_Weapon_GiantSteelSpoon.prefab` | 料理鼠王 Ratatouille Meme 质感：简洁利落的**巨型亮银不锈钢铁饭勺**（亮银金属勺面 + 银灰背壳 + 冷钢凹陷勺窝 + 光滑圆尾金属柄），零冗余装饰、喜剧辨识度拉满 | 亮银重击挥拍（`sfx_spoon_bonk`） |
| **不响嚯啦 `Buxianghuola`（本体 · 巫女女仆装，SP隐藏）** | **加长版巫女大御币 `GreatGohei`** ⭐ | 空 | `PF_Weapon_GreatGohei.prefab` | **加长至 `0.98 m` 高挑黑漆金头礼杖**（横杆高悬 `y = +0.765 m`，彻底越过宽袖与长发绝不遮挡）+ **3 组独立 2 段 `PixelSpringBone` 动态链**：左右双大串阶梯白纸垂（`GoheiShideL/R`）+ **顶部赤红水引结垂挂双股绯红丝绸飘带（`GoheiRibbon`）** | 专武待机与祓禊挥舞时白纸垂与红缎带同步 12 FPS 灵动翻飞（`sfx_gohei_sweep`） |
| **不响嚯啦 `BuxianghuolaSwimsuit`（泳装/夏日版，SP隐藏）** | **三层金铃神乐铃 `KaguraSuzu`（柔和五色丝绸带）** ⭐ | 空 | `PF_Weapon_KaguraSuzu.prefab` | 对照 `Ref_KaguraSuzu_Official.png` 与 `Ref_KaguraSuzu_FiveRibbons.jpg`：漆黑握柄 + 宽金盘 + 12 铃三层金铃塔（下5/中4/顶3）+ **金白织锦方扣** + **柔和通透五色神乐长绸带（堇紫 → 素白 → 绯樱红 → 淡金鹅黄 → 碧翠薄荷青）**，双簇 3 段 `PixelSpringBone`（`_Cull = 0`，`12 FPS`，零穿地板） | 专武待机、摇铃祝祷与普攻甩出清透柔美五色丝绸弧线（`sfx_kagura_bell`） |
| **灰泽满 `HazelSchool`（原设）& `Hazel`（海军风纪）** | **风纪扩音大喇叭 `Megaphone`** | 空 | `PF_Weapon_Megaphone.prefab` | 白/海军蓝厚实扩音筒（避让宽翻袖与脸部）+ 白色子弹头高音芯 + 金色装饰圈 + 红色风纪警示环/扳机，省略易成 1px 噪点的细腕绳；两套服装共用大喇叭（记录夹不适合战斗） | 声波震慑与风纪指挥挥击 |
| **十六萤 `Izayoi`** | **茶屋太刀 `IzayoiKatana`** ⭐（+ `BackWeaponSocket` 黑金太刀鞘 & 固定和伞） | 空 | `PF_Weapon_IzayoiKatana.prefab` / `PF_Weapon_IzayoiBackSaya.prefab` / `PF_Weapon_IzayoiBackWagasa.prefab` | 针对 `53 px/m` 显著加宽加厚的微弯银白刀身 + 古金圆锷 + 红黑菱格柄卷，按 `34°` 俯视相机矩阵反算持握偏角确保正/3/4/背全视角亮出宽银刀面；拔刀时背鞘自动隐藏刀柄留空鞘；背挂刀鞘/和伞放大至 `~1.33×` 并允许与超大立体浣熊尾自然轻穿 | 拔刀收鞘联动 + 居合弧光斩击 |
| **弥月 `Mizuki`** | **原石星晶 `PrimogemCrystal`** ⭐ | 空 | `PF_Weapon_PrimogemCrystal.prefab` | `112 tris` 凹四芒星四象限虹彩切面宝石（珍珠白/樱粉紫/冰薄荷青/星穹蓝）+ 双环绕菱形晶粒；**`_InternalOutlineMask = 0.25` 柔彩轮廓零黑线割面** + **`PixelFloatingGemMotion` 12 FPS 高响应急跟随悬浮**（`stiffness=24, damping=0.78`）+ 俯视 `34°` 朝向解耦微仰 `-26°` | 急跟随手部轨迹悬浮轻摆 + 晶粒环绕施法 |
| **莉蔻 `Liko`** | **简化版外星手枪 `LikoAlienPistol`** | 空 | `PF_Weapon_LikoAlienPistol.prefab` | 大幅简化（砍除碎小兔子吊坠与细挂链），保留 4 大强辨识主块面：白黑方枪管 + 黑八棱螺纹颈 + 鲜橙握把与弧形能量管 + 下挂发光珊瑚橙红胡萝卜汁弹匣罐 | 科幻射线点射与胡萝卜能量波 |
| **克罗雅 `Kloa` / 久远澪 `KuonRei` / 小澪 `XiaoRei`** | 暂回退 `PlaceholderWand` | 空 | 通用占位棍 | 未定案专武不硬造，后续定案再热接入 `CharacterWeaponCatalog` | 默认占位挥击 |

---

## 二、防御表现与专武展示规范

1. **防御动作 `10 Guard`：双手护身 + 前方半透力场护盾（取代实体左盾）**
   - **角色姿态**：空手双手交叉抬于胸前微蹲护身（`propR: false, propL: false`），彻底消除实体盾牌与大袖、长发、双马尾叠挤造成的像素观感杂乱。
   - **力场护盾 VFX**：挂载在 `rigRoot/GuardBarrierSocket` 的前向弧面网格 `Mesh_Vfx_GuardBarrier.asset`（`±40°` 弧宽约 `0.88 m`，高 `0.90 m`，轻凸弧面悬于双臂前方 `z ≈ +0.50 m`），由 WebGL2 原生程序化像素 Shader [Chu2u_PixelGuardBarrierVfx.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelGuardBarrierVfx.shader) 驱动：
     - 严格对齐 `12 FPS` `_AnimTick` 拍点与 `42×44` 像素网格量化；
     - 内部高透（`_FillAlpha = 0.28`）清晰透出后方护身小人，外缘八角/六边能量框（`_RimAlpha = 0.84`）+ 上浮蜂巢六边形网格 + 斜向能量扫光，高度契合「数字空间」世界观。
   - Lab Zone 4 演播台的对应调试按钮同步升级为「**力场护盾**」常亮开关。
2. **专属动作 `20 专武待机（ChibiAnimId.WeaponShowcase）` 与 Lab 第 7 列**
   - `Victory` 一律空手欢呼；专武待机提供独立沉稳微斜持械姿态，在 `PixelStabilityLab` Zone 1 全 7 排角色均设有 `06_<Char>_WeaponShowcase`（`x = +5.25 m`）专列一眼纵览。

---

## 三、设计规范与工程实战经验沉淀（Lessons Learned）

以下是在 6 把专武、无重力抱枕与防御力场迭代中实测验证并固化的**关键避坑与黄金经验**，后续新增角色/武器/特效务必直接复用：

### 1. `53 px/m` 像素渲染下的造型与法线分化铁律
- **刚性/金属/木器道具（花洒、铁饭勺、大御币、神乐铃、魔导书）**：
  - 采用硬面分块低模 + 共享 16 色双面调色板（`M_Weapons_Palette.mat`，`_Cull = 0`）；结构厚度必须抗吞线（握柄/铃体直径 `≥ 0.025~0.055 m`、丝带宽度 `≥ 0.045 m`）。
  - **坚决删减极小装饰细节**：如枝堇魔导书上的迷你小粉螈挂饰，在 `53 px/m` 下只占 2~3 像素极易糊成脏点；同时深色硬壳不能压成纯黑，必须提亮到带色相的中暗调（如 `(96, 78, 134)` 哥特深梅紫）才能在 4 阶 Toon 与深墨描边下分清明暗结构。
- **软体/布艺曲面道具（大宇宙猫抱枕等）**：
  - **严禁在布艺印花正面用硬棱面法线或凸起几何做图案**！否则 `InnerCrease` 屏幕法向描边会在圆筒表面切出密集黑色竖条。
  - **正解**：采用**连续解析光滑法线（`SmoothUVMesh`）+ 专用点滤 `128×128` 印花贴图 + 暖亮阴影色（如 `(0.82, 0.87, 0.80)`）**，既保留干净的外轮廓描边，又让枕面印花丝滑清晰。
  - **耳/角类小突起必须单件顺滑放样**：用两颗椭球硬拼猫耳会产生多余双鼓包；改用单件 6 环渐变放样软三角锥即可呈现干净可爱的抱枕猫耳。

### 2. 无重力软体与多段 `PixelSpringBone` 调参黄金区间
- **失重感（Zero-G）不是"越软越好"**：
  - **反面教训**：2 段抱枕若套用丝带级的超低刚度（`stiffness = 0.21, maxCone = 26°, breeze = 0.75`），上下各叠两段会弯出 `~45°` 的"湿面条/香蕉"形变，失去抱枕充棉感。
  - **充棉抱枕黄金参数**：保持 **`gravity = 0` + `zeroGravityFloat = true`**（双轴正交异步谐波营造真正 3D 失重漂浮，而非机械左右钟摆），同时提高枕身刚度与收敛限角：
    - 枕身 2 段链：`stiffness = 0.50~0.52`, `drag = 0.34`, `maxConeDeg = 11~12°`, `tipScale = 0.70~0.72`, `breezeAmplitude = 0.28~0.30`
    - 顶部小触角：`stiffness = 0.40~0.42`, `drag = 0.24`, `maxConeDeg = 18°`, `breezeAmplitude = 0.45~0.48`
    - 棉花糖挤伸（`PixelZeroGPlushMotion`）：悬浮 `hoverAmpY = 0.024 m`, 微倾 `4°`, 挤伸上限 `±7%`（待机 `±1.8%`），**且严禁缩放任何弹簧父骨骼，只作用于视觉叶网格节点**，彻底避免层级斜切（Shear），全部严格锁步 `12 FPS`。
- **长道具地面碰撞防"90° L 折弯"教训**：
  - 大型长抱枕/长杖待机时底部离地较近；若 `colliderTipRadius` 设得过大（如 `0.105 m`），`PixelSpringBone` 的地面平面推斥会在静止待机时强行把枕底顶成一个生硬的 `90° L` 形折角。
  - **正解**：持握高度留出待机离地余量，并将软枕底部碰撞半径设为可压缩软半径（`~0.052 m`），只在蹲伏/倒地/低挥时温柔贴地托住。
- **动态飘带/纸垂分层与重叠防裂**：
  - 丝绸带（神乐铃 5 色带）分成前后两簇错相 3 段链（`SuzuRibbonA` 紫/红/青 + `SuzuRibbonB` 白/金），段间纵向重叠 `4~5 cm`、`_Cull = 0` 双面渲染；高饱和原色五色带易土气，采用**淡雅宝石/仙气粉彩（紫晶/素白/珊瑚红/淡柠檬金/碧翠薄荷）**观感大幅提升。
  - 抱枕 5 段主体采用球窝内缩重叠（`4.5~5.2 cm`）+ 连续世界 `Y` 映射统一 `V` 坐标，弯折时既零裂缝又无贴图断层。

### 3. 遮挡避让与视觉清爽准则
- **宽袖/长发角色配长杖（不响嚯啦大御币）**：横杆高度必须抬至 `y ≥ 0.76 m`（全长 `0.98 m`）才能完整越过和服宽袖与长发，清晰展示双纸垂与红缎带。
- **超大抱枕避让眼镜正脸（羽啾双形态）**：持握点适当外移并外倾（`localPositionOffset = (0.145, 0.135, 0.035)`, `localEulerOffset = (-24, 16, -20)`），在 `34°` 斜俯视角下与角色脸部并排展示、互不遮挡，且完美避开 `Chu2uAlien` 的大号外星人袖筒。
- **实体副手盾 → 半透前向力场**：任何会常驻或高频遮挡躯干轮廓的通用防御道具，优先用**高透程序化数字 VFX（前向力场护盾）**代替实体挂件，既统一世界观又大幅提升全员不同服装的兼容性。

### 4. 悬浮宝石、薄刀刃与科幻枪械的 `53 px/m` 实战进阶法则（v1.6 新增）
- **悬浮宝石 / 浮游炮类专武黄金架构（`PixelFloatingGemMotion`，`Mizuki` 实机定案）**：
  - 精巧多面体宝石严禁刚性绑死在剧烈旋转的 `ArmR` 骨骼上（极易在斜俯视角下翻成扁薄侧片或穿进大袖子），也严禁使用 `1.00` 强深墨内描边（会把漂亮宝石切面割成碎黑块）；
  - **正解**：材质使用 **`_InternalOutlineMask = 0.25`**（柔彩通透外轮廓、零内部黑线）+ 挂载 **`PixelFloatingGemMotion`**，在世界空间以**高响应急跟随弹簧**（`followStiffness = 24f`, `followDamping = 0.78f`, `maxDriftRadius = 0.25f`, 含地面防穿与瞬移保护）紧跟 `HandRSocket` 外侧偏移，同时**解除骨骼翻滚并自动面向俯视像素相机微仰 `-26°`**，全角度（正/侧/背/普攻/施法）始终呈现最美立体切面！
- **刀剑类薄武器俯视显宽与矩阵解算握角（`Izayoi`）**：
  - `53 px/m` 下常规细薄刀刃会被 4 邻域内描边吞成黑细线；刀身必须加厚至 `≥ 2.2~2.6 cm`、刃宽 `≥ 6.5~7.5 cm`，并根据 `34°` 俯视相机角度通过手臂旋转矩阵反算 `localEulerOffset`，确保正面与 3/4 视角都不出现“刀尖正指镜头透视缩短成一点”的尴尬；
- **科幻枪械类武器狠心做减法（`Liko`）**：
  - 立绘中的手枪常带有迷你挂坠、细链条、细仪表等小物件；进 `53 px/m` 时坚决全部删去，只保留 **3~4 个大剪影色块**（方枪管 + 螺纹环 + 鲜色握把弧管 + 标志性能量罐）辨识度反而提升数倍；
- **背挂武器与超大尾巴的穿模取舍铁律（`Izayoi`）**：
  - 当背挂刀鞘/和伞与角色超大蓬松尾巴空间冲突时，**永远优先保证尾巴长在后腰正中解剖位**，允许背挂武器与尾巴自然轻穿，绝不为了避让背挂武器而把尾巴挪到诡异侧位！背挂件本身在 `53 px/m` 下需放大 `~1.3×` 才够醒目。

---

## 四、技术架构与资产清单

- **工具与构建器**：[Tools/build_signature_weapons.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/build_signature_weapons.py) → `Assets/_Project/Art/Models/Weapons/` → [Chu2uSignatureWeaponsBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/Chu2uSignatureWeaponsBuilder.cs) → `M_Weapons_Palette.mat` + `M_Weapon_CosmicCatPillow.mat` + `Assets/_Project/Prefabs/Weapons/PF_Weapon_*.prefab` + `Assets/_Project/Data/Weapons/CharacterWeaponCatalog_Default.asset`。
- **物理与力场 VFX**：[PixelSpringBone.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelSpringBone.cs)（`zeroGravityFloat`）、[PixelZeroGPlushMotion.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/PixelWorld/PixelZeroGPlushMotion.cs)、[Chu2u_PixelGuardBarrierVfx.shader](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Art/Shaders/Chu2u_PixelGuardBarrierVfx.shader)、`Mesh_Vfx_GuardBarrier.asset`、`M_Chu2u_VfxGuardBarrier.mat`。
- **运行时与战斗联动**：[CharacterWeaponCatalog.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/Weapons/CharacterWeaponCatalog.cs)、[ChibiArticulatedRig.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/ChibiArticulatedRig.cs)（`EquipWeapon` 热切换 + 刀光染色 + `GuardBarrierPlayer` 驱动）、[BattleStagePresenter.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/BattleStagePresenter.cs)。
- **Phase 3 预留**：基于 `WeaponDefinition.sfxTag` 与 `castAccentColor` 后续接入各专武专属技能粒子（水珠/魔纹/飘落纸垂/金色铃音波纹/失重星点）与音效。
