#if TOOLS
using Godot;
using GodotGameFramework.Editor.DataTableTools;

namespace GodotGameFramework.Editor
{
    /// <summary>
    /// 配置表编辑器菜单，对应 Unity 的 DataTables/A 与 DataTables/B。
    /// 入口：编辑器顶部菜单栏「工具」→「DataTables」（与「场景/项目/调试」同级）。
    /// 注意：C# 插件代码改动后需要重新构建并重启编辑器才会生效。
    /// </summary>
    [Tool]
    public partial class DataTableToolsPlugin : EditorPlugin
    {
        private const string SubmenuName = "DataTablesMenu";

        private const int IdExportExcel = 0;
        private const int IdGenerate = 1;
        private const int IdAll = 2;

        private PopupMenu _submenu;

        public override void _EnterTree()
        {
            _submenu = new PopupMenu { Name = SubmenuName };
            _submenu.AddItem("A.Excel导出数据表文本", IdExportExcel);
            _submenu.AddItem("B.生成数据表代码和byte文件", IdGenerate);
            _submenu.AddItem("一键导出并生成", IdAll);
            _submenu.IdPressed += OnMenuIdPressed;

            PopupMenu toolsMenu = EditorToolsMenu.GetOrCreate();
            if (toolsMenu == null)
            {
                _submenu.QueueFree();
                _submenu = null;
                return;
            }

            toolsMenu.AddChild(_submenu);
            toolsMenu.AddSubmenuItem("DataTables", SubmenuName);
            GD.Print("[DataTableTools] 菜单已注册：工具 → DataTables");
        }

        public override void _ExitTree()
        {
            PopupMenu toolsMenu = EditorToolsMenu.GetExisting();
            if (toolsMenu != null)
            {
                for (int i = toolsMenu.GetItemCount() - 1; i >= 0; i--)
                {
                    if (toolsMenu.GetItemSubmenu(i) == SubmenuName)
                    {
                        toolsMenu.RemoveItem(i);
                    }
                }
            }

            if (_submenu != null && IsInstanceValid(_submenu))
            {
                _submenu.IdPressed -= OnMenuIdPressed;
                _submenu.GetParent()?.RemoveChild(_submenu);
                _submenu.QueueFree();
            }
            _submenu = null;

            EditorToolsMenu.ReleaseIfEmpty();
        }

        private void OnMenuIdPressed(long id)
        {
            switch (id)
            {
                case IdExportExcel:
                    ExportExcelToText();
                    break;
                case IdGenerate:
                    GenerateDataTables();
                    break;
                case IdAll:
                    ExportAndGenerateAll();
                    break;
            }
        }

        private void ExportExcelToText()
        {
            RunTool("excel-all", "Excel 导出完成");
        }

        private void GenerateDataTables()
        {
            RunTool("generate", "数据表生成完成");
        }

        private void ExportAndGenerateAll()
        {
            RunTool("all", "一键导出并生成完成");
        }

        private void RunTool(string command, string doneMessage)
        {
            string projectRoot = ProjectSettings.GlobalizePath("res://");
            string log = DataTableToolRunner.Run(projectRoot, command, out bool success);

            GD.Print(log);

            if (success)
            {
                EditorInterface.Singleton.GetResourceFilesystem().Scan();
                GD.Print($"[DataTableTools] {doneMessage}");
            }
            else
            {
                GD.PrintErr($"[DataTableTools] 操作失败，请查看上方日志。");
            }
        }
    }
}
#endif
