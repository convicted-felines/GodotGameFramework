# 数据表管线

数据表工作流：**Excel（策划源）→ TSV（可读中间文本）→ .bytes（运行时二进制）+ DR\*.cs（强类型行类）**。

```
MainGame/DataTables
├── Excel/DataTable.xlsm    # 策划源：单一工作簿，每个 Sheet 一张表
├── Text/*.txt              # TSV 中间文本（可读、可 diff、可手工修）
└── Bytes/*.bytes           # 运行时二进制（游戏只加载这个）

MainGame/Scripts/DataTable
├── DR*.cs                  # 自动生成的行类（IDataRow），请勿手改
├── DataTableNames.cs       # 自动生成的表名清单，ProcedurePreload 据此预加载
└── DataTableExtension.cs   # LoadDataTable / GetDataRow 扩展方法（手写）
```

## 快速操作

- **编辑器**：菜单「工具 → DataTables」→ `A.Excel导出数据表文本` / `B.生成数据表代码和byte文件` / `一键导出并生成`（由 `addons/DataTableTools` 插件提供）。
- **命令行 / 批处理**：
  ```bash
  Tools/GenerateDataTables.bat    # build + excel-all + generate（一键）
  Tools/ExportDataTables.bat      # build + excel-all（只导出文本）
  ```

生成规则与全部命令行参数见 [tools.md](tools.md)。

## TSV 格式规范

以制表符分隔，**行号从 0 开始**（以 `Tools/DataTableGenerator/DataTableProcessor.cs` 为准）：

| 行 | 内容 | 说明 |
|---|---|---|
| 0 | 标题注释 | 如 `#\t场景配置表` |
| 1 | 列名 | 第 0 列固定为 `#`（注释列，不生成字段），如 `#\tId\tName\tAssetName` |
| 2 | 列类型 | `id / int / int32 / string / bool / float / long / short / byte / sbyte / uint / ulong / double / ushort`，以及 `#`/`comment`（注释列） |
| 3 | 列说明 | 策划备注 |
| 4+ | 数据行 | 首列以 `#` 开头的行视为注释行跳过 |

示例（`MainGame/DataTables/Text/Scene.txt`）：

```
#	场景配置表
#	Id		Name	AssetName
#	int		string	string
#	场景编号	策划备注	名称	资源名称
	1	游戏入口场景	入口场景	GameEntry
	2	菜单场景	菜单场景	Menu
```

> 注意：`GameFramework/MIGRATION.md` 中"第 2 行为默认值行"的描述已过时——当前实现不支持默认值行。

## 表的生效规则

- **Sheet 名 = 表名**；`_` 前缀的 Sheet（如 `_NewConfig`）只导出 TSV，不生成 bytes/代码/枚举，也不进 `DataTableNames`——适合草稿表。
- `generate` 只处理 **Excel 中存在同名 Sheet 且不以 `_` 开头** 的 txt；孤立 txt（Excel 里没有同名 Sheet）会被跳过。因此 CI/批处理应先跑 `excel-all`，并保证 Excel 文件可读（工具用 `FileShare.ReadWrite` 打开，Excel/WPS 同时打开也能读）。

## 生成代码规则

每张表生成 `GameMain.DR<表名> : IDataRow`（实现 `ParseDataRow(string)` 与 `ParseDataRow(byte[], int, int, object)`，运行时走二进制重载）：

- 注释列（第 0 列）跳过，不生成字段；`Id` 单独生成。
- **编号列合并成数组**：列名以数字结尾（`Item1 / Item2 / Item3`）合并为 `public T[] Items { get; }`。
- **枚举自动生成**：表同时含 `Id` 列和 `Name` 列时，生成 `public enum <表名>Enum : int`（`Unknown = 0` + 每行 `Name = Id`，首列备注作为 `/// <summary>`）。成员名必须是合法标识符（支持中文），非法/重复名跳过；没有 `Name` 列则不生成枚举。
- 同时重写 `DataTableNames.cs`（`Items` 数组按表名排序），`ProcedurePreload` 遍历它预加载全部表。

## 二进制格式

```
每行：[7-bit 编码的行字节长度][字段按列顺序序列化]
id/int/uint/long → Write7BitEncodedInt；bool → Write(bool)；
float → Write(float)；string → Write(string)（BinaryWriter 长度前缀 UTF-8）
```

读取端为 `DefaultDataProviderHelper`（`GodotGameFramework/DataTable/`），也支持直接解析 TSV 文本（调试用）。

## 运行时使用

```csharp
// 预加载（ProcedurePreload 已对 DataTableNames.Items 全量执行）
GameEntry.DataTable.LoadDataTable("Scene");

// 读取行（DataTableExtension 封装）
DRScene scene = GameEntry.DataTable.GetDataRow<DRScene>((int)SceneEnum.菜单场景);

// 直接使用组件 API
var table = GameEntry.DataTable.LoadDataTable<DRHero>("res://MainGame/DataTables/Bytes/Hero.bytes");
var hero = table[1001];
```

## 新增一张表

1. 在 `DataTable.xlsm` 新增 Sheet，按上方格式填表头（行 1~3）和数据；
2. 执行「一键导出并生成」（或 `GenerateDataTables.bat`）；
3. 得到 `DR<表名>.cs`、`.bytes`，表名自动进入 `DataTableNames.Items` 随启动预加载；
4. 若表含 `Name` 列，可直接用生成的 `<表名>Enum` 作为行 Id。
