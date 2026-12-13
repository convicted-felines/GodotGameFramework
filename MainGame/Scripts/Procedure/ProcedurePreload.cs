//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework;

namespace GameMain
{
    /// <summary>
    /// 流程：预加载。
    /// 加载游戏运行所需的基础资源，全部完成后跳转到场景切换流程。
    /// 运行时默认读取 .bytes 二进制文件，.txt 仅作为策划可读的中间文件。
    /// </summary>
    public class ProcedurePreload : ProcedureBase
    {
        private bool m_PreloadDone = false;

        public override bool UseNativeDialog => true;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            m_PreloadDone = false;
            PreloadResources();
            m_PreloadDone = true;
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (m_PreloadDone)
            {
                // 预加载完成后进入菜单流程 + 菜单场景
                DRScene menuScene = GameEntry.DataTable.GetDataRow<DRScene>((int)SceneEnum.菜单场景);
                procedureOwner.SetData<VarInt32>(ProcedureChangeScene.NextProcedureIdKey, (int)ProcedureEnum.菜单流程);
                procedureOwner.SetData<VarString>(ProcedureChangeScene.NextSceneNameKey, menuScene != null ? menuScene.AssetName : "Menu");
                ChangeState<ProcedureChangeScene>(procedureOwner);
            }
        }

        private void PreloadResources()
        {
            // 预加载清单由 DataTableGenerator 自动生成（DataTableNames.Items），无需手工维护。
            // 规则：仅 Excel 中存在同名工作表且不以 _ 开头的表才生成；孤立的 txt 不生成。
            foreach (string dataTableName in DataTableNames.Items)
            {
                LoadDataTable(dataTableName);
            }

            GameFrameworkLog.Info("ProcedurePreload: PreloadResources done.");
        }

        private void LoadDataTable(string dataTableName)
        {
            string dataTableAssetPath = AssetUtility.GetByteDataTableAsset(dataTableName);
            GameEntry.DataTable.LoadDataTable(dataTableName);
            GameFrameworkLog.Info("Load data table '{0}' from '{1}' OK.", dataTableName, dataTableAssetPath);
        }
    }
}
