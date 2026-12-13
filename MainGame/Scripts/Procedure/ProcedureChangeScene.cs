//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GameFramework.Scene;
using GodotGameFramework;

namespace GameMain
{
    /// <summary>
    /// 流程：切换场景。
    /// 卸载当前所有场景并按需加载目标场景，完成后跳转到 NextProcedureId 指定的目标流程。
    /// 业务入口请使用 ProcedureFlowBase.StartGame / BackToMenu，禁止直接跳转到本流程。
    /// </summary>
    public class ProcedureChangeScene : ProcedureBase
    {
        /// <summary>目标流程编号（ProcedureEnum）的 Fsm 数据键。</summary>
        public const string NextProcedureIdKey = "NextProcedureId";

        /// <summary>目标场景资源名（不含路径与扩展名）的 Fsm 数据键；为空表示仅切流程不切场景。</summary>
        public const string NextSceneNameKey = "NextSceneName";

        private bool m_IsChangeSceneComplete = false;
        private ProcedureEnum m_ProcedureId = ProcedureEnum.Unknown;

        public override bool UseNativeDialog => false;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            m_IsChangeSceneComplete = false;

            GameEntry.Scene.LoadSceneSuccess += OnLoadSceneSuccess;
            GameEntry.Scene.LoadSceneFailure += OnLoadSceneFailure;
            GameEntry.Scene.LoadSceneUpdate += OnLoadSceneUpdate;

            // 卸载当前所有已加载场景
            string[] loadedSceneAssetNames = GameEntry.Scene.GetLoadedSceneAssetNames();
            foreach (string loadedSceneName in loadedSceneAssetNames)
            {
                GameEntry.Scene.UnloadScene(loadedSceneName);
            }

            GameEntry.Base.ResetNormalGameSpeed();

            VarInt32 procedureIdVar = procedureOwner.GetData<VarInt32>(NextProcedureIdKey);
            VarString sceneNameVar = procedureOwner.GetData<VarString>(NextSceneNameKey);

            m_ProcedureId = procedureIdVar != null ? (ProcedureEnum)procedureIdVar.Value : ProcedureEnum.Unknown;
            if (m_ProcedureId == ProcedureEnum.Unknown)
            {
                GameFrameworkLog.Warning("ProcedureChangeScene: invalid target procedure, fallback to menu procedure.");
                m_ProcedureId = ProcedureEnum.菜单流程;
            }

            string sceneName = sceneNameVar != null ? sceneNameVar.Value : string.Empty;
            if (string.IsNullOrEmpty(sceneName))
            {
                // 仅切流程不切场景
                m_IsChangeSceneComplete = true;
                return;
            }

            GameEntry.Scene.LoadScene(AssetUtility.GetSceneAsset(sceneName), this);
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            GameEntry.Scene.LoadSceneSuccess -= OnLoadSceneSuccess;
            GameEntry.Scene.LoadSceneFailure -= OnLoadSceneFailure;
            GameEntry.Scene.LoadSceneUpdate -= OnLoadSceneUpdate;

            base.OnLeave(procedureOwner, isShutdown);
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (!m_IsChangeSceneComplete)
            {
                return;
            }

            ChangeToTargetProcedure(procedureOwner, m_ProcedureId);
        }

        private void OnLoadSceneSuccess(object sender, GameFrameworkEventArgs e)
        {
            LoadSceneSuccessEventArgs ne = (LoadSceneSuccessEventArgs)e;
            if (ne.UserData != this)
            {
                return;
            }

            GameFrameworkLog.Info("Load scene '{0}' OK ({1:F1}s).", ne.SceneAssetName, ne.Duration);
            m_IsChangeSceneComplete = true;
        }

        private void OnLoadSceneFailure(object sender, GameFrameworkEventArgs e)
        {
            LoadSceneFailureEventArgs ne = (LoadSceneFailureEventArgs)e;
            if (ne.UserData != this)
            {
                return;
            }

            GameFrameworkLog.Error("Load scene '{0}' failure, error message: '{1}'.", ne.SceneAssetName, ne.ErrorMessage);
        }

        private void OnLoadSceneUpdate(object sender, GameFrameworkEventArgs e)
        {
            LoadSceneUpdateEventArgs ne = (LoadSceneUpdateEventArgs)e;
            if (ne.UserData != this)
            {
                return;
            }

            GameFrameworkLog.Info("Load scene '{0}' update, progress: {1:P0}.", ne.SceneAssetName, ne.Progress);
        }
    }
}
