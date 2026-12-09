using sailflow.assignee;
using sailflow.run;

namespace sailflow.run{
    /// <summary>R2/R4：办理人管道拒绝推进（缺配置 / 空办理人等）。</summary>
    public class WfAssigneeException : WfRuntimeException
    {
        /// <summary>
        /// 获取或设置 ReasonCode。
        /// </summary>
        public string ReasonCode { get; }

        /// <summary>
        /// 初始化 WfAssigneeException 的新实例。
        /// </summary>
        public WfAssigneeException(string reasonCode, string message)
            : base(message)
        {
            ReasonCode = string.IsNullOrWhiteSpace(reasonCode)
                ? AssigneeReasonCodes.AssigneeConfigMissing
                : reasonCode;
        }

        /// <summary>
        /// 初始化 WfAssigneeException 的新实例。
        /// </summary>
        public WfAssigneeException(string reasonCode, string message, System.Exception innerException)
            : base(message, innerException)
        {
            ReasonCode = string.IsNullOrWhiteSpace(reasonCode)
                ? AssigneeReasonCodes.AssigneeConfigMissing
                : reasonCode;
        }
    }
}
