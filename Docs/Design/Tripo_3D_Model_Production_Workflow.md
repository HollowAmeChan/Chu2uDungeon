# Chu2uDungeon Tripo Studio MCP 3D 模型生产工作流手册（SOP v1.0）

> **生效状态**：正式生产手册 v1.0（提炼自本项目 **36+ 次 Tripo 实战建模**、**19+ 套人形角色/换装**与 **9+ 种粉丝/怪物**全链路量产沉淀）  
> **适用范围**：所有需要通过 `tripo` MCP（Tripo Studio）生成 3D 原始底模（`RawBaseline`）的生产任务，包括**人形角色/皮肤**、**有机体粉丝/怪物**以及**独立道具/雕像/玩偶摆件**。  
> **下游衔接规范**：
> - 人形角色拆件、共享头脸替换、12 项比例审计、双图集表情与弹簧物理见 [Tripo_Chibi_Articulated_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md)；
> - 粉丝/怪物材质分层（实心果冻 MatCap / 描边档位）、多形态变体与小脸表情见 [Tripo_Monster_Mascot_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Monster_Mascot_Pipeline_Spec.md)；
> - 像素渲染、`53 px/m` 描边四档配置与场景摆件规范见 [Pixel_Rendering_And_Outline_Architecture.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Pixel_Rendering_And_Outline_Architecture.md) 与 [Scene_Asset_And_LevelDressing_Guide.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Scene_Asset_And_LevelDressing_Guide.md)。

---

## 一、先决判断：何时用 Tripo、何时用程序化建模？

开工前先判断资产形态，避免在无需 Tripo 的资产上浪费积分与月导出配额：

| 资产类型 | 推荐路线 | 原因与参考标准 |
| :--- | :--- | :--- |
| **人形主播 / SP 角色 / 复杂换装皮肤** | **Tripo Smart Mesh P2**（本手册主流程） | 头发层次、裙摆、外套袖口、头饰块面丰富，P2 四边拓扑岛极易做 Stage 2 自动拆件 |
| **有机体软萌粉丝 / 动物小怪**（宇宙猫、小粉螈、绿冻、胡萝卜、小博兔、绒绒民、雨烛灵等） | **Tripo Smart Mesh P2**（复杂造型）或 **Smart Mesh P1 / HD**（极简圆润体） | 软萌有机曲线与脸颊体积感靠 Tripo 出胚最自然 |
| **规则几何体 + 精密悬浮镂空件**（如雅团子球体+哥特镂空光环、常规法杖/御币/提灯/饭勺/简单家具） | **Python 程序化低模直出**（0 Tripo 积分） | 可精确控制 `53 px/m` 最小抗内描边厚度、天然输出水密独立骨骼与精准 UV，改参秒级重出 |

---

## 二、开工前核查与积分/配额预算（Pre-Flight Check）

> [!NOTE]
> 以下积分数字均基于 `tripo-studio-mcp` 技能规则文档中的**参考估算值（Reference Estimates）**，**并非实时账户账单**；实际扣费与月度额度以 Tripo Studio 账号当前套餐和官网计费页为准。

### 1. 连通性与账号安全检查
1. 首次调用前确认 Tripo 插件登录状态正常（如遇异常先查 `list_plugin_accounts` 或提示用户在 Plugins Manager 重新登录）。
2. **网络故障红线**：若调用报错无法连接 `oauth.tripo3d.ai` 或提示 IPv6 不可达，**先暂停并提示用户开启代理 TUN 模式后重试**，严禁静默替换为低质占位底模。
3. **安全与隐私红线**：严禁在文档、日志或对话回复中打印/缓存 `tripo_create_image_upload_grant` 的签名 URL、认证头或凭证；所有 `result_key` 标签仅供人类识别，严禁回传给建模工具字段。

### 2. 成本与导出配额参考表（选档指南）

| Tripo MCP 操作 | 适用档位 / 参数 | 官方参考估算消耗 | 注意事项 |
| :--- | :--- | :---: | :--- |
| `tripo_generate_multiview_images` | Stage 0A → 0B 四视图生成 | 参考 `0` 积分（需付费会员权限） | 严禁把生成的四视图整图直接喂给建模；须先审核并裁切重传 |
| `tripo_multiview_to_model`（**默认人形主力档**） | `family="smart_mesh"`, `model_version="Nexus-v2.0-20260801"` (**P2**), `quad=true`, `texture=true` | 参考 **`100`** 基础（含 2K 约 **`+10`**） | 拓扑岛边界最干净，人形与复杂粉丝首选 |
| `tripo_multiview_to_model`（**省积分轻量档**） | `family="smart_mesh"` (**P1**) 或 `family="hd"` (`v3.1 / v3.5`) | 参考 **P1 `35`** / **HD `15~30`**（2K `+10`） | 适合轮廓极简、后期主要靠自研 Shader/几何修整的圆球类吉祥物或雕像摆件 |
| `tripo_export_model` | 导出自有模型 `format="obj"`, `texture_packaging="zip"` | 参考 `0` 积分，**占月导出次数配额** | 例如 Starter 档约 `45` 次/月；**务必先看生成预览确认过关再导出**，禁止盲目反复导出 |

### 3. 并发与幂等前置检查
- 提交新任务前先调用 `tripo_list_active_model_tasks`，确认当前活跃并行任务未占满账号套餐并发上限；多角色批量生产时错峰提交，切勿一次性突击轰炸。

---

## 三、端到端五步生产流程（Stage 0A → RawBaseline 交付）

```mermaid
flowchart LR
    S0A["Step 0A: 单人哑光低模定妆图\n(锚定 ClayLowPoly 母图)"] -->|人工过审| S0B["Step 0B: 生成正交四视图\n(tripo_generate_multiview_images)"]
    S0B -->|人工/自检过审 + 等基线裁切重传| S1["Step 1: 四视图建模\n(tripo_multiview_to_model + idempotency_key)"]
    S1 -->|预览过关| S2["Step 2: 导出 OBJ+JPG\n(tripo_export_model -> RawBaseline/)"]
    S2 --> S3["Step 3: 朝向契约 +90° Y\n交接 Stage 2 拆件 / 摆件复用"]
```

---

### Step 0A：单人高质感哑光低模定妆图（LookDev · ⛔ 强制门禁）

**核心原则**：上游只追求**自然美观的高质感低模雕塑原胚**，不要在上游硬拉俯视补偿比例（头高、长脖、宽脸颊均由下游 Stage 2 共享头脸与 Python 脚本确定性完成）。

1. **唯一上游风格质感母图**：
   - [KomatsuMidori_ClayLowPoly_StyleMaster.jpg](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg)（温暖哑光粘土/低模雕塑感、棚拍软 AO、清晰折面厚度、纯净纯色块面、深灰纯色背景 `#3A353A`）。
   - ⛔ **双禁止红线**：
     - 严禁将原始 2D 动画立绘直接喂给 Tripo；
     - 严禁拿 Unity 引擎 4 阶扁平 Toon 截图（`*_FinalCanonical_4View.png`）作为上游生图参考（会导致“复印机再复印”扁平化，严重拉低 Tripo 深度与体块重建质量）。
2. **构图与造型底线**：
   - **人形角色**：单人正视全身大图，自然可爱的 2 头身手办比例；**等粗极细铁丝棍四肢 + 刻意放大的圆鼓团手 & 宽厚大鞋/高筒袜**（大袖子/披挂外套例外需提前说明，严禁出现写实人手人脚）；粗厚立体眼镜框可直接带镜出图，极细金属丝框则先摘镜、Stage 2 手建。
   - **粉丝/怪物**：高对比纯净哑光形体，**严禁把强 MatCap 高光斑、碎星点或过淡看不清的五官画进图里**，须用明确纯色色块把耳/角/眼/裙边/装饰的几何轮廓拉开。
3. **归档与门禁**：
   - 过审的 0A 图归档至 `Docs/References/<角色目录>/`（仅本地参考，`.gitignore` 已排除，严禁拷进 `UnityProject/Assets/`）；
   - **未获用户确认通过，严禁进入 Step 0B**。

---

### Step 0B：过审 0A 图 → 正交四视图生成、质检与等基线裁切重传

1. **上传 0A 原图（Windows 必须用 `curl.exe` 标准命令）**：
   - 调用 `tripo_create_image_upload_grant` 获取 `upload_url`、`headers`、`asset_id`（或 token）；
   - 在 Windows PowerShell 中**必须使用 `curl.exe`**（避免 PowerShell `curl` 别名），且**禁止加 `--http2`**（Windows 环境下 `--http2` 易触发 TLS/流控异常）：
     ```powershell
     curl.exe --disable --silent --show-error -X PUT "<upload_url>" `
       -H "Content-Type: <content_type>" `
       --data-binary "@<local_image_path>"
     ```
     （若 Grant 返回额外签名 header，按原样补齐 `-H`，切勿在日志打印完整 URL。）
2. **调用 `tripo_generate_multiview_images` 生成四视图**：
   - 传入刚上传的 0A 图像资产，等待任务完成（`tripo_get_image_task` → `tripo_get_image_asset`）并把输出图下载到本次会话的临时/参考目录。
3. **⛔ 四视图视觉核查清单（不通过绝不进 Step 1！）**：
   - 保持柔和棚拍软 AO 立体块面（未退化成 2D 纸片）；
   - `Front / Right / Back / Left` 四向特征严格自洽（不对称发夹、肩带、尾巴、鞋袜左右不错位）；
   - 侧视图后脑壳圆润饱满不扁头、脚底基本落同一水平基线；
   - 四肢未退化为拟人手脚、无多余悬浮碎屑。
4. **等基线正方形裁切 + 重新上传 4 张独立视图（关键避坑！）**：
   - 写 Python 脚本按主体包围盒将四视图拼板切分为 4 张独立 `1024×1024` 纯色/白底正方形：`front.png`、`right.png`、`back.png`、`left.png`；
   - **统一脚底基线与留白边距**（例如底部统一留白 `6%`，四张图按同一比例缩放居中，确保正面/侧面/背面身高像素严格对齐）；
   - **核对左右语义**：`left.png` 必须是角色左侧面（脸朝画左），`right.png` 为角色右侧面（脸朝画右），与 Tripo `multiview_to_model` 视角约定严格一致；
   - 对 4 张裁切图分别调用 `tripo_create_image_upload_grant` + `curl.exe` 上传，获得 4 个独立上传凭证供 Step 1 使用。

---

### Step 1：提交 `tripo_multiview_to_model`（参数、对称与幂等铁律）

#### 1. 推荐参数模板

| 场景 | `family` | `model_version` | `quad` | `face_limit` | `texture` / `delight` | `symmetry` |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **人形角色 / 换装（主力）** | `"smart_mesh"` | `"Nexus-v2.0-20260801"` (P2) | `true` | `2500 ~ 3500` | `true` / `true` | **有不对称配饰/发型/尾巴时必须省略！** |
| **复杂粉丝/怪物（宇宙猫等）** | `"smart_mesh"` | `"Nexus-v2.0-20260801"` (P2) | `true` | `1500 ~ 2200` | `true` / `true` | 左右完全镜像时传 `true`；否则省略 |
| **省积分圆润小怪 / 摆件** | `"smart_mesh"` (P1) 或 `"hd"` | 按需选 P1 / `v3.1` / `v3.5` | 按需 | `1500 ~ 2500` | `true` / `true` | 同上 |

#### 2. ⛔ 必须遵守的三条提交铁律
1. **强制传确定性 `idempotency_key`**：
   - 命名建议：`chu2u_<char>_mv_p2_v1`（仅在明确确认旧任务作废需重做时递增后缀 `v2`）。
2. **超时/断连恢复协议（防重复烧积分！）**：
   - 若请求超时、工具报错或不确定服务端是否建单，**严禁直接重提**！
   - 必须先查 **`tripo_get_model_task_by_idempotency_key`** 与 **`tripo_list_active_model_tasks`**；只有确认服务端无对应成功/运行中任务时，才允许排查原因后重新提交。
3. **不对称造型绝不开 `symmetry`**：
   - 实机踩坑表明：含单侧发夹、斜刘海、不对称袖章、单边领结、歪尾的角色若误传 `symmetry=true`，Tripo 会把标志性特征强行镜像对称甚至吞噬，返工白烧 100+ 积分。

---

### Step 2：轮询验收与导出归档（`RawBaseline/`）

1. **监控进度**：使用 `tripo_get_model_task` / `tripo_get_model_task_progress` 等待状态变为 `success`（避免高频空转刷请求）。
2. **先看预览图再导出（保月导出配额！）**：
   - 查看任务返回的预览渲染图，确认五官/轮廓无严重融塌、四肢无断裂、无大块多余杂物；
   - 若明显失败（如手脚粘连无法靠 Stage 2 修复），直接分析 0B 图根因修改重跑，**不要浪费一次 `tripo_export_model` 配额去导出废模**。
3. **标准导出参数**：
   - 调用 `tripo_export_model`：
     - `format = "obj"`
     - `texture_packaging = "zip"`
   - 调用 `tripo_get_model_export` 轮询获取下载链接，用 `curl.exe` 下载 ZIP 并解压。
4. **标准落盘路径**：
   - 将主模型与贴图精准归档为（固定命名契约，供全队拆分脚本与 Lab 检索）：
     - `UnityProject/Assets/_Project/Art/Models/Characters/<AssetName>/RawBaseline/Mesh_<AssetName>_RawTripo.obj`
     - `UnityProject/Assets/_Project/Art/Models/Characters/<AssetName>/RawBaseline/Tex_<AssetName>_RawTripo.jpg`（如导出为 `.png` 则在转换/脚本入参中注明一致格式）

---

### Step 3：坐标朝向契约与下游交接

1. **🚨 `RawTripo` 坐标朝向铁律（严禁直接改写 OBJ 顶点！）**：
   - Tripo Smart Mesh P2 直出的 OBJ 在右手系中统一以 **`+X` 为正面、`Y ∈ [0, 1.0]`**；
   - Unity 导入 OBJ 会对 X 轴取反转换为左手系，使原始模型在 Unity 中正面变为 **`-X`**；
   - 在 Unity 中将其摆正到全队标准正前方 **`+Z`** 的唯一正确视觉旋转为 **`Quaternion.Euler(0f, +90f, 0f)`**（切忌写成 `-90f`，否则角色会 `180°` 背对镜头！）。
   - **严禁覆写 `RawBaseline/Mesh_*_RawTripo.obj` 的原始顶点朝向**——全队 `Tools/process_*_chibi.py` 均假设原始 OBJ 朝 `+X` 来执行刚体旋转，改原文件会造成二次旋转错乱。
2. **三条标准下游出口**：
   - **人形可操作角色**：转入 [Tripo_Chibi_Articulated_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md) Stage 2（共享 `Canonical_Head` / `Canonical_FacePlate` 替换、单一 $C^0$ 共享形变场控净颈高 `+4.5~6.6 cm`、`audit_character_proportions.py` 12 项审计、双图集 24 表情、`PixelSpringBone` 物理与 Lab 注册）；
   - **粉丝 / 怪物**：转入 [Tripo_Monster_Mascot_Pipeline_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/Tripo_Monster_Mascot_Pipeline_Spec.md) Stage 2（`0.60~0.68 m` 体量定档、平滑嘴坑、拆件与 `_InternalOutlineMask` 四档材质、8 格表情图集与 `ISandboxMascotRig` 注册）；
   - **环境雕像 / 手办 / 玩偶摆件**：`RawTripo` 原模自带与正式角色“神似而比例略有差异”的雕塑手办趣味，可直接封装为 `PF_Prop_Statue_<Name>.prefab`（根节点脚底归零 + 子视觉网格一次性固定 `+90° Y` 转正至 `+Z`），供安全屋与迷宫场景地编直接复用。

---

## 四、常见故障与避坑速查表

| 故障现象 | 根因 | 标准处理方式 |
| :--- | :--- | :--- |
| Windows 上传 Grant 报 TLS / HTTP2 / 退出码 55/92 | `curl.exe` 默认走 HTTP/2 或误用 PowerShell `Invoke-WebRequest` 别名 `curl` | 强制用 `curl.exe --disable --silent --show-error -X PUT`（**绝不加 `--http2`**），附带完整签名 header |
| MCP 报连接 `oauth.tripo3d.ai` 超时 / IPv6 不可达 | 本机网络环境解析到异常 IPv6 路由 | 暂停任务，提示用户打开代理 TUN 模式后重试 |
| 不确定建模提交是否成功 | 客户端超时但服务端可能已建单 | 先查 `tripo_get_model_task_by_idempotency_key` 与 `tripo_list_active_model_tasks`，切勿重复重提 |
| 不对称发夹/袖章/尾巴生成后变对称或消失 | `tripo_multiview_to_model` 误开了 `symmetry=true` | 凡含任何非对称设计均省略 `symmetry` 参数 |
| 生成模型出现扁平纸片感、五官浅模糊 | 上游 0A 误用 Unity 扁平 Toon 截图或直接喂了 2D 立绘 | 回归 `KomatsuMidori_ClayLowPoly_StyleMaster.jpg` 重出高质感软 AO 低模 0A 图 |
| Lab 展位里 `RawTripo` 对照位背对镜头 | Unity 导入 `-X` 正面误给了 `-90° Y` 旋转 | 统一走 `PixelStabilityLabBuilder` 辅助函数赋 `Quaternion.Euler(0f, +90f, 0f)` |
| 账号积分告急或月导出次数接近上限 | 简单吉祥物全上 P2，或未审预览就反复导出 | 简单圆润怪改用 P1 / HD 档或 Python 程序化直出；必审预览过关后再调用 `tripo_export_model` |
