using System;

namespace sailflow.hooks
{
    /// <summary>可选：待办推送失败时由业务记录或告警（骨架默认仅 Trace）。</summary>
    public interface ITaskNotifyFailureHandler
    {
        /// <summary>待办推送失败时回调；<paramref name="notifierName"/> 为失败的通知器注册名。</summary>
        void OnNotifyFailed(TaskNotifyContext ctx, Exception ex, string notifierName);
    }
}
