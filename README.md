# GodotGameFramework

将 [Unity GameFramework](https://github.com/EllanJiang/GameFramework)（EllanJiang）移植到 **Godot 4.7（C# / .NET 8）** 的完整游戏框架，包含数据表、流程、UI、实体、资源、事件、网络等游戏开发常用模块。

## 环境要求

- Godot **4.7** .NET 版（`Godot.NET.Sdk/4.7.2`）
- .NET SDK **8.0+**（Android 导出目标为 net9.0）

## 项目结构

```
├── GameFramework/          # 核心层：纯 C# 类库，引擎无关（Fsm/事件/对象池/数据表等 Manager）
├── GodotGameFramework/     # 适配层：把核心层接口对接到 Godot（组件 = Node，Helper = 平台实现）
├── MainGame/               # 游戏层：入口场景、流程、数据表、UI、测试示例
│   ├── Scene/              # GameEntry.tscn（主场景）、Menu.tscn
│   ├── Scripts/            # Base / Procedure / UI / DataTable / Utility / Tests
│   └── DataTables/         # Excel（源）→ Text（TSV）→ Bytes（运行时二进制）
├── Tools/
│   ├── DataTableGenerator/ # 数据表命令行工具（Excel→TSV→bytes+C# 代码）
│   ├── ProcedureScaffolder/# 流程脚手架（自动生成流程枚举与跳转代码）
│   └── *.bat               # 上述工具的批处理封装
└── addons/DataTableTools/  # Godot 编辑器插件：菜单栏一键执行数据表工具
```

架构上分为三层：游戏层（`MainGame`）→ 适配层（`GodotGameFramework`）→ 核心层（`GameFramework`）。核心层不含任何引擎 API，所有 Godot 相关实现都在适配层通过实现接口完成。详见 [docs/architecture.md](docs/architecture.md)。

## 快速开始

1. 用 Godot 4.7 .NET 版打开本目录（`project.godot`）。
2. 构建：`dotnet build Framework.sln`，或在编辑器中构建。
3. 运行主场景 `MainGame/Scene/GameEntry.tscn`：框架组件全部挂在该场景的 `GameFramework` 节点下，启动后自动执行流程链 `ProcedureLaunch → Splash → Preload → ChangeScene → Menu`。
4. 想快速了解各组件用法，打开独立测试场景 `MainGame/Scripts/Tests/TestScene.tscn`，在根节点 `TestRunner` 的 Inspector 里切换 `Module`（Event / Fsm / ObjectPool / ReferencePool / DataNode / Setting），运行后查看 Output 面板。

## 常用工作流

### 改配置表（数据表管线）

编辑 `MainGame/DataTables/Excel/DataTable.xlsm` 后，任选其一：

- 编辑器菜单：**工具 → DataTables → 一键导出并生成**；
- 命令行：`Tools/GenerateDataTables.bat`（等价于 `excel-all` + `generate`）。

会产出 TSV 文本、运行时 `.bytes` 和 `DR*.cs` 强类型行类。详见 [docs/datatable.md](docs/datatable.md)。

### 新增游戏流程

在 `MainGame/Scripts/Procedure/` 新建继承 `ProcedureFlowBase` 的类并标注 `[ProcedureMeta(id, "名称")]`，然后运行：

```bash
dotnet run --project Tools/ProcedureScaffolder -- regenerate --root .
```

脚手架会自动更新流程枚举、跳转 switch 和主场景的可用流程列表。详见 [docs/procedure-ui-entity.md](docs/procedure-ui-entity.md)。

## 文档索引

| 文档 | 内容 |
|---|---|
| [AGENTS.md](AGENTS.md) | **给 AI 助手的项目速查**：架构事实、硬约定、常见任务菜谱、已知坑 |
| [docs/architecture.md](docs/architecture.md) | 三层架构、组件机制、初始化时序、Helper 机制、线程模型 |
| [docs/modules.md](docs/modules.md) | 全部功能模块参考（组件 / Helper / 核心 API / 示例） |
| [docs/procedure-ui-entity.md](docs/procedure-ui-entity.md) | 流程、UI、实体三大业务系统的开发指南 |
| [docs/datatable.md](docs/datatable.md) | 数据表管线：Excel→TSV→bytes→C#，格式与生成规则 |
| [docs/tools.md](docs/tools.md) | DataTableGenerator / ProcedureScaffolder / 编辑器插件用法 |
| [GameFramework/MIGRATION.md](GameFramework/MIGRATION.md) | Unity → Godot 的迁移记录与逐模块移植说明（历史文档） |
