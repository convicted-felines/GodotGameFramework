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
    /// 流程：菜单。
    /// 打开主菜单 UI，等待玩家选择开始游戏后切换到主流程。
    /// </summary>
    [ProcedureMeta(1, "菜单流程")]
    public class ProcedureMenu : ProcedureFlowBase
    {
        public override bool UseNativeDialog => false;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            // 打开上一流程指定需要在进入本流程后打开的界面（如有）
            OpenUIFromData(procedureOwner);

            // TODO: 打开主菜单 UI（尚无界面资源，接入后打开 UIFormEnum.主界面）
            // GameEntry.UI.OpenUIForm(UIFormEnum.主界面, this);
            GameFrameworkLog.Info("ProcedureMenu: entered.");
        }

        /// <summary>由菜单 UI 调用，进入主流程（不切场景）。</summary>
        public void StartMainGame()
        {
            StartGame(ProcedureEnum.主流程);
        }
    }
}
