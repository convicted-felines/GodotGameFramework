# AGENTS.md — AI 助手项目速查

> 本文件专为 AI 编码助手编写，目标是让你在**不读完全部源码**的前提下正确修改本项目。
> 人类读者请先看 [README.md](README.md)；深入细节见 [docs/](docs/) 与 [GameFramework/MIGRATION.md](GameFramework/MIGRATION.md)。

## 一句话理解本项目

把 [Unity GameFramework](https://github.com/EllanJiang/GameFramework)（EllanJiang）移植到 **Godot 4.7 + C# / .NET 8** 的游戏框架：纯 C# 核心层 + Godot 适配层 + 示例游戏层。

## 构建与运行

```bash
dotnet build Framework.sln          # 编译（或直接用 Godot 编辑器构建）
```

- 主场景：`MainGame/Scene/GameEntry.tscn`（在 `project.godot` 中配置）。
- 测试场景：`MainGame/Scripts/Tests/TestScene.tscn`，根节点 `TestRunner` 的 `Module` 属性切换测试模块（Event/Fsm/ObjectPool/ReferencePool/DataNode/Setting）。
- `node_3d.tscn` 是编辑器残留的空场景，**不要**当主场景用。

## 目录地图

| 路径 | 作用 | 关键点 |
|---|---|---|
| `GameFramework/` | 核心层：纯 C#，无引擎依赖 | 独立 `GameFramework.csproj`，**原则上不改**；经 `InternalsVisibleTo("Framework")` 暴露 internal |
| `GodotGameFramework/` | 适配层：`XxxComponent`（Node）+ `XxxHelper` | 编译进 `Framework` 程序集 |
| `MainGame/` | 游戏层：流程、数据表、UI、测试 | 命名空间 `GameMain` |
| `MainGame/Scene/GameEntry.tscn` | 主场景，所有框架组件挂这里 | 节点顺序 = 初始化顺序 |
| `Tools/DataTableGenerator/` | Excel→TSV→bytes/C# 命令行工具 | 独立 .NET 8 项目 |
| `Tools/ProcedureScaffolder/` | 流程脚手架（生成枚举/switch/场景配置） | 独立 .NET 8 项目 |
| `addons/DataTableTools/` | Godot 编辑器插件，菜单调用数据表工具 | 已在 project.godot 启用 |

## 核心架构事实（务必先理解）

1. **组件即 Node，自动注册**：所有 `XxxComponent : GameFrameworkComponent : Node`，`_Ready()` 自动注册到静态服务定位器 `GodotGameFramework.GameEntry`。取组件：`GameMain.GameEntry.Xxx`（静态属性，游戏层入口）或 `GodotGameFramework.GameEntry.GetComponent<T>()`。
2. **入口时序**：主场景根节点 `GameMain.GameEntry._Ready()` 最后执行（Godot `_Ready` 自底向上），依次 `InitBuiltinComponents()` → `InitCustomComponents()`（业务扩展点，在 `GameEntry.Custom.cs`）→ `Procedure.StartProcedures()`。
3. **节点顺序有硬性依赖**：`GameEntry.tscn` 的 `GameFramework` 节点下，`BaseComponent` 必须最先（初始化日志/JSON 等全局 Helper），`ResourceComponent` 必须早于 `DataTable/Localization/Entity/UI/Sound/Scene`（它们在 `_Ready` 里取 `ResourceComponent.Instance`），`ProcedureComponent` 最后。**加组件时不要破坏此顺序。**
4. **主循环驱动**：`BaseComponent._Process(delta)` → `GameFrameworkEntry.Update(delta, delta)`，所有 Manager（含异步资源轮询、事件分发）靠它每帧驱动；`_ExitTree` → `GameFrameworkEntry.Shutdown()`。
5. **Helper 反射约定**：组件按 `[Export]` 枚举（定义在 `GodotGameFramework/Base/HelperTypeEnums.cs`）反射创建 Helper，类型名 = `$"GodotGameFramework.{枚举值}"`。需要场景树的 Helper（UI/Entity/Sound）会 `AddChild` 挂到组件下。
6. **Resource 模块是完全重写的**：`GodotResourceManager : GameFrameworkModule, IResourceManager`，用 `ResourceLoader.LoadThreadedRequest` + 弱引用缓存，替换了原 Unity AssetBundle 版实现。场景加载是 **additive**：实例化后挂到主场景的 `SceneRoot` 节点，不是 `ChangeSceneToFile`。

## 硬约定（修改代码时不得违反）

- **线程**：任何异步回调（HttpClient/Task.Run/加载回调）里操作场景树前，必须 `MainThreadUtility.RunOnMainThread(...)`。
- **流程切换**：业务代码**禁止**直接调场景加载 API、禁止直接 `ChangeState` 到业务流程。统一走 `ProcedureFlowBase.StartGame(ProcedureEnum, ...)` / `BackToMenu()`，由 `ProcedureChangeScene` 中转。注意 `StartGame` 是**延迟到下一帧 OnUpdate** 才生效。
- **UI**：界面 PackedScene 的**根节点必须是 `Control`** 且直接挂 `UIFormLogic` 派生脚本（子对象引用靠编辑器拖拽绑定）。打开界面用 `GameEntry.UI.OpenUIForm(UIFormEnum.主界面, this)`（`UIExtension`）。
- **实体**：实体脚本继承 `EntityLogic : Node`（可挂任意节点）；实体数据继承 `EntityData`（引用池管理，`OnHide` 自动回收）。
- **资源路径**：业务代码不硬编码 `res://`，统一走 `MainGame/Scripts/Utility/AssetUtility.cs`（`GetUIFormAsset` / `GetSceneAsset` / `GetByteDataTableAsset` …）。
- **数据表**：`MainGame/Scripts/DataTable/DR*.cs` 与 `DataTableNames.cs` 是工具自动生成的，**不要手改**；改表就改 Excel/TSV 后重新生成（见下文菜谱）。
- **日志**：业务代码用 `GodotGameFramework.Utility.Log`（`Log.Info/Debug/Warning/Error/Fatal`），不要直接用 `GD.Print`；非 Fatal 日志受 `ENABLE_LOG` 等条件编译宏控制。
- **事件**：自定义事件继承 `GameEventArgs`，用 `ReferencePool.Acquire` 创建、`Clear()` 重置，事件 Id 从 10000 起编号（参考 `MainGame/Scripts/Tests/EventTest.cs`）。

## 常见任务菜谱

### 新增一个流程（Procedure）

1. 在 `MainGame/Scripts/Procedure/` 新建类：业务流程继承 `ProcedureFlowBase` 并标注 `[ProcedureMeta(id, "名称")]`；非跳转流程（如启动链）继承 `ProcedureBase`。
2. 运行脚手架同步枚举/switch/场景配置：
   ```bash
   dotnet run --project Tools/ProcedureScaffolder -- regenerate --root .
   ```
3. 若需要新场景：在 `DRScene` 表（Excel）加行并重新生成数据表，场景文件放 `MainGame/Scene/`。

### 新增/修改一张数据表

1. 编辑 `MainGame/DataTables/Excel/DataTable.xlsm`（Sheet 名即表名；`_` 前缀的 Sheet 只导出文本不参与生成）。
2. 生成（编辑器菜单「工具 → DataTables → 一键导出并生成」，或命令行）：
   ```bash
   Tools/GenerateDataTables.bat   # 或：dotnet run --project Tools/DataTableGenerator -- all --root .
   ```
3. 运行时读取：`GameEntry.DataTable.GetDataRow<DRScene>(id)`；表会在 `ProcedurePreload` 里按 `DataTableNames.Items` 自动预加载。

TSV 格式（0 基行号）：行1=列名（第 0 列固定 `#` 注释列）、行2=类型（id/int/string/bool/float/long…）、行3=说明、行4+=数据。列名以数字结尾（`Item1/Item2/Item3`）会合并生成数组属性；同时存在 `Id` 和 `Name` 列时自动生成 `<表名>Enum`。

### 新增一个 UI 界面

1. 建 `Control` 场景，根节点挂继承 `UIFormLogic` 的脚本，放 `MainGame/UI/UIForms/`（按 `AssetUtility.GetUIFormAsset` 约定）。
2. 在 Excel 的 `UIForm` 表加行（AssetName、UIGroupName 必须是 `GameEntry.tscn` 里 `UIComponent` 配过的组：Background/Common/Dialog/Guide/Tip），重新生成数据表。
3. 打开：`GameEntry.UI.OpenUIForm(UIFormEnum.主界面, this)`；生命周期重写 `OnOpen/OnClose/OnUpdate/...`（protected virtual）。

### 新增一个实体（Entity）

1. 场景根节点（或根下第一个子节点）挂 `EntityLogic` 派生脚本。
2. 数据类继承 `EntityData`，用引用池创建。
3. `GameEntry.Entity.ShowEntity(id, "res://路径.tscn", "实体组名", userData: data)`；实体组在 `GameEntry.tscn` 的 `EntityComponent.EntityGroups` 配置。

## 已知坑 / 易错点

- `UIForm` 表配了 `MenuForm`（UIGroup=`Default`），但 `MainGame/UI/UIForms/MenuForm.tscn` 尚不存在，且场景里 UI 组没有 `Default`——直接打开主界面会失败，`ProcedureMenu` 里相关调用目前是注释掉的。
- `ProcedureEnum` 只包含带 `[ProcedureMeta]` 的业务流程（菜单=1、主流程=2）；启动链流程靠 `ProcedureComponent.m_AvailableProcedureTypeNames` 反射注册。
- `GameFramework/MIGRATION.md` 里 TSV 格式含"默认值行"的描述**已过时**，以 `Tools/DataTableGenerator/DataTableProcessor.cs` 为准（Name=1 / Type=2 / Comment=3 / Data=4）。
- `generate` 依赖 Excel 可读来判断哪些是正式表：Excel 打不开时所有 txt 会被当孤立表跳过，先跑 `excel-all`。
- 数据表工具要求先 `dotnet build -c Release`；编辑器插件改代码后需重新构建并重启编辑器。

## 关键文件索引

| 主题 | 文件 |
|---|---|
| 框架静态入口 | `GodotGameFramework/Base/GameEntry.cs` |
| 组件基类 | `GodotGameFramework/Base/GameFrameworkComponent.cs` |
| 全局 Helper 装配 + 主循环 | `GodotGameFramework/Base/BaseComponent.cs` |
| 游戏入口 | `MainGame/Scripts/Base/GameEntry.cs`（+`.Builtin.cs`/`.Custom.cs`） |
| 流程组件 | `GodotGameFramework/Procedure/ProcedureComponent.cs` |
| 流程基类（含生成区） | `MainGame/Scripts/Procedure/ProcedureBase.cs`、`ProcedureFlowBase.cs`、`ProcedureChangeScene.cs` |
| UI 逻辑基类 / 扩展 | `GodotGameFramework/UI/UIFormLogic.cs`、`MainGame/Scripts/UI/UIExtension.cs` |
| 实体逻辑基类 | `GodotGameFramework/Entity/EntityLogic.cs` |
| 资源管理器（重写实装） | `GodotGameFramework/Resource/GodotResourceManager.cs` |
| 线程回主线程 | `GodotGameFramework/Utility/MainThreadUtility.cs` |
| 资源路径约定 | `MainGame/Scripts/Utility/AssetUtility.cs` |
| 数据表扩展 | `MainGame/Scripts/DataTable/DataTableExtension.cs` |
| 用法示例（测试） | `MainGame/Scripts/Tests/*.cs` |
