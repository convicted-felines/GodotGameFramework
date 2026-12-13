//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GodotGameFramework;

namespace GameMain
{
    /// <summary>
    /// UI 扩展：按 UIForm 数据表驱动界面开关。
    /// </summary>
    public static class UIExtension
    {
        /// <summary>打开界面（资源路径与界面组从 UIForm 表读取）。</summary>
        public static int OpenUIForm(this UIComponent uiComponent, UIFormEnum uiFormId, object userData = null)
        {
            DRUIForm drUIForm = GameEntry.DataTable.GetDataRow<DRUIForm>((int)uiFormId);
            if (drUIForm == null)
            {
                Log.Warning("Can not find UI form '{0}' in data table 'UIForm'.", uiFormId);
                return 0;
            }

            return uiComponent.OpenUIForm(
                AssetUtility.GetUIFormAsset(drUIForm.AssetName),
                drUIForm.UIGroupName,
                drUIForm.PauseCoveredUIForm,
                userData);
        }
    }
}
