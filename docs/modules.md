# 功能模块参考

按模块列出适配层组件、Helper 与常用 API。所有组件继承 `GameFrameworkComponent : Node`，在主场景 `GameEntry.tscn` 的 `GameFramework` 节点下配置；业务代码通过 `GameMain.GameEntry.Xxx` 静态属性访问。

流程（Procedure）、UI、Entity 三个系统另有专文：[procedure-ui-entity.md](procedure-ui-entity.md)。

## Base（BaseComponent）

`GodotGameFramework/Base/BaseComponent.cs` —— 框架核心节点，必须最先初始化。

- Inspector：`GameSpeed`（→ `Engine.TimeScale`）、`RunInBackground`、`NeverSleep`、四个 Helper 枚举（Log/Json/Text/Compression）。
- 职责：注入全局 Helper；`_Process` 驱动 `GameFrameworkEntry.Update`；`_ExitTree` 驱动 `Shutdown`。
- API：`PauseGame()` / `ResumeGame()` / `ResetNormalGameSpeed()` / `IsGamePaused`。

## Event（EventComponent）

`GodotGameFramework/Event/EventComponent.cs` —— 游戏事件（订阅/发布）。

```csharp
GameEntry.Event.Subscribe(MyEvent.EventId, OnMyEvent);
int id = GameEntry.Event.Fire(this, myEventArgs);   // 入队，下一帧分发（线程安全）
GameEntry.Event.FireNow(this, myEventArgs);          // 立即同步分发（非线程安全）
GameEntry.Event.Unsubscribe(MyEvent.EventId, OnMyEvent);
```

自定义事件：继承 `GameEventArgs`，用 `ReferencePool.Acquire` 创建、`Clear()` 重置，事件 Id 约定从 10000 起。完整示例见 `MainGame/Scripts/Tests/EventTest.cs`。

## Resource（ResourceComponent）

`GodotGameFramework/Resource/ResourceComponent.cs` + `GodotResourceManager.cs` —— 资源异步加载（重写实现，见 [architecture.md](architecture.md#resource-模块的特殊性)）。

- Inspector：`ResourceMode`（Package / Updatable / UpdatableWhilePlaying）、`AgentCount`、`SceneRootPath`、`UpdatePrefixUri`、Helper 枚举。
- API：`LoadAsset` / `LoadScene` / `UnloadScene` / `LoadBinary` / `LoadBinaryFromFileSystem` / `UpdateResources` / `ApplyResources`（热更 .pck）。

```csharp
GameEntry.Resource.LoadAsset("res://Prefabs/Hero.tscn", new LoadAssetCallbacks(
    (name, asset, duration, userData) => AddChild(((PackedScene)asset).Instantiate()),
    (name, status, msg, userData) => Log.Error($"Load failed: {msg}")));
```

## Scene（SceneComponent）

`GodotGameFramework/Scene/SceneComponent.cs` —— 场景管理，底层走 `IResourceManager` 的 additive 加载（实例化挂到 `SceneRoot`）。业务侧一般不直接调用，而是由 `ProcedureChangeScene` 流程使用（`LoadSceneSuccess/Failure/Update` 事件）。

## UI（UIComponent）

`GodotGameFramework/UI/UIComponent.cs` —— 界面管理。UI 组 = `CanvasLayer`（`UIGroupHelper : CanvasLayer`，深度映射 `Layer`）。

- Inspector：`UIGroupNames[]` / `UIGroupDepths[]` / UI 对象池参数 / Helper 枚举。
- API：`OpenUIForm(...)`（多重重载）/ `CloseUIForm` / `CloseAllLoadedUIForms` / `RefocusUIForm` / `HasUIForm` / `GetUIForm`；事件 `OpenUIFormSuccess/Failure/Update/DependencyAsset`、`CloseUIFormComplete`。
- 界面基类 `UIFormLogic` 与业务扩展 `UIExtension.OpenUIForm(UIFormEnum, userData)` 见专文。

## Entity（EntityComponent）

`GodotGameFramework/Entity/EntityComponent.cs` —— 实体管理，带对象池。

- Inspector：`EntityGroups`（`EntityGroupConfig[]`，`[GlobalClass] Resource`：组名 + 对象池参数）。
- API：`ShowEntity` / `HideEntity` / `HideAllLoadedEntities` / `AttachEntity` / `DetachEntity` / `GetEntity` / `IsLoadingEntity`；事件 `ShowEntitySuccess/Failure/...`、`HideEntityComplete`。
- 基类 `EntityLogic` / `EntityData` 用法见专文。

## Sound（SoundComponent）

`GodotGameFramework/Sound/SoundComponent.cs` —— 音频管理。

- Inspector 并行数组：`SoundGroupNames` / `SoundGroupAgentCounts` / `SoundGroupAvoidBeingReplaced` / `SoundGroupMutes` / `SoundGroupVolumes`（当前：Music×1、Sound×4、UISound×4）。
- Agent（`SoundAgentHelper`）懒创建 `AudioStreamPlayer`（2D）或 `AudioStreamPlayer3D`（`SpatialBlend > 0`），Tween 淡入淡出，音量 dB 转换，支持 WAV/OGG/MP3 循环。

```csharp
int serialId = GameEntry.Sound.PlaySound("res://Audio/bgm.ogg", "Music");
GameEntry.Sound.StopSound(serialId, fadeOutSeconds: 1f);
```

## DataTable（DataTableComponent）

`GodotGameFramework/DataTable/DataTableComponent.cs` —— 数据表（运行时只读 `.bytes`）。业务侧通过扩展方法使用：

```csharp
GameEntry.DataTable.LoadDataTable("Scene");            // DataTableExtension：反射 DRScene 并加载对应 bytes
DRScene row = GameEntry.DataTable.GetDataRow<DRScene>((int)SceneEnum.菜单场景);
```

数据管线详见 [datatable.md](datatable.md)。

## Config（ConfigComponent）

`GodotGameFramework/Config/ConfigComponent.cs` —— 全局只读配置，`DefaultConfigHelper` 支持 TSV（`Key\tValue`，`#` 注释）与 JSON 扁平对象。

```csharp
GameEntry.Config.LoadConfig("res://Configs/game.json");
int maxLevel = GameEntry.Config.GetInt("MaxLevel");
string addr  = GameEntry.Config.GetString("ServerAddr", "localhost");
```

## Setting（SettingComponent）

`GodotGameFramework/Setting/SettingComponent.cs` —— 玩家持久化设置，`DefaultSettingHelper` 用 Godot `ConfigFile` 存到 `user://settings.cfg`；`_Ready` 自动加载、`_ExitTree` 自动保存。

```csharp
GameEntry.Setting.SetInt("MusicVolume", 80);
int vol = GameEntry.Setting.GetInt("MusicVolume", 100);
GameEntry.Setting.Save();
```

## Localization（LocalizationComponent）

`GodotGameFramework/Localization/LocalizationComponent.cs` —— 本地化。`GodotLocalizationHelper` 负责系统语言映射；`DefaultLocalizationDataProviderHelper` 解析 TSV / JSON 字典。Inspector 可配置语言与字典路径。

## ObjectPool / ReferencePool

- `ObjectPoolComponent`：封装 `IObjectPoolManager`，配置容量/过期时间/检查间隔。用法示例见 `MainGame/Scripts/Tests/ObjectPoolTest.cs`。
- `ReferencePoolComponent`：代理静态 `ReferencePool`（`Acquire/Release/Add/ClearAll`），`EnableStrictCheck` 可在 Inspector 开启严格检查。示例见 `ReferencePoolTest.cs`。

## Network / Download / WebRequest

| 组件 | Helper | 说明 |
|---|---|---|
| `NetworkComponent` | `DefaultNetworkChannelHelper`（4 字节大端长度前缀协议，可继承扩展） | TCP 长连接、心跳、粘包处理 |
| `DownloadComponent` | `HttpDownloadAgentHelper`（HttpClient + Range） | 下载管理、断点续传、速度统计 |
| `WebRequestComponent` | `HttpWebRequestAgentHelper`（HttpClient） | HTTP GET/POST 短连接，可配并发数与超时 |

所有回调均经 `MainThreadUtility` 回到主线程。

## FileSystem（FileSystemComponent）

`GodotGameFramework/FileSystem/FileSystemComponent.cs` —— 虚拟文件系统包（`.vfs`）管理。`GodotFileSystemStream` 把 `user://`/`res://` 解析为绝对路径后用 `System.IO.FileStream` 操作。

```csharp
IFileSystem vfs = GameEntry.FileSystem.CreateFileSystem("user://data.vfs",
    FileSystemAccess.ReadWrite, maxFileCount: 128, maxBlockCount: 256);
vfs.WriteFile("greeting.txt", bytes);
IFileSystem loaded = GameEntry.FileSystem.LoadFileSystem("user://data.vfs", FileSystemAccess.Read);
byte[] result = loaded.ReadFile("greeting.txt");
```

## Utility（无组件）

`GodotGameFramework/Utility/`：

| 类 | 说明 |
|---|---|
| `Log` | 静态日志门面（`Log.Info/Debug/Warning/Error/Fatal`），受 `ENABLE_LOG` 等宏条件编译 |
| `MainThreadUtility` | `RunOnMainThread(Action)`，异步回调回主线程的唯一途径 |
| `DefaultJsonHelper` | `Utility.Json`：`System.Text.Json`（`PropertyNameCaseInsensitive`） |
| `DefaultTextHelper` | `Utility.Text.Format(...)`：`string.Format`，1~16 参重载 |
| `DefaultCompressionHelper` | `Utility.Compression`：`DeflateStream` 压缩/解压 |

核心层 `GameFramework/Utility/` 另有 `Assembly / Converter / Marshal / Path / Random / Verifier / Encryption` 等引擎无关工具。

## Variable（Var*）

`GodotGameFramework/Variable/Var*.cs`（约 20 个）：`VarInt32 : Variable<int>` 等基础类型包装，带引用池获取与隐式转换，主要用于 FSM 数据槽（如流程切换时写 `VarInt32` / `VarString` / `VarInt32Array`）。

## 待完成

- Debugger 调试器窗口（用 Godot `Control` 实现 `IDebuggerWindow`，编辑器内叠层显示）。
