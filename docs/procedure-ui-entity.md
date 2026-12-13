# 流程、UI 与实体开发指南

本文是业务侧最常用的三个系统的开发指南。模块 API 总览见 [modules.md](modules.md)。

## 一、流程（Procedure）

流程 = 基于 FSM 的游戏状态编排。核心层提供 `GameFramework.Procedure.ProcedureBase`（继承 `FsmState<IProcedureManager>`），游戏层在其上建立了三级基类：

```
GameFramework.Procedure.ProcedureBase
└── GameMain.ProcedureBase（abstract）         # UseNativeDialog + 生成的 ProcedureEnum / ChangeToTargetProcedure
    ├── ProcedureLaunch                        # 启动：语言/音量初始化
    ├── ProcedureSplash                        # Splash 占位
    ├── ProcedurePreload                       # 预加载全部数据表（DataTableNames.Items）
    ├── ProcedureChangeScene                   # 切场景中转流程
    └── GameMain.ProcedureFlowBase（abstract） # 业务流程基类
        ├── ProcedureMenu   [ProcedureMeta(1, "菜单流程")]
        └── ProcedureMain   [ProcedureMeta(2, "主流程")]
```

启动链：`Launch → Splash → Preload → ChangeScene → Menu`。流程类型名配置在主场景 `ProcedureComponent` 的 `Available Procedure Type Names` 中，由组件反射实例化。

### 业务流程的切换约定（重要）

业务代码**不允许**直接调用场景加载 API，也不允许直接 `ChangeState` 到业务流程。统一使用 `ProcedureFlowBase` 提供的方法：

```csharp
// 在 ProcedureFlowBase 派生类中：
StartGame(ProcedureEnum.主流程);                       // 切流程（不带场景）
StartGame(ProcedureEnum.主流程, SceneEnum.菜单场景);    // 切流程 + 切场景（场景名从 DRScene 查表）
BackToMenu();                                          // 返回菜单
BackToMenuAndOpenUI(UIFormEnum.主界面);                // 返回菜单并打开指定界面
```

内部机制：

1. `StartGame` 只记录意图（目标流程 Id、场景名、LevelId、待打开 UI 列表），置标志位；
2. 下一帧 `OnUpdate` 把意图写入 FSM 数据槽（`NextProcedureId` / `NextSceneName` / `LevelId` / `WillOpenUIKey`），然后 `ChangeState<ProcedureChangeScene>`；
3. `ProcedureChangeScene` 卸载所有已加载场景 → 按需加载目标场景（additive 挂到 `SceneRoot`）→ 成功后经 `ChangeToTargetProcedure` 进入目标流程；
4. 目标流程 `OnEnter` 中 `OpenUIFromData()` 打开上一流程请求的界面。

> 注意：`StartGame` **延迟一帧生效**，调用方不要期望同步完成。

### 新增流程

1. 新建类继承 `ProcedureFlowBase`，标注 `[ProcedureMeta(id, "名称")]`（id 唯一、名称用中文也可，特性与类声明保持紧邻——脚手架用正则扫描）；
2. 运行 `dotnet run --project Tools/ProcedureScaffolder -- regenerate --root .`，自动更新：
   - `ProcedureBase.cs` 中 `// <procedure-enum>` 区的 `ProcedureEnum`；
   - `// <procedure-switch>` 区的 `ChangeToTargetProcedure` switch；
   - `MainGame/Scene/GameEntry.tscn` 中 `ProcedureComponent` 的可用流程列表（只增不减）。
3. 若需新场景：在 Excel 的 `Scene` 表加行并重新生成数据表（见 [datatable.md](datatable.md)），场景文件放入 `MainGame/Scene/`。

生成区（`// <procedure-enum>` / `// <procedure-switch>` 标记之间）**不要手改**。

## 二、UI

### 界面制作约定

- 界面是独立的 `PackedScene`，**根节点必须是 `Control`，且直接挂 `UIFormLogic` 派生脚本**——因为界面内部节点引用靠编辑器拖拽绑定到脚本上。
- 存放路径遵循 `AssetUtility.GetUIFormAsset` 约定：`res://MainGame/UI/UIForms/{AssetName}.tscn`。
- 界面归属某个 UI 组；组 = 一个 `CanvasLayer`，`Layer` 由组深度决定。当前配置的组：`Background(0) / Common(1) / Dialog(2) / Guide(3) / Tip(4)`（在主场景 `UIComponent` 上配置）。

### 界面逻辑基类

`UIFormLogic : Control, IUIForm`（`GodotGameFramework/UI/UIFormLogic.cs`），显式实现 `IUIForm` 生命周期并自动处理 `Show()/Hide()`，业务侧重写 protected 虚方法：

```csharp
protected override void OnInit(object userData) { }
protected override void OnOpen(object userData) { }   // userData 来自 OpenUIForm 调用方
protected override void OnClose(bool isShutdown, object userData) { }
protected override void OnPause() { }                 // 被覆盖时暂停（PauseCoveredUIForm）
protected override void OnResume() { }
protected override void OnUpdate(float elapseSeconds, float realElapseSeconds) { }
```

`OnDepthChanged` 默认把组内深度映射到 `ZIndex`。

### 打开 / 关闭界面

业务侧统一走 `UIExtension`（`MainGame/Scripts/UI/UIExtension.cs`），按 `UIForm` 数据表读取资源名、UI 组、是否暂停被覆盖界面：

```csharp
// UIForm 表：Id | Name | AssetName | UIGroupName | AllowMultiInstance | PauseCoveredUIForm
int serialId = GameEntry.UI.OpenUIForm(UIFormEnum.主界面, this);
GameEntry.UI.CloseUIForm(serialId);
```

直接使用 `UIComponent` 的重载（指定资源路径和组名）也可以，但要自行保证组名存在于场景配置中。

### 已知缺口

当前 `UIForm` 表配了 `MenuForm`（组 `Default`），但 `MainGame/UI/UIForms/MenuForm.tscn` 尚未创建，且场景中没有名为 `Default` 的 UI 组——首次接入时请补齐场景/组配置，或把表中组名改为已配置的组。

## 三、实体（Entity）

实体系统管理游戏中的动态物件（角色、道具、特效等），带对象池复用。

### 核心类

| 类 | 说明 |
|---|---|
| `EntityLogic : Node, IEntity` | 实体逻辑基类。继承 `Node`（非 `Control`），可挂任意可视节点；生命周期：`OnInit/OnShow/OnHide/OnRecycle/OnUpdate/OnAttached/OnDetached/...` |
| `EntityData : IReference` | 实体数据基类（Id/TypeId/Position/Rotation），引用池管理；`OnHide` 时自动 `ReleaseData()` 回收 |
| `EntityComponent` | 组件，封装 `IEntityManager`，`[Export] EntityGroups` 配置实体组（`EntityGroupConfig` 是 `[GlobalClass] Resource`，含组名与对象池参数） |

实体实例化后挂在 `EntityComponent` 下对应组的容器节点（`EntityGroup_{组名}`）中。`EntityLogic.Visible` 会自动同步到实体根节点（`Node3D` / `CanvasItem`）。

### 使用示例

```csharp
// 1. 定义数据（引用池对象）
public sealed class CattyData : EntityData { /* ... */ }

// 2. 显示实体（DREntity 表提供资源名）
var data = ReferencePool.Acquire<CattyData>();
data.Id = 10001;
data.Position = new Vector3(0, 0, 0);
GameEntry.Entity.ShowEntity(data.Id, "res://MainGame/Entities/Catty.tscn", "Character", userData: data);

// 3. 隐藏 / 查询
GameEntry.Entity.HideEntity(data.Id);
```

`EntityLogic` 还提供 `DelayHide(seconds)`、`DelaySetVisibleFalse(seconds)`、`RunDelayed(...)`（基于 `SceneTreeTimer` + generation 计数，等价于 Unity 的协程 + StopAllCoroutines 语义）。

实体 PackedScene 的根节点应挂 `EntityLogic` 派生脚本；若根节点没有，`EntityHelper` 会递归查找第一个 `EntityLogic` 子节点。
