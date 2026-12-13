//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;

namespace GameMain
{
    /// <summary>
    /// 流程：主游戏。
    /// 负责初始化并驱动游戏核心逻辑，游戏结束后通过 BackToMenu 返回菜单流程。
    /// </summary>
    [ProcedureMeta(2, "主流程")]
    public class ProcedureMain : ProcedureFlowBase
    {
        public override bool UseNativeDialog => false;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            // 打开上一流程指定需要在进入本流程后打开的界面（如有）
            OpenUIFromData(procedureOwner);

            // TODO: 初始化游戏逻辑
            GameFrameworkLog.Info("ProcedureMain: game started.");
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            // TODO: 关闭游戏逻辑
            base.OnLeave(procedureOwner, isShutdown);
        }

        /// <summary>由游戏逻辑调用，返回菜单流程。</summary>
        public void GotoMenu()
        {
            BackToMenu();
        }
    }
}
