# Chu2uDungeon Blender 插件 (`chu2u_dungeon_tools`)

为配合本项目 Low-Poly 共享色板 UV 与 2m 网格 DRPG 规范定制的轻量 Blender 插件（独立页签 `Chu2u`，与 `hotools` 无冲突）。

## 安装方式
1. 将 `chu2u_dungeon_tools` 目录打包为 `.zip`，或在 Blender 中通过 `Edit > Preferences > Add-ons > Install...` 直接安装 `chu2u_dungeon_tools/__init__.py`。
2. 勾选启用 **Import-Export: Chu2uDungeon Art Tools**。
3. 在 3D 视口按 `N` 打开右侧栏，切换至 **`Chu2u`** 页签。

## 核心功能
- **1. 2m 比例尺 & 底面中心枢轴**：一键生成 `2×2×2m` 迷宫格、1.52m 羽啾身高、0.55m 我方粉丝与 1.15m 敌方压迫感参考框；一键归零旋转缩放并把 Pivot 对齐到底面中心 `(0,0,0)`。
- **2. 共享色板 UV 一键上色**：一键挂载与 Unity `Palette_Master.png`（Point / Closest 过滤）完全同步的材质；在 Edit Mode 选中面片直接点击色块名（如“羽啾-黄绿#D4DA7B”“宇宙猫-薄荷绿”“迷宫-暖白石砖”），自动把选中面 UV 精准投射到对应色块正中心。
- **3. 一键导出 Unity FBX**：按 `-Z Forward / +Y Up`、`Apply Unit Scale`、`Bake Space Transform` 导出到 `UnityProject/Assets/_Project/Art/<分类>/`。
