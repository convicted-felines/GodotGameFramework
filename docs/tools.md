# 工具链

项目自带两个独立 .NET 8 命令行工具和一个 Godot 编辑器插件。工具项目与游戏工程完全隔离（`Framework.csproj` 已 `<Compile Remove="Tools\**" />`）。

## DataTableGenerator（数据表生成器）

位置：`Tools/DataTableGenerator/`，`Microsoft.NET.Sdk` 控制台项目，依赖 `DocumentFormat.OpenXml 3.1.0`。

- `Program.cs`：命令行入口
- `DataTableGenerator.cs`：Excel 导出 / TSV→bytes / TSV→C# / DataTableNames 生成
- `DataTableProcessor.cs`：TSV 解析与二进制写出核心
- `DataTableProcessor.*Processor.cs`：各数据类型处理器（反射自动注册）

### 命令

| 命令 | 作用 |
|---|---|
| `excel-all [--excel <dir>] [--text <dir>]` | 导出 Excel 目录下所有 `.xlsx/.xlsm` 的**全部 Sheet** 为 TSV（含 `_` 前缀表；同名 Sheet 跨工作簿时输出 `<Sheet>_<文件名>.txt` 去重） |
| `excel <excel_file> [--text <dir>]` | 导出单个 Excel 文件的所有 Sheet |
| `generate [--names a,b,c] [--names-file <f>]` | 按规则把 TSV 生成 `.bytes` + `DR*.cs`，并更新 `DataTableNames.cs` |
| `bytes [--text <dir>] [--bytes <dir>]` | 只生成 `.bytes` + 更新清单 |
| `code [--text <dir>] [--code <dir>] [--namespace <ns>]` | 只生成 C# 代码 + 更新清单 |
| `all [--root <dir>]` | 一键：Excel→TSV→bytes+代码+清单 |
| 无参数 | 打印用法 |

全局选项（路径均可相对 `--root`）：

```
--root <dir>         项目根（默认当前目录）
--excel <dir>        MainGame/DataTables/Excel
--text <dir>         MainGame/DataTables/Text
--bytes <dir>        MainGame/DataTables/Bytes
--code <dir>         MainGame/Scripts/DataTable
--names-file <file>  MainGame/DataTables/DataTableNames.txt
--namespace <ns>     GameMain
```

### 示例

```bash
# 先编译（Release）
dotnet build Tools/DataTableGenerator/DataTableGenerator.csproj -c Release

# 一键全流程
dotnet run --project Tools/DataTableGenerator --no-build -c Release -- all --root .

# 分步
dotnet run --project Tools/DataTableGenerator --no-build -c Release -- excel-all --root .
dotnet run --project Tools/DataTableGenerator --no-build -c Release -- generate --root .

# 只生成指定表
dotnet run --project Tools/DataTableGenerator --no-build -c Release -- generate --names Scene,Entity --root .

# 批处理封装
Tools/GenerateDataTables.bat   # build + excel-all + generate
Tools/ExportDataTables.bat     # build + excel-all
```

`generate` 只处理"Excel 中存在同名 Sheet 且表名不以 `_` 开头"的 TSV，孤立 txt 会跳过并打印警告——所以请先跑 `excel-all` 并保证 Excel 可读。

## ProcedureScaffolder（流程脚手架）

位置：`Tools/ProcedureScaffolder/`，独立控制台项目。

扫描流程目录中所有带 `[ProcedureMeta(id, "名称")]` 的类，反向同步三处：

1. `ProcedureBase.cs` 的 `// <procedure-enum>` 区：重写 `ProcedureEnum`（`Unknown = 0` + 各流程，按 Id 排序）；
2. `// <procedure-switch>` 区：重写 `ChangeToTargetProcedure` 的 switch；
3. `MainGame/Scene/GameEntry.tscn` 中 `ProcedureComponent` 的可用流程列表（**只增不减**）。

```bash
dotnet run --project Tools/ProcedureScaffolder -- regenerate --root .

# 自定义路径/命名空间
dotnet run --project Tools/ProcedureScaffolder -- regenerate \
  --root . --namespace GameMain \
  --procedure-dir MainGame/Scripts/Procedure \
  --base-file MainGame/Scripts/Procedure/ProcedureBase.cs \
  --scene-file MainGame/Scene/GameEntry.tscn
```

行为要点：

- 命令只有 `regenerate`（省略时默认）。
- 扫描用正则匹配 `[ProcedureMeta(...)] public class Xxx`，**特性与类声明保持紧邻**。
- 重复 Id / 重复名称会报错退出且不写文件。
- 找不到标记区报错；场景文件缺失仅警告并跳过同步。
- 写回 UTF-8 无 BOM，跟随源文件 CRLF/LF 风格。
- 没有配套 .bat / 编辑器菜单，需手动 `dotnet run`。

## DataTableTools（Godot 编辑器插件）

位置：`addons/DataTableTools/`，已在 `project.godot` 启用。把 DataTableGenerator 包装成编辑器菜单：

- 菜单：「工具 → DataTables」→ `A.Excel导出数据表文本`（`excel-all`）/ `B.生成数据表代码和byte文件`（`generate`）/ `一键导出并生成`（`all`）。
- 执行流程：`dotnet build -c Release` → 运行生成的 exe（`--root` 传项目根）→ 成功后 `ResourceFilesystem.Scan()` 刷新，Output 面板打印完整日志。
- 代码带 `#if TOOLS`，仅编辑器编译；**修改插件代码后需重新构建并重启编辑器**。
