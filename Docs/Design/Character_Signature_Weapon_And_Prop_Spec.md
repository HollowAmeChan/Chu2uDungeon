# Chu2uDungeon 角色专属武器与手持道具规划规范（v1.3 · 正式定稿 + 专武待机展示列）

> **状态**：**Phase 1（5 把正式专武低模 + 动态物理布条/纸垂/红缎带）+ Phase 2（`CharacterWeaponCatalog` 数据驱动、皮肤独立专武、新增 `20 专武待机 WeaponShowcase` 动画与 Lab Zone 1 第 7 列专武展示位、战斗演出联动）已全部正式落地验收**；Phase 3（专属技能粒子/音效扩展）已预留完整接口契约。  
> **核心铁律**：**并非所有角色都必须硬塞专武**！暂未确定专属武器的角色（如羽啾本体及外星人外套形态）默认干净回退至原有通用占位手杖 `PlaceholderWand`（`Mesh_Prop_StarWand.asset`）；且 `Victory` 高兴动作一律不持械，专武统一在 **专武待机（`WeaponShowcase` / Lab 第 7 列）** 与 **战斗动作（`BattleIdle / AttackMelee / SkillCast / Guard`）** 中展示。

---

## 一、全角色正式专武定稿表（1:1 对照官方设定与主创定案）

| 角色 / 形态 | 主手武器（`HandRSocket`） | 对应 Prefab / Mesh | 低模像素体量与配色要点（`53 px/m` 抗吞线） | 演出与技能联动 |
| :--- | :--- | :--- | :--- | :--- |
| **羽啾 `Chu2u`（含 `Chu2uAlien` 外星人外套）** | **暂未定专武（沿用原占位棍 `PlaceholderWand`）** | `Mesh_Prop_StarWand.asset` | 暂不捏造专武，待后续确定正式设定后一键热替换 | 通用星光挥击 |
| **小松绿 `KomatsuMidori`** | **白绿雏菊园艺花洒 `WateringCan`** | `PF_Weapon_WateringCan.prefab` | 对照 [Ref_Komatsu_WateringCan.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/References/02_Viridis_小松绿/Ref_Komatsu_WateringCan.png)：乳白圆鼓壶身 + 淡绿底边 + 粉蓝侧花 + 嫩绿藤蔓握柄（天蓝蝴蝶结）+ 长壶嘴 + **白瓣黄芯雏菊花洒喷头** | 嫩绿水光挥击、植物园治疗/滋养施法 |
| **枝堇 `Sumire`** | **紫藤魔法书 `WisteriaGrimoire`** | `PF_Weapon_WisteriaGrimoire.prefab` | 对照 [Ref_Sumire_Grimoire.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/References/03_Sumire_枝堇/Ref_Sumire_Grimoire.png) 像素提亮精简版：提亮为清晰可读的**哥特深梅紫硬壳（`(96,78,134)`，告别发黑）** + 去除过小杂碎徽章 + 银白书脊/页框 + 乳白内页 + 竖向紫藤束带与简洁银紫菱形魔纹 | 紫藤魔法斩击、暗夜召唤/咒法施法 |
| **丢丢不丢丢 `Diudiu`（SP隐藏）** | **巨大铁饭勺 `GiantSteelSpoon`** | `PF_Weapon_GiantSteelSpoon.prefab` | 料理鼠王 Ratatouille Meme 质感：简洁利落的**巨型亮银不锈钢铁饭勺**（亮银金属勺面 + 银灰背壳 + 冷钢凹陷勺窝 + 光滑圆尾金属柄），零冗余装饰、喜剧辨识度拉满 | 亮银重击挥拍（`sfx_spoon_bonk`） |
| **不响嚯啦 `Buxianghuola`（本体 · 巫女女仆装，SP隐藏）** | **加长版巫女大御币 `GreatGohei`** ⭐ | `PF_Weapon_GreatGohei.prefab` | **加长至 `0.98 m` 高挑黑漆金头礼杖**（横杆高悬 `y = +0.765 m`，彻底越过宽袖与长发绝不遮挡！）+ **3 组独立 2 段 `PixelSpringBone` 动态链**：左右双大串阶梯白纸垂（`GoheiShideL/R`）+ **顶部赤红水引结垂挂双股绯红丝绸飘带（`GoheiRibbon`）** | 专武待机与祓禊挥舞时白纸垂与红缎带同步 12 FPS 灵动翻飞 |
| **不响嚯啦 `BuxianghuolaSwimsuit`（泳装/夏日版，SP隐藏）** | **三层金铃神乐铃 `KaguraSuzu`（柔和五色丝绸带）** ⭐ | `PF_Weapon_KaguraSuzu.prefab` | 对照 [Ref_KaguraSuzu_Official.png](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/References/SP角色—不响嚯啦/Ref_KaguraSuzu_Official.png) 与 [Ref_KaguraSuzu_FiveRibbons.jpg](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/References/SP角色—不响嚯啦/Ref_KaguraSuzu_FiveRibbons.jpg)：漆黑握柄 + 宽金盘 + 12 铃三层金铃塔（下5/中4/顶3）+ **金白织锦方扣** + **柔和通透五色神乐长绸带（堇紫 → 素白 → 绯樱红 → 淡金鹅黄 → 碧翠薄荷青）**，双簇 3 段 `PixelSpringBone`（`_Cull = 0`，`12 FPS`，零穿地板） | 专武待机、摇铃祝祷与普攻甩出清透柔美五色丝绸弧线，预留 `sfx_kagura_bell` |

---

## 二、专武待机动画与 Lab 展示规范（v1.3 新增）

1. **专属动作 `20 专武待机 (ChibiAnimId.WeaponShowcase / ChibiRigPose.WeaponShowcase)`**：
   - 沉稳自信的微斜持械待机姿态（躯干微侧 `-14°`，右手稳稳斜前托举专武并附带 12 FPS 轻微呼吸律动），确保所有专武在 `34°` 斜俯视角下剪影完整、无遮挡，且大御币双纸垂/红缎带与神乐铃五色丝绸带在待机微风中持续自然轻摆；
   - `Victory` 动作一律设 `showDuringVictory = false`，保持纯正空手欢呼，不再拿专武乱晃。
2. **`PixelStabilityLab` Zone 1 独立第 7 列（`06_<Char>_WeaponShowcase`，`x = +5.25 m`）**：
   - 全角色每一排均增设 `06_*_WeaponShowcase` 槽位（`00 RawTripo / 01 Idle / 02 Walk / 03 Happy / 04 Back / 05 Turntable16D / 06 WeaponShowcase`），打开 Lab 即可一列纵览全队 7 个角色/形态的专武持械体态；
   - Zone 4 演播台同步开放 `20 专武 Weapon` 动作按钮。

---

## 三、技术架构与资产清单

- **工具与构建器**：[Tools/build_signature_weapons.py](file:///d:/Unity_ProjectGame/Chu2uDungeon/Tools/build_signature_weapons.py) → `Assets/_Project/Art/Models/Weapons/` → [Chu2uSignatureWeaponsBuilder.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Editor/Chu2uSignatureWeaponsBuilder.cs) → `M_Weapons_Palette.mat`（共享 16 色双面 `_Cull = 0`）+ `Assets/_Project/Prefabs/Weapons/PF_Weapon_*.prefab` + `Assets/_Project/Data/Weapons/CharacterWeaponCatalog_Default.asset`。
- **运行时与战斗联动**：[CharacterWeaponCatalog.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/Weapons/CharacterWeaponCatalog.cs)、[ChibiArticulatedRig.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/ChibiArticulatedRig.cs)（`EquipWeapon` 热切换 + MPB 武器刀光染色）、[BattleStagePresenter.cs](file:///d:/Unity_ProjectGame/Chu2uDungeon/UnityProject/Assets/_Project/Scripts/Presentation/BattleStagePresenter.cs)（战斗行为联动 12 FPS 持械动作）。
- **Phase 3 预留**：基于 `WeaponDefinition.sfxTag` 与 `castAccentColor` 后续接入各专武专属技能粒子（水珠/魔纹/飘落纸垂/金色铃音波纹）与音效。
