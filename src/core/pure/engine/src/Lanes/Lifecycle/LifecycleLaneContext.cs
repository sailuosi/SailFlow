using sailflow.data;

namespace sailflow.lanes
{
    /// <summary>
    /// Lifecycle 族 Core 上下文：以 ProcessInstance 为主；Task/Activity 可选。
    /// 故意不含图推进（Forward / Runtime）能力。
    /// </summary>
    public sealed class LifecycleLaneContext
    {
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; init; }
        /// <summary>
        /// 获取或设置 ProcessInstance。
        /// </summary>
        public ProcessInstanceEntity ProcessInstance { get; init; }
        /// <summary>
        /// 获取或设置 TaskId。
        /// </summary>
        public string TaskId { get; init; }
        /// <summary>
        /// 获取或设置 ActivityInstance。
        /// </summary>
        public ActivityInstanceEntity ActivityInstance { get; init; }
    }
}
