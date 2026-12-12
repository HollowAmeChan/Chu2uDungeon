# Chu2uDungeon Workspace Rules (`AGENTS.md`)

本文件位于仓库根目录，供本项目所有**主对话与子对话**自动继承执行。请严格遵守以下协作规范、Tripo 3D 生产红线、Codex GPT 编程协同规则与 Unity/Git 安全纪律。

---

## 1. 项目基础技术基线（禁止擅自漂移）

- **引擎与目标平台**：Unity `6000.3.15f1`、URP `17.3.0`（Forward+ / Render Graph）、目标运行环境包含 **WebGL2（GLES3x）**（所有 Shader 严禁触发 WebGL2 编译错误或警告）。
- **核心视觉常量**：`53 px/m` 全局像素密度（`1060×596`）、4 邻域内描边（零外扩变胖）、`_CameraNormalsTexture.a` 四档描边遮罩（人形 `1.00` 柔和内线 / 果冻亮白 `0.50` / 柔彩无内线 `0.25` / 场景地板 `0.00`）、`12 FPS` 离散动作与 `PixelSpringBone` 物理。
- **权威设计文档索引**：
  - Tripo 3D 出模全流程：`Docs/Design/Tripo_3D_Model_Production_Workflow.md`（并优先读取项目技能 `.agents/skills/chu2u-tripo-model-workflow/SKILL.md`）
  - 人形角色生产 SOP v3.2：`Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md`
  - 粉丝/怪物生产 SOP v2.0：`Docs/Design/Tripo_Monster_Mascot_Pipeline_Spec.md`
  - 像素渲染与描边架构：`Docs/Design/Pixel_Rendering_And_Outline_Architecture.md`
  - 专武与道具规范：`Docs/Design/Character_Signature_Weapon_And_Prop_Spec.md`
  - 自由沙盒架构：`Docs/Design/PixelLab_FreeSandbox_Architecture_Spec.md`
  - 全项目统一主数据库与 Lab 网格规范：`Docs/Design/Master_Entity_Database_And_LabGrid_Spec.md`
  - 术语与世界观总表：`Docs/Design/World_And_System_Glossary.md`

---

## 2. 子对话协同 `cockpit_codex`（GPT / Codex）分担代码开发

当当前会话已挂载且连通 `cockpit_codex` MCP 时，**所有纯代码开发工作优先分流给 GPT/Codex 执行**，让 Antigravity 主/子对话聚焦于美术视觉评审、Tripo MCP 出模、Unity Editor 实机操作/截屏验收与流程编排。

### 2.1 适用委派场景
- **优先交由 `send_codex_message` + `wait_codex_turn` 执行**：
  - Python 管线脚本编写与调优（`Tools/process_*_chibi.py`、网格拆件/形变场、表情双图集生成器、比例审计、自动化批处理）；
  - Unity C# 运行时脚本、Editor Builder 工具、Shader/HLSL 编写与修复、EditMode/PlayMode 单元测试编写与重构；
  - 大规模跨文件重构与离线 Roslyn/静态校验。
- **适合 `ask_gpt`**：纯方案探讨、架构对比、算法推导或疑难排查咨询。
- **保留在 Antigravity 执行**：Tripo MCP 工具调用、Unity Editor 实机操控/Play Mode/截屏目测验收、视觉美术判断与多对话协调。
- **降级兜底**：若 `cockpit_codex` 未挂载、限流或不可用，直接由当前对话自行完成代码编写，禁止空等卡死。

### 2.2 Codex 模型选择策略（`6.2sol` / `6.2a` → 优先升级 `6.3a`）
调用 `send_codex_message` 时，按任务难度动态选择 `model`：

| 任务类型 | 推荐档位 | 对应模型 ID | 说明 |
| :--- | :--- | :--- | :--- |
| 常规/中等代码任务（单脚本、表情生成器、常规 Builder 接入、单测补齐、局部修 Bug） | **`6.2sol`** | `gpt-6.2-sol` | 响应快、性价比高 |
| 复杂代码任务（渲染/Shader 管线改造、复杂几何形变场/物理、多模块架构重构、疑难排错） | **`a` 档（优先 `6.3a`，未开放时用 `6.2a`）** | 优先 **`gpt-6.3-astra`**，不可用时回退 **`gpt-6.2-astra`** | **`6.3a` 上线后，凡需选用 `a` 档一律优先使用 `gpt-6.3-astra`**；若服务端返回模型尚未开放/不支持，优雅回退至 `gpt-6.2-astra`（或省略 `model` 走默认）继续执行 |

### 2.3 Codex 全权免授权执行参数（原生支持，必须显式传入）
每次调用 `cockpit_codex.send_codex_message` 时，统一使用以下官方参数以实现无人工中断执行：
- `workspace`: `"d:\\Unity_ProjectGame\\Chu2uDungeon"`
- **`approval_policy`: `"never"`**
- **`sandbox`: `"danger-full-access"`**

并且在委派给 Codex 的 `prompt` 中**必须声明以下安全边界**：
> 「严禁启动或杀掉任何 Unity 进程；严禁操作 git（不 commit/push/reset）；严禁触碰 `D:\Unity_Project\BREAK_URP`；严禁把 `Docs/References/` 文件复制到 `UnityProject/Assets/`；所有含中文的 `.cs` / `.py` / `.md` 文件必须以严格 UTF-8 写入且零乱码。」

---

## 3. Tripo 3D 建模快速红线（完整流程见 Skill 与 SOP）

涉及 Tripo 出模前**必须先阅读** `.agents/skills/chu2u-tripo-model-workflow/SKILL.md` 及 `Docs/Design/Tripo_3D_Model_Production_Workflow.md`，并严守以下核心红线：
1. **上游风格唯一锚点**：Stage 0A/0B 只锚定 `Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg`，严禁裸喂 2D 立绘、严禁拿 Unity 扁平截图反推生图。
2. **Windows 上传铁律**：经 `tripo_create_image_upload_grant` 上传图片时必须使用 `curl.exe --disable --silent --show-error -X PUT`（**禁止加 `--http2`**），严禁在日志/回复中泄露签名 URL 与凭证。
3. **四视图必裁切重传 + 不对称禁开 `symmetry`**：`tripo_generate_multiview_images` 产出需经自检并裁切为等基线 `1024×1024` 单图重传；含任意不对称配饰/发型/尾巴的角色必须省略 `symmetry`。
4. **幂等防重复扣费与并发节流**：提交 `tripo_multiview_to_model` 必带确定性 `idempotency_key`；超时或异常时先用 `tripo_get_model_task_by_idempotency_key` 与 `tripo_list_active_model_tasks` 恢复，严禁盲目重提；先审预览再调 `tripo_export_model` 以节省月导出配额。
5. **RawTripo 朝向契约**：严禁改写 `RawBaseline/Mesh_*_RawTripo.obj` 原始顶点朝向；Unity 中视觉子节点统一用 `Quaternion.Euler(0f, +90f, 0f)` 转正至 `+Z`。

---

## 4. 启动子对话（`CreateConversation`）与权限规范

1. **必须绑定当前项目 ID**：通过 `ConversationService/CreateConversation` 拉起子对话时，务必传入 `"projectId": "$ANTIGRAVITY_PROJECT_ID"`，确保子对话归属 `Chu2uDungeon` 项目，自动加载本 `AGENTS.md`、`.agents/skills/` 以及用户在本项目配置的 **Project-Level Settings** 自动授权策略。
2. **不绕过、不篡改宿主安全机制**：`CreateConversation` 接口本身不包含单次权限覆盖参数；Antigravity 子对话免弹窗权限统一由用户在官方 **Settings → Project-Level Settings（`Chu2uDungeon`）** 中配置（`Auto-Execution Policy = always-proceed`、`File Access Policy = allow`、`Internet Access Policy = allow`、`Sandbox Mode = off`）。任何代理均不得私自修改宿主配置文件或绕过权限检查。
3. **排位与文件范围隔离**：拉起并行角色/粉丝子对话时，主对话须在提示词中明确分配互不冲突的 Lab `Row` 编号，避免并发覆盖同一展位。

---

## 5. 多对话共享 Unity Editor 与 Git 协作铁律

1. **严禁杀掉运行中的 Unity Editor，严禁执行 `console clear`**。
2. **共享 Unity 调度**：执行构建、脚本求值、Play Mode 或单元测试前，先查 `unity command editor status` 确认空闲；若并发触发 Domain Reload 导致 `TestRunner` 卡在 `running`，仅可使用 `test cancel` 释放队列，切勿强杀编辑器。
3. **共享文件先读后改**：修改 `Chu2uCoreAssetsBuilder.cs`、`PixelStabilityLabBuilder.cs`、`SandboxCatalogBuilder.cs`、`Chu2uSignatureWeaponsBuilder.cs`、`PixelStabilityLab.unity` 等多人共享文件前，**必须重新读取最新磁盘内容**，只做增量最小编辑。
4. **Git 提交边界**：
   - 子对话默认**不擅自执行 `git commit` 或 `git push`**（除非用户明确指示），完成后汇报修改文件清单与验收截图，由主对话统一核验并收口提交；
   - 严禁提交 `UnityProject.slnx`、`_Recovery*`、`Docs/References/` 与临时缓存文件。
5. **UTF-8 编码红线**：所有含中文的 `.cs` / `.py` / `.md` / `.shader` 文件必须使用严格 UTF-8 写入（PowerShell 5.1 严禁裸用默认编码 `Set-Content`），改动后务必核验零乱码。
