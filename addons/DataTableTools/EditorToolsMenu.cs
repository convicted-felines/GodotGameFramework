#if TOOLS
using Godot;

namespace GodotGameFramework.Editor
{
    /// <summary>
    /// 编辑器顶级「工具」菜单管理器，与「场景/项目/调试/编辑器/帮助」同级。
    /// 框架内所有编辑器工具统一挂到该菜单下。
    /// 用法（任意 EditorPlugin 内）：
    /// <code>
    /// public override void _EnterTree()
    /// {
    ///     PopupMenu tools = EditorToolsMenu.GetOrCreate();
    ///     tools?.AddItem("某工具");           // 或 AddSubmenuItem 挂子菜单
    /// }
    ///
    /// public override void _ExitTree()
    /// {
    ///     // 移除自己添加的条目后：
    ///     EditorToolsMenu.ReleaseIfEmpty();
    /// }
    /// </code>
    /// </summary>
    public static class EditorToolsMenu
    {
        private const string MenuName = "FrameworkToolsMenu";
        private const string MenuTitle = "工具";

        /// <summary>
        /// 获取顶级「工具」菜单，不存在时创建并插入到「帮助」菜单之前。
        /// 找不到编辑器主菜单栏时返回 null。
        /// </summary>
        public static PopupMenu GetOrCreate()
        {
            PopupMenu existing = GetExisting();
            if (existing != null)
            {
                return existing;
            }

            MenuBar menuBar = FindMenuBar();
            if (menuBar == null)
            {
                GD.PrintErr("[EditorToolsMenu] 未找到编辑器主菜单栏，菜单注册失败。");
                return null;
            }

            var menu = new PopupMenu
            {
                Name = MenuName,
                Title = MenuTitle
            };
            menuBar.AddChild(menu);

            // 尽量插到「帮助」菜单之前
            for (int i = 0; i < menuBar.GetChildCount(); i++)
            {
                if (menuBar.GetChild(i) is PopupMenu popup && popup != menu &&
                    (popup.Title == "帮助" || popup.Title == "Help"))
                {
                    menuBar.MoveChild(menu, i);
                    break;
                }
            }

            return menu;
        }

        /// <summary>
        /// 获取已存在的顶级「工具」菜单，不存在时返回 null（不会创建）。
        /// </summary>
        public static PopupMenu GetExisting()
        {
            MenuBar menuBar = FindMenuBar();
            return menuBar?.GetNodeOrNull<PopupMenu>(MenuName);
        }

        /// <summary>
        /// 当顶级「工具」菜单下已没有任何条目时将其移除（各工具在 _ExitTree 中调用）。
        /// </summary>
        public static void ReleaseIfEmpty()
        {
            PopupMenu menu = GetExisting();
            if (menu != null && menu.GetItemCount() == 0)
            {
                menu.GetParent()?.RemoveChild(menu);
                menu.QueueFree();
            }
        }

        private static MenuBar FindMenuBar()
        {
            return FindChildOfType<MenuBar>(EditorInterface.Singleton.GetBaseControl());
        }

        private static T FindChildOfType<T>(Node node) where T : Node
        {
            if (node is T typed)
            {
                return typed;
            }

            foreach (Node child in node.GetChildren())
            {
                T found = FindChildOfType<T>(child);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
#endif
