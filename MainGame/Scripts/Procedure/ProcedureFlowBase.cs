//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GodotGameFramework;
using System.Collections.Generic;
using ProcedureOwner = GameFramework.Fsm.IFsm<GameFramework.Procedure.IProcedureManager>;

namespace GameMain
{
    /// <summary>
    /// 流程基类：发起「切场景 + 切流程」请求（仅经 ProcedureChangeScene）。
    /// 业务流程（菜单、玩法等）继承此类；
    /// 禁止直接调用场景加载 API，也禁止绕过本类直接 ChangeState 到业务流程。
    /// </summary>
    public abstract class ProcedureFlowBase : ProcedureBase
    {
        /// <summary>进入下一流程后需要打开的界面列表的 Fsm 数据键。</summary>
        public const string WillOpenUIKey = "WillOpenUIKey";

        /// <summary>传递给下一流程的关卡编号的 Fsm 数据键。</summary>
        public const string LevelIdKey = "LevelId";

        protected bool m_LeaveGame = false;
        protected ProcedureEnum m_ToProcedureId = ProcedureEnum.菜单流程;
        protected string m_TargetSceneName = string.Empty;
        protected bool m_HasPendingFlowTransition = false;

        protected readonly List<UIFormEnum> m_OpenUINextProcedure = new List<UIFormEnum>();
        protected int m_NextProcedureLevelId = 0;

        protected internal override void OnEnter(ProcedureOwner procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_HasPendingFlowTransition = false;
            m_LeaveGame = false;
            m_OpenUINextProcedure.Clear();
            m_NextProcedureLevelId = 0;
        }

        protected internal override void OnUpdate(ProcedureOwner procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (m_LeaveGame || !m_HasPendingFlowTransition)
            {
                return;
            }

            int openUiCount = m_OpenUINextProcedure.Count;
            int[] uiFormIds = new int[openUiCount];
            for (int i = 0; i < openUiCount; i++)
            {
                uiFormIds[i] = (int)m_OpenUINextProcedure[i];
            }

            procedureOwner.SetData<VarInt32Array>(WillOpenUIKey, uiFormIds);
            procedureOwner.SetData<VarInt32>(LevelIdKey, m_NextProcedureLevelId);
            procedureOwner.SetData<VarInt32>(ProcedureChangeScene.NextProcedureIdKey, (int)m_ToProcedureId);
            procedureOwner.SetData<VarString>(ProcedureChangeScene.NextSceneNameKey, m_TargetSceneName);
            ChangeState<ProcedureChangeScene>(procedureOwner);
            m_LeaveGame = true;
        }

        /// <summary>切换到指定流程（不切场景）。</summary>
        public void StartGame(ProcedureEnum procedureEnum)
        {
            StartGame(procedureEnum, string.Empty);
        }

        /// <summary>切换到指定流程与场景（sceneName 为场景资源名，不含路径与扩展名）。</summary>
        public void StartGame(ProcedureEnum procedureEnum, string sceneName)
        {
            if (procedureEnum == ProcedureEnum.Unknown)
            {
                return;
            }

            if (sceneName == null)
            {
                Log.Warning("Scene name is invalid.");
                return;
            }

            m_ToProcedureId = procedureEnum;
            m_TargetSceneName = sceneName;
            m_HasPendingFlowTransition = true;
        }

        /// <summary>切换到指定流程与场景，并传递关卡编号。</summary>
        public void StartGame(ProcedureEnum procedureEnum, string sceneName, int levelId)
        {
            m_NextProcedureLevelId = levelId;
            StartGame(procedureEnum, sceneName);
        }

        /// <summary>切换到指定流程，场景资源名由 Scene 数据表解析。</summary>
        public void StartGame(ProcedureEnum procedureEnum, SceneEnum sceneEnum)
        {
            if (procedureEnum == ProcedureEnum.Unknown)
            {
                return;
            }

            DRScene scene = GameEntry.DataTable.GetDataRow<DRScene>((int)sceneEnum);
            if (scene == null || string.IsNullOrEmpty(scene.AssetName))
            {
                Log.Warning("Scene '{0}' can not resolve asset name.", sceneEnum);
                return;
            }

            StartGame(procedureEnum, scene.AssetName);
        }

        /// <summary>返回菜单流程与菜单场景。</summary>
        public void BackToMenu()
        {
            StartGame(ProcedureEnum.菜单流程, SceneEnum.菜单场景);
        }

        /// <summary>返回菜单，并在进入菜单流程后打开指定界面。</summary>
        public void BackToMenuAndOpenUI(UIFormEnum[] ids)
        {
            m_OpenUINextProcedure.AddRange(ids);
            BackToMenu();
        }

        /// <summary>
        /// 打开上一流程指定需要在本流程进入后打开的界面。
        /// 在目标流程的 OnEnter 中调用。
        /// </summary>
        protected virtual void OpenUIFromData(ProcedureOwner procedureOwner)
        {
            VarInt32Array varData = procedureOwner.GetData<VarInt32Array>(WillOpenUIKey);
            if (varData == null)
            {
                return;
            }

            int[] uiFormIds = varData.Value;
            foreach (int id in uiFormIds)
            {
                UIFormEnum uiId = (UIFormEnum)id;
                if (System.Enum.IsDefined(typeof(UIFormEnum), uiId))
                {
                    GameEntry.UI.OpenUIForm(uiId, this);
                }
            }

            procedureOwner.RemoveData(WillOpenUIKey);
        }
    }
}
