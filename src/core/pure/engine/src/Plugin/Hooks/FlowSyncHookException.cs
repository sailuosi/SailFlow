using System;
using sailflow.events;

namespace sailflow.hooks
{
    /// <summary>Sync Hook 未捕获业务/运行异常（与 <see cref="FlowSyncHookTimeoutException"/> 并列，便于 API 映射）。</summary>
    public sealed class FlowSyncHookException : Exception
    {
        /// <summary>
        /// 初始化 FlowSyncHookException 的新实例。
        /// </summary>
        public FlowSyncHookException(
            string hookName,
            EventFireTypeEnum eventType,
            Exception inner)
            : base(
                $"Sync workflow hook '{hookName}' on {eventType} failed: {inner?.Message}",
                inner)
        {
            HookName = hookName;
            EventType = eventType;
        }

        /// <summary>
        /// 获取或设置 HookName。
        /// </summary>
        public string HookName { get; }
        /// <summary>
        /// 获取或设置 EventType。
        /// </summary>
        public EventFireTypeEnum EventType { get; }
    }
}
