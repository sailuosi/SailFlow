using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.log;
using sailflow.data;
using sailflow.result;
using sailflow.run;

namespace sailflow.lanes
{
    /// <summary>
    /// 流转族：固化 Gate → Runtime.Execute(Core) → 成功 Hook。
    /// Service 级 AfterSuccess 由本族拥有；路径内 TaskNotifier（Mediator/ITaskManager）不在此重复。
    /// </summary>
    public abstract class TransitionLaneBase : FlowLaneBase
    {
        /// <summary>
        /// 初始化 TransitionLaneBase 的新实例。
        /// </summary>
        protected TransitionLaneBase(SailClient sail, SQLBuilder kit, FlowCommandContext context)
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
        protected virtual string ErrorLogName => "WF_TRANSITION_ACTION_ERROR";

        /// <summary>RunAuto 等自动推进可跳过 Gate；默认 false。</summary>
        protected virtual bool SkipGate => false;

        /// <summary>办理须实例 Running 且信封 PI 与 Task.PI 一致。Start/Reverse 跳过。</summary>
        protected virtual bool RequireHandleInstanceGate => true;

        /// <summary>办理动词要求待办仍为 Waiting/Reading。Withdraw 走已办路径。</summary>
        protected virtual bool RequireOpenTask => true;

        /// <summary>
        /// Execute。
        /// </summary>
        public WfExecutedResult Execute()
        {
            var result = WfExecutedResult.Default();
            try
            {
                if (Context != null)
                    Context.CommandOperation = Operation;
                using (FlowCommandAmbient.Push(Context))
                {
                    // Factory 内常 result = new WfExecutedResult()，必须 ref 才能带回 Exception/Message
                    if (!TryLoadContext(out var ctx, ref result))
                    {
                        SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, GetType().Name, result);
                        return result;
                    }

                    return RunGateCoreHook(ctx, result);
                }
            }
            catch (Exception e)
            {
                return Fail(result, e);
            }
        }

        /// <summary>
        /// Factory 已预载（如 Run Async）时走同一 Gate→Core→Hook，避免重复 Create。
        /// </summary>
        internal WfExecutedResult ExecuteWithRuntime(IWfRuntime runtime, WfExecutedResult factoryResult)
        {
            var result = factoryResult ?? WfExecutedResult.Default();
            try
            {
                if (Context != null)
                    Context.CommandOperation = Operation;
                using (FlowCommandAmbient.Push(Context))
                {
                    if (result.Status == WfExecutedStatus.Exception || runtime == null)
                    {
                        SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, GetType().Name, result);
                        return result;
                    }

                    var ctx = ToContext(runtime);
                    return RunGateCoreHook(ctx, result);
                }
            }
            catch (Exception e)
            {
                return Fail(result, e);
            }
        }

        /// <summary>同程序集 Transition 动词可用。</summary>
        internal static TransitionLaneContext ToContext(IWfRuntime runtime) =>
            new()
            {
                ProcessInstanceId = runtime.ProcessInstanceId,
                RunningActivityInstance = runtime.RunningActivityInstance,
                TaskId = runtime.TaskView?.TaskId,
                Runtime = runtime
            };

        WfExecutedResult RunGateCoreHook(TransitionLaneContext ctx, WfExecutedResult result)
        {
            var action = GetType().Name;
            if (RequireHandleInstanceGate)
            {
                var taskView = ctx.Runtime?.TaskView;
                if (!HandleCommandGuard.TryAllowHandle(
                        Sail,
                        Kit,
                        Context,
                        ctx.ProcessInstanceId,
                        taskView,
                        result,
                        RequireOpenTask))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, action, result);
                    return result;
                }
            }

            if (!SkipGate)
            {
                if (!AssigneeRoleGuard.TryAllow(Sail, Kit, ctx.TaskId, Operation, result, Context))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, action, result);
                    return result;
                }

                if (!ConsultPendingGuard.TryAllow(Sail, Kit, ctx.TaskId, Operation, result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, action, result);
                    return result;
                }

                var gateCtx = BuildGateContext(ctx.ProcessInstanceId, ctx.RunningActivityInstance, ctx.TaskId);
                EnrichGateContext(gateCtx, ctx);
                if (!TryGate(gateCtx, result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, action, result);
                    return result;
                }
            }

            HashSet<string> graphBefore = null;
            ProcessInstanceEntity piBefore = null;
            if (Operation == FlowOperation.Run
                || Operation == FlowOperation.SignForward
                || Operation == FlowOperation.Revise)
            {
                var piId = ctx.ProcessInstanceId;
                if (!string.IsNullOrWhiteSpace(piId))
                {
                    piBefore = Sail.ManagerFactory.ProcessInstances.GetById(Kit, piId);
                    graphBefore = CommandTrackWriter.SnapshotGraphTrackIds(Sail, Kit, piBefore);
                }
            }

            ExecuteCore(ctx, result);
            if (result.Status != WfExecutedStatus.Success)
            {
                SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, action, result);
                return result;
            }

            TryWriteNoEdgeTransitionTrack(ctx, piBefore, graphBefore);

            var hookCtx = BuildHookContext(
                ResolveHookProcessInstanceId(ctx, result),
                ctx.RunningActivityInstance,
                ctx.TaskId,
                SuccessEvent);
            OnFireFlowHook(hookCtx, SuccessEvent);
            FlushCompletedAfterVerb(
                ResolveHookProcessInstanceId(ctx, result),
                ctx.RunningActivityInstance,
                ctx.TaskId);
            return result;
        }

        void TryWriteNoEdgeTransitionTrack(
            TransitionLaneContext ctx,
            ProcessInstanceEntity piBefore,
            HashSet<string> graphBefore)
        {
            if (Operation != FlowOperation.Run
                && Operation != FlowOperation.SignForward
                && Operation != FlowOperation.Revise)
                return;
            if (Operation == FlowOperation.Run
                && Context?.CommandOperation is FlowOperation current
                && current != FlowOperation.Run)
                return;

            var pi = piBefore;
            var piId = ctx?.ProcessInstanceId;
            if (pi == null && !string.IsNullOrWhiteSpace(piId))
                pi = Sail.ManagerFactory.ProcessInstances.GetById(Kit, piId);
            if (pi == null)
                return;

            if ((Operation == FlowOperation.Run || Operation == FlowOperation.Revise)
                && CommandTrackWriter.HasNewGraphTrack(Sail, Kit, pi, graphBefore))
                return;

            CommandTrackWriter.Write(
                Sail,
                Kit,
                Context,
                pi.ProcessInstanceId,
                ctx?.RunningActivityInstance,
                TrackKinds.Transition,
                Operation.ToString());
        }

        /// <summary>Start 等可补 ActivityId/Code；默认无操作。</summary>
        protected virtual void EnrichGateContext(FlowHookContext gateCtx, TransitionLaneContext ctx)
        {
        }

        /// <summary>Start 成功后 PI 在 <see cref="WfExecutedResult.ProcessInstanceIdStarted"/>。</summary>
        protected virtual string ResolveHookProcessInstanceId(TransitionLaneContext ctx, WfExecutedResult result)
            => ctx.ProcessInstanceId;

        WfExecutedResult Fail(WfExecutedResult result, Exception e)
        {
            if (e is WfGateRejectException gate)
            {
                gate.ApplyTo(result);
                SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, GetType().Name, result);
                return result;
            }

            result.Status = WfExecutedStatus.Failed;
            result.Message = FormatFailedMessage(e);
            ApplyFailedExceptionType(result, e);
            SailFailLog.Exception(Sail, SailLogCategories.Transition, GetType().Name, e, result.Message);
            ILogManager.RecordLog(Sail, ErrorLogName, LogEventType.Error, LogPriority.High, Context, e);
            return result;
        }

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected abstract bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result);

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected abstract void ExecuteCore(TransitionLaneContext ctx, WfExecutedResult result);

        /// <summary>
        /// ExecuteRuntimeAndCopyResult。
        /// </summary>
        protected void ExecuteRuntimeAndCopyResult(TransitionLaneContext ctx, WfExecutedResult result)
        {
            ctx.Runtime.Execute(Kit);
            var executed = ctx.Runtime.WfExecutedResult;
            if (executed == null)
                return;

            result.Status = executed.Status;
            result.Message = executed.Message;
            result.ExceptionType = executed.ExceptionType;
            result.ReasonCode = executed.ReasonCode;
            result.ValidationCode = executed.ValidationCode;
            result.ValidationDetails = executed.ValidationDetails;
            result.BackwardTaskReceiver = executed.BackwardTaskReceiver;
            result.ReturnDataContext = executed.ReturnDataContext;
            result.ProcessInstanceIdStarted = executed.ProcessInstanceIdStarted;
            result.AiResponse = executed.AiResponse;
        }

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
