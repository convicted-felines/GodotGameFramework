//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GodotGameFramework;
using ProcedureOwner = GameFramework.Fsm.IFsm<GameFramework.Procedure.IProcedureManager>;

namespace GameMain
{
    /// <summary>
    /// 游戏流程基类。
    /// 流程枚举（ProcedureEnum）与流程跳转（ChangeToTargetProcedure 的 switch）由
    /// Tools/ProcedureScaffolder 根据流程类上的 [ProcedureMeta] 自动生成，
    /// 标记区域内的代码请勿手动修改。
    /// </summary>
    public abstract class ProcedureBase : GameFramework.Procedure.ProcedureBase
    {
        /// <summary>
        /// 获取流程是否使用原生对话框。
        /// 在资源更新完成之前的流程中，使用原生对话框进行消息提示。
        /// </summary>
        public abstract bool UseNativeDialog { get; }

        /// <summary>
        /// 跳转到指定流程（switch 由脚手架自动生成）。
        /// </summary>
        protected void ChangeToTargetProcedure(ProcedureOwner procedureOwner, ProcedureEnum procedureId)
        {
            // <procedure-switch>
            switch (procedureId)
            {
                case ProcedureEnum.菜单流程:
                    ChangeState<ProcedureMenu>(procedureOwner);
                    break;

                case ProcedureEnum.主流程:
                    ChangeState<ProcedureMain>(procedureOwner);
                    break;

                default:
                    Log.Warning("procedure not exist '{0}'.", procedureId);
                    break;
            }
            // </procedure-switch>
        }
    }

    // <procedure-enum>
    public enum ProcedureEnum : int
    {
        Unknown = 0,
        菜单流程 = 1,
        主流程 = 2,
    }
    // </procedure-enum>
}
