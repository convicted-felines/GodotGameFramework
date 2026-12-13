//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GameFramework;

namespace GameMain
{
    /// <summary>
    /// MainGame 资源路径约定。业务代码应通过此类获取路径，禁止硬编码 res:// 前缀。
    /// </summary>
    public static class AssetUtility
    {
        /// <summary>获取场景资源路径（如 "Menu" → "res://MainGame/Scene/Menu.tscn"）。</summary>
        public static string GetSceneAsset(string assetName)
        {
            return Utility.Text.Format("res://MainGame/Scene/{0}.tscn", assetName);
        }

        /// <summary>获取 UI 界面资源路径（如 "MenuForm" → "res://MainGame/UI/UIForms/MenuForm.tscn"）。</summary>
        public static string GetUIFormAsset(string assetName)
        {
            return Utility.Text.Format("res://MainGame/UI/UIForms/{0}.tscn", assetName);
        }

        public static string GetByteDataTableAsset(string assetName)
        {
            return Utility.Text.Format("res://MainGame/DataTables/Bytes/{0}.bytes", assetName);
        }

        public static string GetTextDataTableAsset(string assetName)
        {
            return Utility.Text.Format("res://MainGame/DataTables/Text/{0}.txt", assetName);
        }
    }
}
