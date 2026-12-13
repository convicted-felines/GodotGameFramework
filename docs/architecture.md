# 架构说明

本文描述 GodotGameFramework 的整体架构、组件机制、初始化时序与线程模型。

## 三层架构

```
┌──────────────────────────────────────────────────┐
│ MainGame（游戏层，命名空间 GameMain）              │
│ 入口场景 / 流程 / UI / 数据表行类 / 业务逻辑        │
├──────────────────────────────────────────────────┤
│ GodotGameFramework（适配层）                       │
│ XxxComponent（Node）+ XxxHelper（Godot API 实现）  │
├──────────────────────────────────────────────────┤
│ GameFramework（核心层，纯 C#，引擎无关）            │
│ Manager 接口 + 默认实现：Fsm / Event / ObjectPool  │
│ DataTable / Network / Resource 接口 / Utility ...  │
└──────────────────────────────────────────────────┘
```

- **核心层** `GameFramework/`：从 Unity GameFramework 原样移植，`GameFramework.csproj`（`Microsoft.NET.Sdk`，net8.0）可独立编译。通过 `Properties/AssemblyInfo.cs` 的 `[assembly: InternalsVisibleTo("Framework")]` 允许适配层重写 internal 成员。
- **适配层** `GodotGameFramework/`：无独立程序集，随主工程 `Framework.csproj`（`Godot.NET.Sdk/4.7.2`）编译。职责是把核心层的 `IXxxManager` 接口对接到 Godot 的 Node / 场景树 / 资源系统。
- **游戏层** `MainGame/`：示例同时也是业务代码的存放范式。

`Framework.csproj` 通过 `<ProjectReference>` 引用核心层，并用 `<Compile Remove="GameFramework\**">`、`<Compile Remove="Tools\**">` 防止 Godot SDK 重复 glob 源文件。

## 组件机制

### GameFrameworkComponent

所有框架组件的基类（`GodotGameFramework/Base/GameFrameworkComponent.cs`）：

```csharp
public abstract partial class GameFrameworkComponent : Node
{
    public override void _Ready()    => GameEntry.RegisterComponent(this);
    public override void _ExitTree() => GameEntry.UnregisterComponent(this);
}
```

**把组件节点放进场景树即完成注册**，无需手动登记；同类型组件重复注册会抛 `GameFrameworkException`。

### 双 GameEntry

| 入口 | 类型 | 作用 |
|---|---|---|
| `GodotGameFramework.GameEntry` | 静态类 | 服务定位器：维护组件链表，`GetComponent<T>()`；`Shutdown(Restart/Quit)` 重启主场景或退出 |
| `GameMain.GameEntry` | `Node`（主场景根节点脚本） | 游戏层入口：`GameEntry.Builtin.cs` 提供 `GameEntry.UI`、`GameEntry.Event` 等静态属性；`GameEntry.Custom.cs` 的 `InitCustomComponents()` 是业务自定义组件的扩展点 |

### Helper 机制

核心层的 Manager 只依赖接口（如 `IResourceHelper`、`ILogHelper`），适配层提供 Godot 实现。组件在 `_Ready` 中按 `[Export]` 枚举反射创建 Helper：

```csharp
string typeName = $"GodotGameFramework.{m_XxxHelperType}";   // 枚举值即类名
var type  = Utility.Assembly.GetType(typeName);
var helper = Activator.CreateInstance(type) as XxxHelperBase;
```

- Helper 类型枚举集中在 `GodotGameFramework/Base/HelperTypeEnums.cs`，在 Inspector 下拉选择。
- 需要场景树能力的 Helper（`UIFormHelper`、`SoundAgentHelper`、`EntityGroupHelper` 等）继承 `Node` 并 `AddChild` 到组件节点下；纯逻辑 Helper（Log/Json/Text/Compression/Config…）只是普通对象。
- 自定义 Helper：写一个继承对应 `XxxHelperBase` 的类（命名空间 `GodotGameFramework`），在枚举中新增同名值，然后在 Inspector 选择即可。

## 初始化时序

主场景 `MainGame/Scene/GameEntry.tscn`：

```
GameEntry (Node3D, GameMain.GameEntry)
├── SceneRoot (Node3D)            # additive 场景的统一挂载点
└── GameFramework (Node)
    ├── BaseComponent             # 1. 最先：注入 Log/Json/Text/Compression 全局 Helper
    ├── ReferencePoolComponent
    ├── ObjectPoolComponent
    ├── EventComponent
    ├── ResourceComponent         # 必须早于下游组件（它们 _Ready 里取 ResourceComponent.Instance）
    ├── ConfigComponent
    ├── SettingComponent
    ├── FileSystemComponent
    ├── DataTableComponent
    ├── LocalizationComponent
    ├── EntityComponent           # [Export] EntityGroups（EntityGroupConfig 资源）
    ├── UIComponent               # [Export] UIGroupNames/Depths → 每组一个 CanvasLayer
    ├── SoundComponent            # [Export] 声音组名/Agent 数/音量
    ├── SceneComponent
    ├── NetworkComponent
    ├── DownloadComponent
    ├── WebRequestComponent
    └── ProcedureComponent        # [Export] 可用流程类型名 + 入口流程
```

Godot 的 `_Ready` **自底向上**执行（子先于父、兄弟按树序），因此：

1. `BaseComponent._Ready` 最先运行，装配全局 Helper；
2. 各组件依次 `_Ready`：注册自身 → `GameFrameworkEntry.GetModule<IXxxManager>()` → 注入依赖（对象池、资源管理器）→ 反射创建 Helper → 按 Inspector 配置注册组；
3. 根节点 `GameMain.GameEntry._Ready` 最后运行：`InitBuiltinComponents()` → `InitCustomComponents()` → `Procedure.StartProcedures()`（反射实例化所有流程并启动入口流程）。

> 在 `GameEntry.tscn` 中调整组件节点时，**不要破坏上述顺序**。

## 主循环与关闭

- `BaseComponent._Process(delta)` → `GameFrameworkEntry.Update(delta, delta)`：驱动所有核心层 Manager 每帧轮询——事件分发（`Fire` 延迟事件）、异步资源加载轮询、网络/下载心跳等都依赖它。
- `BaseComponent._ExitTree()` → `GameFrameworkEntry.Shutdown()`：逆序关闭模块并 `ReferencePool.ClearAll()`。
- `BaseComponent` 还提供 `GameSpeed`（映射 `Engine.TimeScale`）、`PauseGame/ResumeGame`、`RunInBackground`、`NeverSleep` 等全局开关。

## Resource 模块的特殊性

Unity 原版的 `ResourceManager` 基于 AssetBundle，不适用于 Godot，因此适配层**完全重写**：

- `GodotResourceManager : GameFrameworkModule, IResourceManager`（`GodotGameFramework/Resource/GodotResourceManager.cs`），由 `ResourceComponent` 创建并 `GameFrameworkEntry.RegisterModule` 注册，覆盖默认实现。
- 异步加载：`ResourceLoader.LoadThreadedRequest` + 每帧 `LoadThreadedGetStatus` 轮询（由 `GodotLoadResourceAgentHelper` 状态机驱动），多 Agent 并发，数量由 `ResourceComponent.AgentCount` 决定。
- 缓存：`Dictionary<string, WeakReference<GodotObject>>`，命中直接回调成功。
- 场景：`LoadScene` 加载 `PackedScene` 后 `Instantiate()` 挂到 `SceneRoot`（**additive**，非 `ChangeSceneToFile`），`UnloadScene` 对应 `QueueFree`。
- 资源模式：`Package`（只读 `res://`，启动自动 `InitResources`）/ `Updatable`（优先 `user://` 回退 `res://`）/ `UpdatableWhilePlaying`；热更通过 `ApplyResources` → `ProjectSettings.LoadResourcePack(.pck)`。

## 线程模型

- 框架回调（`Fire` 的事件、资源/二进制加载完成回调）统一在主线程分发。
- 网络、下载、WebRequest、`LoadBinary` 等使用 `HttpClient` / `Task.Run` 的模块，回调必须经 `MainThreadUtility.RunOnMainThread(action)`（内部 `Callable.From(action).CallDeferred()`）回到主线程后才能操作场景树。
- `EventComponent.Fire` 线程安全（事件入队、下一帧分发）；`FireNow` 立即同步分发，非线程安全。

## 日志与条件编译

业务代码使用 `GodotGameFramework.Utility.Log` 静态门面（避免与 `GameFramework.Log` / `Godot.GD` 命名冲突）。`Log.Debug/Info/Warning/Error` 由 `[Conditional("ENABLE_LOG")]` 等宏控制，Release 构建未定义宏时会被编译剔除；`Log.Fatal` 始终输出。底层实现为 `GodotLogHelper`（`GD.Print` / `PushWarning` / `PushError`）。
