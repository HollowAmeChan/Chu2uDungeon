# Chu2uDungeon 全项目存读档系统架构与工程治理规范（Persistence Spec v1.0）

> **生效状态**：全项目持久化基础设施权威规范（自 Lab 自由区布景存档起正式启用，后续无缝承接主线迷宫/编队/养成/设置存档）  
> **核心理念**：**「契约先行、版本可迁、坏档不炸、测试兜底、项目资产与用户数据严格物理隔离」**  
> **关联文档**：[PixelLab_FreeSandbox_Architecture_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/PixelLab_FreeSandbox_Architecture_Spec.md) · [UI_Architecture_And_DebugFallback_Spec.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/UI_Architecture_And_DebugFallback_Spec.md) · [World_And_System_Glossary.md](file:///d:/Unity_ProjectGame/Chu2uDungeon/Docs/Design/World_And_System_Glossary.md)

---

## 一、为什么存读档必须是独立的大系统（风险与治理目标）

随着角色、粉丝变体、专武、迷宫层数、4+4 编队、粉丝转生/融合、自由区布景与未来生活感 AI 不断迭代，如果采用“哪里需要就哪里 `JsonUtility.ToJson(monoBehaviour)`”的散装写法，必然出现 5 类长期隐患：
1. **字段演进导致旧档静默损坏或崩溃**（新增/重命名枚举、删改角色 ID）；
2. **Unity 对象耦合导致无法单元测试**（依赖场景、Prefab 或 `InstanceID`）；
3. **半写入/断电/异常退出导致主档损坏且无法恢复**；
4. **桌面端与 WebGL2 浏览器端存储机制分裂**（WebGL 无传统本地文件系统，且清缓存易丢档）；
5. **用户测试存档污染 Git 仓库**（工作区常年脏文件、误提交个人存档）。

本规范建立统一的 **`Chu2uDungeon.Persistence`** 纯 C# 程序集，用一套经过完整自动化测试的底座同时服务「自由区布景存档」与未来「主线游戏进度存档」。

---

## 二、项目管理边界：三类持久化数据的物理隔离铁律

| 数据类别 | 典型内容 | 存放位置 | 是否进 Git | 读写权限 |
| :--- | :--- | :--- | :--- | :--- |
| **A. 用户运行期游戏存档**（Campaign Saves） | 探索进度、编队、粉丝养成、硬币、背包、设置 | `Application.persistentDataPath/Chu2uSaves/Campaign/`（WebGL 走后端存储） | **严禁进 Git** | 运行时读写（带自动 `.bak`） |
| **B. 用户自由区个人布景**（User Sandbox Layouts） | 用户在 Lab 自由区保存的大合照、测试摆位、小剧场 | `Application.persistentDataPath/Chu2uSaves/SandboxLayouts/` | **严禁进 Git** | 运行时读写 + JSON 导入导出 |
| **C. 项目受控内置预设**（Curated Built-in Presets） | 官方模板布景（如「全员大合照」「粉丝聚会」）、QA 回归标准布景 | `UnityProject/Assets/_Project/Data/SandboxPresets/*.json` | **受 Git 管控** | 运行时**只读**；仅允许通过显式 Editor 工具或评审后更新 |
| **D. 历史版本冻结测试样本**（Frozen Schema Fixtures） | `v1 / v2 / ...` 旧版快照与故意损坏样本 | `UnityProject/Assets/_Project/Scripts/Tests/EditMode/Fixtures/Persistence/` | **受 Git 管控** | **永不修改旧样本**（只增不改），用于永久验证迁移链不退化 |

> [!IMPORTANT]
> **零污染原则**：运行时存读档代码**禁止**向 `Assets/`、`Docs/` 或仓库根目录写入任何文件。所有运行时写盘严格限制在 `ISaveStorageBackend` 封装的沙盒命名空间内。

---

## 三、程序集与分层架构

新增独立运行时程序集 **`Chu2uDungeon.Persistence`**（`UnityProject/Assets/_Project/Scripts/Persistence/Chu2uDungeon.Persistence.asmdef`）：
- **依赖关系**：仅依赖 `Chu2uDungeon.Core`（**零依赖** `Presentation`、`UI`、`PixelWorld`、`Editor`）；
- **可测试性**：`Chu2uDungeon.Tests.EditMode` 直接引用 `Chu2uDungeon.Persistence`，全部序列化、校验、迁移、容错逻辑均可脱离 Unity 场景毫秒级运行。

```mermaid
flowchart TD
    Caller["业务层调用方 (FreeSandbox / Campaign / Settings)"] --> Service["SaveRepository / PersistenceService"]
    Service --> Codec["SaveEnvelopeCodec (信封封装 + Hash 校验)"]
    Service --> Migrator["SaveMigrationPipeline (v1 -> v2 -> vN 链式升级)"]
    Service --> Validator["ISaveValidator (结构/范围/ID 诊断校验)"]
    Service --> Backend["ISaveStorageBackend 存储抽象"]
    Backend --> Desktop["FileAtomicSaveStorage (Desktop/Editor: tmp -> bak -> replace + Quarantine)"]
    Backend --> WebGL["WebGlSaveStorage (PlayerPrefs/IndexedDB + JSON 剪贴板导入导出)"]
    Backend --> Memory["InMemorySaveStorage (EditMode 单元测试零 IO 后端)"]
```

---

## 四、统一存档信封契约（`SaveEnvelope`）

所有持久化文档（无论自由区布景还是未来主线存档）都必须包裹在统一的顶层 JSON 信封中，禁止裸写业务结构体：

```csharp
[Serializable]
public sealed class SaveEnvelope
{
    public string magic = "CHU2U_SAVE";   // 固定魔数，快速识别非本系统文件
    public string formatId;               // 文档类型主键，如 "chu2u.sandbox.layout" / "chu2u.campaign.slot"
    public int schemaVersion;             // 严格单调递增整数：1, 2, 3...
    public string appVersion;             // 写入时的项目版本号（排障用，不参与迁移判定）
    public string savedAtUtc;             // ISO-8601 UTC 时间戳
    public string payloadChecksum;        // 对规范化 payloadJson 计算的 SHA-256（前 16 字节十六进制）
    public string payloadJson;            // 具体业务 DTO 的 JSON 载荷
}
```

### 核心设计约束
1. **稳定字符串主键铁律**：业务 DTO 内**严禁**保存 `UnityEngine.Object` 引用、Prefab 路径、场景层级路径或数组下标作为跨版本标识；必须保存稳定语义主键（例如 `actorId = "Hazel"`、`variantId = "Large_Standard"`、`weaponId = "Megaphone"`、`animId = "Anim_20_WeaponShowcase"` 或稳定整型 ID）。
2. **禁止隐式迁移判定**：版本演进**只认 `schemaVersion`**，严禁通过 `appVersion` 字符串比大小决定迁移。
3. **显式负载类型隔离**：加载器必须验证 `envelope.formatId == expectedFormatId`，防止把设置文件或主线存档误当自由区布景导入。

---

## 五、版本迁移管线与缺失/损坏降级机制

### 5.1 链式无损迁移（`ISaveMigrationStep`）
```csharp
public interface ISaveMigrationStep
{
    string FormatId { get; }
    int FromVersion { get; }
    int ToVersion { get; } // 必须等于 FromVersion + 1
    string MigratePayloadJson(string fromPayloadJson, SaveDiagnosticLog log);
}
```
- 启动注册时自动校验迁移链连续性（如注册了 `v1->v2` 与 `v2->v3`，若缺环或重复注册直接抛配置异常，测试期立刻拦截）。
- 加载 `schemaVersion < CurrentVersion` 的旧档时，依次执行 `v1 -> v2 -> ... -> Current`；升级成功后在诊断报告标记 `WasMigrated = true`（不强制立刻覆盖原文件，用户主动保存时落盘新版，或支持安全备份后升级）。
- 加载 `schemaVersion > CurrentVersion`（未来高版本存档被旧版客户端读取）时，**明确拒绝并报错 `NewerSchemaUnsupported`**，严禁强行覆盖降级毁档。

### 5.2 优雅降级与结构化诊断（`SaveLoadResult<T>`）
```csharp
public enum SaveLoadStatus
{
    Success = 0,
    LoadedWithWarnings = 1,   // 如跳过了已删除/未识别的角色 ID，或裁剪了越界参数
    RecoveredFromBackup = 2,  // 主档损坏被隔离，已自动从 .bak 无损恢复
    NotFound = 3,
    Corrupted = 4,            // 主档与备份均损坏
    IncompatibleVersion = 5   // 魔数/formatId 不符或 schemaVersion 高于当前支持版本
}
```
- **单条损坏不炸整档**：例如自由区布景里存了 12 个角色，其中 1 个实验性角色 ID 已移除，则其余 11 个角色照常恢复，报告返回 `LoadedWithWarnings` 并在 UI 顶部提示 `已跳过 1 个未注册角色: <id>`。
- **参数钳位安全**：越界的动作 ID、表情索引、缩放值（如 `scale <= 0` 或 `> 4`）、坐标（超出场地边界）在校验阶段自动钳位到合法范围并记入 warning，杜绝 NaN 或异常状态进入渲染与物理管线。

---

## 六、原子写入、双备份与坏档隔离协议

### 6.1 Desktop / Editor 写盘流程（`FileAtomicSaveStorage`）
```mermaid
sequenceDiagram
    participant Repo as SaveRepository
    participant Disk as FileAtomicSaveStorage
    Repo->>Disk: Write(slotKey, envelopeJson)
    Disk->>Disk: 1. 写入 slotKey.json.tmp 并 Flush
    Disk->>Disk: 2. 回读校验 .tmp 长度与信封完整性
    Disk->>Disk: 3. 若主档存在，轮转保留为 slotKey.json.bak
    Disk->>Disk: 4. 原子替换 .tmp -> slotKey.json
    Disk-->>Repo: WriteResult(Success)
```

### 6.2 读盘与坏档自愈流程
1. 尝试读取 `slotKey.json` → 校验 `magic`、`formatId`、`payloadChecksum` 与 JSON 语法；
2. 若主档损坏：
   - 将损坏文件原样复制到 `Quarantine/<slotKey>_<timestamp>.corrupt.json`（保留事故现场便于排查，绝不静默删掉！）；
   - 自动尝试加载 `slotKey.json.bak`；
   - 若 `.bak` 校验通过，返回 `RecoveredFromBackup` 并附带明确提示；否则返回 `Corrupted`。
3. **WebGL2 兼容策略（`WebGlSaveStorage`）**：
   - 使用固定命名空间前缀的持久化 KV 存储（同样保存 `primary` + `backup` 双份键）避免文件系统 API 报错；
   - 同步向 UI 层暴露纯字符串接口 `ExportPortableJson()` / `ImportPortableJson(string rawJson)`，方便 WebGL 玩家和开发者跨浏览器备份、分享布景和回归复现！

---

## 七、强制自动化测试矩阵（长期防退化防线）

任何引入新存档格式或修改现有 DTO 的改动，必须在 `UnityProject/Assets/_Project/Scripts/Tests/EditMode/Persistence/` 下满足以下测试项并通过全量 `EditMode` 测试：

| 测试分类 | 必测用例 | 守护目标 |
| :--- | :--- | :--- |
| **1. Round-Trip 幂等测试** | 构造含全字段 DTO → Save → Load → 再 Save，断言关键字段与重序列化一致 | 杜绝字段漏序列化、默认值漂移、浮点精度雪崩 |
| **2. 信封与校验和防篡改测试** | 改坏 `payloadJson` 任意 1 字符、破坏 `magic`、混用 `formatId` | 断言精准返回 `Corrupted` / `IncompatibleVersion` |
| **3. 坏档隔离与 `.bak` 自愈测试** | 连续保存 vA、vB 后人工截断主档，再 Load | 断言返回 `RecoveredFromBackup`、数据为 vA、且坏档被移入 `Quarantine` |
| **4. 历史版本冻结迁移测试** | 读取只读冻结的 `Fixtures/Persistence/<format>_v1.json` 升级至当前版 | 断言迁移无异常、旧字段语义完整保留、新增字段取安全默认 |
| **5. 业务降级与钳位测试** | 注入未知 `actorId`、越界 `animId/exprId`、`NaN/Infinity` 坐标、重复 `instanceId` | 断言零异常，正常实体全部加载，非法实体被跳过/钳位且生成精确 warning |
| **6. 槽位名称与路径安全测试** | 注入 `../evil`、非法文件名字符、超长槽位名、空字符串 | 断言严格路径穿越防护（仅允许白名单安全键名，越权直接拒绝） |

---

## 八、项目研发变更纪律（Schema Governance Checklist）

每次修改任意持久化 DTO 时，强制核对以下 4 条清单：
- [ ] **仅新增可选字段**？→ 必须提供向后兼容的安全默认值，并补充 Round-Trip 测试；
- [ ] **重命名 / 删除 / 变更字段语义**？→ 必须 `schemaVersion + 1`，补充 `ISaveMigrationStep`，并将升级前的 JSON 冻结一份存入 `Tests/EditMode/Fixtures/Persistence/`；
- [ ] **新增了角色 / 粉丝 / 道具 ID**？→ 确保 ID 符合全项目稳定命名（如 `Hazel`、`Xiaobotu_Witch`），并在注册表契约测试中覆盖；
- [ ] **严禁把用户测试档提交进仓库** → 确认 `git status` 中不存在任何运行时临时存档，仅受审的内置预设允许落入 `Assets/_Project/Data/SandboxPresets/`。
