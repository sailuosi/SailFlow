using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>作废流程实例（按 BizPK+ProcessId+Version 批量更新，同旧 PIM.Discard）。</summary>
    public sealed class DiscardLane : LifecycleLaneBase
    {
        /// <summary>
        /// 初始化 DiscardLane 的新实例。
        /// </summary>
        public DiscardLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Discard;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessDiscarded;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_DISCARD_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (string.IsNullOrWhiteSpace(Context?.BizPK)
                || string.IsNullOrWhiteSpace(Context?.ProcessId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Discard_ErrorArguments;
                result.Message = "Discard requires BizPK and ProcessId.";
                return false;
            }

            var pim = Sail.ManagerFactory.ProcessInstances;
            var processInstance = pim.GetProcessInstanceLatest(Kit, Context.BizPK, Context.ProcessId, Context.Version);
            // Discard 旧语义：无行也可 doUpdate；Gate/Hook 尽量带真实 PI，否则用 Runner 占位
            ctx = new LifecycleLaneContext
            {
                ProcessInstanceId = processInstance?.ProcessInstanceId
                    ?? Context.ProcessInstanceId
                    ?? string.Empty,
                ProcessInstance = processInstance,
                TaskId = Context?.TaskId,
                ActivityInstance = null
            };
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(LifecycleLaneContext ctx, WfExecutedResult result)
        {
            Sail.ManagerFactory.ProcessInstances.Discard(Kit, Context);
            result.Status = WfExecutedStatus.Success;
            result.Message = "Discard succeeded.";
            result.ProcessInstanceIdStarted = ctx.ProcessInstance?.ProcessInstanceId;
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return "DiscardProcess error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Discard_RuntimeError;
        }
    }
}
