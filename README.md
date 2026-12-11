# Chu2uDungeon（羽啾的异常电波回廊）

<p align="center">
  <a href="https://hollowamechan.github.io/Chu2uDungeon/">
    <img src="https://img.shields.io/badge/%F0%9F%8E%AE_%E7%BD%91%E9%A1%B5%E5%9C%A8%E7%BA%BF%E8%AF%95%E7%8E%A9-Play_in_Browser-7CE875?style=for-the-badge" alt="网页在线试玩" />
  </a>
  &nbsp;
  <a href="https://hollowamechan.github.io/Chu2uDungeon/lab/">
    <img src="https://img.shields.io/badge/%F0%9F%A7%AA_Pixel_Lab_%E8%AF%95%E9%AA%8C%E5%9C%BA-Character_%26_Sandbox_Lab-7CC4F8?style=for-the-badge" alt="Pixel Lab 试验场" />
  </a>
</p>

<p align="center">
  <strong>▶ <a href="https://hollowamechan.github.io/Chu2uDungeon/">点击打开主线迷宫网页版（免下载 · WebGL）</a></strong>
  &nbsp;｜&nbsp;
  <strong>🧪 <a href="https://hollowamechan.github.io/Chu2uDungeon/lab/">点击直接进入 Pixel Lab 角色/粉丝试验场与自由区</a></strong>
</p>

> **非商用同人声明**：本项目为 VirtuaReal 28 期生 **羽啾（Chu2u）** 主角的**非官方、完全免费粉丝同人 DRPG**，仅用于学习与同好交流，不包含任何提取自官方的立绘、Live2D、模型或音频资源。

---

## 游戏特色（第一层垂直切片 v0.4）

- **固定世界原点像素化 3D 俯视箱庭**：原生 Unity `6000.3.15f1` URP + 自研 WebGL2 兼容着色器（`Chu2u_PixelToonLit` / `Chu2u_CosmicJelly` / `Chu2u_GradientSky`），像素网格锁死世界原点零闪烁，高分辨率中文 UI 与低分 3D 视窗完全分离。
- **三态定向视野与自动南墙低切**：仅面朝方向扇形内（墙体严格阻挡视线、电波裂隙可穿透视距）全彩显示地形与全部物体；背对后的已探索区域自动褪为无信息灰墙与地板，隐藏所有道具、宝箱与怪物。
- **《世界树迷宫》手绘 + 有限自动地图**：右侧高清地图板默认自动绘制「脚底单格地板 + 紧贴实墙」，绝不自动标注远方裂隙对面的宝箱；支持 4 色笔刷、对称白墙线、8 类图钉、自定义备注、交互自动刷新图钉与 64 步撤销/重做。
- **鲁弗兰式雷达刷怪 + 巡逻巨型 FOE**：经典三档遇敌雷达满载后在附近 `2~4` 格刷新可见的游荡宇宙猫小队（绝不脸上强切），可配合 `Space` 原地待机卡位避开或迎战；北部回廊另有巨型 `2.15×` 红色宇宙猫 FOE 按回合巡逻。
- **全画幅斜向 3/4 实景景深战斗**：遇敌后镜头平滑俯冲至 3/4 斜向透视视角并保留周边真实迷宫墙壁与裂隙水池；我方 **4 前排 + 4 后排 + 4 隐藏支援位**（阵型加成 + 支援技能 + 同步获经验）对抗敌方 **6×2 活跃格 + 6×2 虚化连战预显波**（清空第 1 波后无缝滑入实体化，零黑屏硬切）。

## 键位操作

- **迷宫探索**：`WASD / 方向键` 转向并走 1 格 · `Shift + WASD` 锁定朝向平移/后撤 · `Q / E` 原地左/右转 90°（0 回合）· `Space / R` 原地待机 1 回合 · `F / Enter` 交互 · `1~4` 切换像素画布档位 · `B` / `Shift+B` 快速测试两波连战 / FOE 战
- **右侧地图画板**：左键涂色/画墙/放图钉/选格备注 · 右键擦除（网页版已自动屏蔽浏览器右键菜单）
- **全画幅战斗**：`1~5` 选技 · `WASD` 切换敌方目标格 · `Space / Enter` 确认释放 · `G` 防御蓄力 · `Esc` 撤退 · 点击顶部日志条展开/收起战斗历史
- **Pixel Lab 试验场（支持手机竖屏/横屏触控）**：桌面端保持完整键鼠与右侧面板（右上角支持一键收起）；手机端自动去黑边锁定 `53 px/m` 像素密度，默认收起复杂面板仅留顶部切区与底部拇指快捷栏——总览/粉丝/场景单指平移、演播台单指滑转视角、自由区点选/拖拽角色，全区支持双指捏合缩放、双指扭转旋转与双指轻点归中。

## 网页版一键发布流程

1. 构建主线迷宫：在 Unity 菜单点击 **`Chu2uDungeon > M4 > Build WebGL Player`**（输出至 `Builds/WebGL`）；
   构建 Lab 试验场：在 Unity 菜单点击 **`Chu2u > Pixel World > Build lab WebGL`**（输出至 `Builds/PixelLabWebGL`）。
2. 在仓库根目录执行：
   ```powershell
   # 仅更新 /lab/ 试验场（自动保留远端主线迷宫）
   .\Tools\publish_webgl_pages.ps1 -Target Lab

   # 或同时发布主线迷宫 (/) 与试验场 (/lab/)
   .\Tools\publish_webgl_pages.ps1 -Target All
   ```
   脚本会自动推送至独立的 `gh-pages` 分支（保持 `main` 纯净源代码），触发 GitHub Pages 自动部署至：
   - 主线迷宫：`https://hollowamechan.github.io/Chu2uDungeon/`
   - Lab 试验场：`https://hollowamechan.github.io/Chu2uDungeon/lab/`

## 工程结构

- `UnityProject/Assets/_Project/Scripts/`：纯 C# 领域层（`Core`, `Dungeon`, `MapDrawing`, `Battle`）与表现/UI 层严格解耦，含完整 EditMode 单元测试（`Tests/EditMode`）。
- `UnityProject/Assets/WebGLTemplates/Chu2uPlay/`：暗色 16:9 网页版即点即玩外壳模板（已屏蔽右键菜单以兼容手绘地图右键擦除）。
- `Tools/BlenderAddon/chu2u_dungeon_tools/`：配套 Blender 色板 UV 映射与比例参考插件（与 `Palette_Master.png` 1:1 同步）。
- `Docs/GDD.md` & `Docs/ART_PIPELINE.md`：游戏设计文档与 3D/像素管线规范。
