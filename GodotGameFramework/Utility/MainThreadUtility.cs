//------------------------------------------------------------
// GodotGameFramework
//------------------------------------------------------------

using Godot;
using System;

namespace GodotGameFramework
{
    /// <summary>
    /// 主线程调度工具。
    /// 框架中基于 HttpClient / Task.Run 的异步回调（WebRequest、Download、
    /// LoadBinary、ReadBytes 等）均发生在线程池线程上，业务在回调中直接操作
    /// 场景树会触发线程安全问题，统一通过此类调度回主线程（空闲阶段）执行。
    /// </summary>
    public static class MainThreadUtility
    {
        /// <summary>
        /// 在主线程执行指定动作。
        /// Callable.CallDeferred 基于线程安全的 MessageQueue，可从任意线程调用；
        /// 无主循环的环境（如编辑器工具、单元测试）退化为同步执行。
        /// </summary>
        public static void RunOnMainThread(Action action)
        {
            if (action == null)
                return;

            if (Engine.GetMainLoop() is SceneTree)
            {
                Callable.From(action).CallDeferred();
            }
            else
            {
                action();
            }
        }
    }
}
