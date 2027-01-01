using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.log;
using sailflow.data;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>
    /// 流程实例状态变化族：固化 Gate → Core → 成功 Hook；默认不 FireTaskLifecycle。
    /// </summary>
    public abstract class LifecycleLaneBase : FlowLaneBase
    {
        /// <summary>
        /// 初始化 LifecycleLaneBase 的新实例。
        /// </summary>
        protected LifecycleLaneBase(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected abstract EventFireTypeEnum SuccessEvent { get; }

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected virtual string ErrorLogName => "WF_LIFECYCLE_ACTION_ERROR";

        /// <summary>
        /// Execute。
        /// </summary>
        public WfExecutedResult Execute()
        {
            var result = WfExecutedResult.Default();
            var action = GetType().Name;
            try
            {
                if (Context != null)
                    Context.CommandOperation = Operation;
                using (FlowCommandAmbient.Push(Context))
                {
                if (!TryLoadContext(out var ctx, result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Lifecycle, action, result);
                    return result;
                }

                if (!HandleCommandGuard.TryMatchProcessInstance(
                        Sail,
                        Context,
                        ctx.ProcessInstanceId,
                        result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Lifecycle, action, result);
                    return result;
                }

                if (!LifecycleAuthGuard.TryAllow(
                        Sail,
                        Kit,
                        Context,
                        ctx.ProcessInstance,
                        ctx.ProcessInstanceId,
                        ctx.TaskId,
                        result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Lifecycle, action, result);
                    return result;
                }

                var gateCtx = BuildGateContext(ctx.ProcessInstanceId, ctx.ActivityInstance, ctx.TaskId);
                if (!TryGate(gateCtx, result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Lifecycle, action, result);
                    return result;
                }

                ExecuteCore(ctx, result);
                if (result.Status != WfExecutedStatus.Success)
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Lifecycle, action, result);
                    return result;
                }

                var hookCtx = BuildHookContext(
                    ctx.ProcessInstanceId,
                    ctx.ActivityInstance,
                    ctx.TaskId,
                    SuccessEvent);
                OnFireFlowHook(hookCtx, SuccessEvent);
                FlushCompletedAfterVerb(ctx.ProcessInstanceId, ctx.ActivityInstance, ctx.TaskId);

                var verbId = Operation.ToString();
                if (Context?.Conditions != null
                    && Context.Conditions.TryGetValue(TrackContextKeys.VerbId, out var hostVerb)
                    && !string.IsNullOrWhiteSpace(hostVerb))
                    verbId = hostVerb.Trim();
                else if (Context?.DynamicVariables != null
                    && Context.DynamicVariables.TryGetValue(TrackContextKeys.VerbId, out var dynVerb)
                    && !string.IsNullOrWhiteSpace(dynVerb))
                    verbId = dynVerb.Trim();

                CommandTrackWriter.Write(
                    Sail,
                    Kit,
                    Context,
                    ctx.ProcessInstanceId,
                    ctx.ActivityInstance,
                    TrackKinds.Lifecycle,
                    verbId);
                }
            }
            catch (Exception e)
            {
                if (e is WfGateRejectException gate)
                {
                    gate.ApplyTo(result);
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Lifecycle, action, result);
                    return result;
                }

                result.Status = WfExecutedStatus.Failed;
                result.Message = FormatFailedMessage(e);
                ApplyFailedExceptionType(result, e);
                SailFailLog.Exception(Sail, SailLogCategories.Lifecycle, action, e, result.Message);
                ILogManager.RecordLog(Sail, ErrorLogName, LogEventType.Error, LogPriority.High, Context, e);
            }

            return result;
        }

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected abstract bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result);

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected abstract void ExecuteCore(LifecycleLaneContext ctx, WfExecutedResult result);

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected virtual string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return GetType().Name + " error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected virtual void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
        }
    }
}
