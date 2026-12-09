using sailflow.data;

namespace sailflow.lanes
{
    /// <summary>
    /// Assignee 族 Core 上下文：Task / ActivityInstance / ProcessInstanceId。
    /// 故意不含图推进（Forward / Runtime）能力。
    /// </summary>
    public sealed class AssigneeLaneContext
    {
        /// <summary>
        /// 获取或设置 TaskView。
        /// </summary>
        public TaskViewEntity TaskView { get; init; }
        /// <summary>
        /// 获取或设置 ActivityInstance。
        /// </summary>
        public ActivityInstanceEntity ActivityInstance { get; init; }
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; init; }
        /// <summary>
        /// 获取或设置 TaskId。
        /// </summary>
        public string TaskId { get; init; }
    }
}
