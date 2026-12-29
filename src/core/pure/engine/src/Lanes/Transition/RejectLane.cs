using System;
using mooSQL.data;
using sailflow.lanes;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.log;
using sailflow.data;
using sailflow.result;
using sailflow.run;

namespace sailflow.lanes
{
    /// <summary>
    /// 驳回（极简）：不依赖办理人选目标/选人。
    /// <item>Terminate → <see cref="TerminateLane"/>（成功事件 OnProcessTerminated，ReasonCode=RejectModeTerminate）</item>
    /// <item>Previous / Starter / Specified → 自动解析落点与历史办理人 → CreateRuntimeInstanceReject</item>
    /// </summary>
    public sealed class RejectLane : TransitionLaneBase
    {
        /// <summary>
        /// 初始化 RejectLane 的新实例。
        /// </summary>
        public RejectLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Reject;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessRejected;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_REJECT_ERROR;

        /// <summary>Leave 否决嵌套时当前投票待办已办结，不再要求打开态。</summary>
        protected override bool RequireOpenTask => Context?.LeaveVetoNested != true;

        /// <summary>
        /// Terminate 走 Lifecycle；其余走基类 Gate→Reject Runtime→OnProcessRejected。
        /// </summary>
        public new WfExecutedResult Execute()
        {
            EnsureControlSheet();
            var mode = RejectTargetResolver.ReadMode(Context);
            if (string.IsNullOrEmpty(mode))
            {
                var bad = WfExecutedResult.Default();
                bad.Status = WfExecutedStatus.Exception;
                bad.ReasonCode = RejectReasonCodes.RejectModeInvalid;
                bad.Message = "RejectMode invalid. Use Terminate|Previous|Starter|Specified.";
                return bad;
            }

            if (string.Equals(mode, RejectModeCodes.Terminate, StringComparison.OrdinalIgnoreCase))
                return ExecuteTerminateAsReject();

            return base.Execute();
        }

        WfExecutedResult ExecuteTerminateAsReject()
        {
            // 与 Transition 一致：非 AdminOps 须带 TaskId 并过角色/沟通闸（TerminateLane 本身无此闸）
            var result = WfExecutedResult.Default();
            if (Context?.AdminOps != true)
            {
                if (string.IsNullOrWhiteSpace(Context?.TaskId))
                {
                    result.Status = WfExecutedStatus.Failed;
                    result.ReasonCode = AssigneeRoleGuard.RoleCannotAdvance;
                    result.Message = "RejectMode=Terminate requires TaskId unless AdminOps.";
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, nameof(RejectLane), result);
                    return result;
                }

                if (!AssigneeRoleGuard.TryAllow(Sail, Kit, Context.TaskId, Operation, result, Context))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, nameof(RejectLane), result);
                    return result;
                }

                if (!ConsultPendingGuard.TryAllow(Sail, Kit, Context.TaskId, Operation, result))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, nameof(RejectLane), result);
                    return result;
                }

                var taskView = Sail.ManagerFactory.Tasks.GetTaskView(Kit, Context.TaskId);
                if (!TaskOwnershipGuard.TryAllowMineOrAdmin(
                        Sail,
                        taskView,
                        Context.UserId,
                        adminOps: false,
                        result,
                        WfExceptionType.Lifecycle_NotAuthorized,
                        Sail.Messages.GetEngineMessage("lifecycle.auth.notAuthorized.warn")
                            ?? "RejectMode=Terminate requires the current user's open task."))
                {
                    SailFailLog.ResultNotSuccess(Sail, SailLogCategories.Transition, nameof(RejectLane), result);
                    return result;
                }
            }

            // 痕迹 VerbId 记发起动词 Reject；TerminateLane 会把 CommandOperation 改成 Terminate
            if (Context != null)
            {
                Context.Conditions ??= new System.Collections.Generic.Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);
                if (!Context.Conditions.ContainsKey(TrackContextKeys.VerbId)
                    || string.IsNullOrWhiteSpace(Context.Conditions[TrackContextKeys.VerbId]))
                    Context.Conditions[TrackContextKeys.VerbId] = "Reject";
            }

            var fissionTask = Sail.ManagerFactory.Tasks.GetTaskView(Kit, Context?.TaskId);
            ActivityInstanceEntity runningAi = null;
            if (fissionTask != null && !string.IsNullOrWhiteSpace(fissionTask.ActivityInstanceId))
                runningAi = Sail.ManagerFactory.Activities.GetById(Kit, fissionTask.ActivityInstanceId);
            if (!FissionRuntime.TryGateHandle(Sail, Kit, Context, runningAi, result))
                return result;
            if (FissionRuntime.TrySplitAndHandle(Sail, Kit, Context, runningAi, "Reject", result))
                return result;
            if (FissionRuntime.TryPartialReject(Sail, Kit, Context, runningAi, result))
                return result;

            // Terminate 模式发 Terminate 成功事件；Message/Reason 标明来自驳回配置
            var term = new TerminateLane(Sail, Kit, Context);
            result = term.Execute();
            if (result.Status == WfExecutedStatus.Success)
            {
                result.ReasonCode = RejectReasonCodes.RejectModeTerminate;
                var msg = result.Message ?? "Terminate succeeded.";
                if (msg.IndexOf("RejectMode=Terminate", StringComparison.OrdinalIgnoreCase) < 0)
                    result.Message = msg.TrimEnd('.') + ". RejectMode=Terminate";
            }

            return result;
        }

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            EnsureControlSheet();

            var resolved = RejectTargetResolver.ResolveBackwardTarget(Sail, Context, Kit);
            if (!resolved.Ok)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ReasonCode = resolved.ReasonCode;
                result.Message = resolved.Message;
                return false;
            }

            // 覆盖客户端传入，保证极简、防篡改
            Context.NextActivityPerformers = new System.Collections.Generic.Dictionary<string, PerformerList>
            {
                [resolved.ActivityId!] = resolved.Performers!
            };

            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceReject(Context, Kit, ref result);
            if (result.Status == WfExecutedStatus.Exception || runtime == null)
                return false;

            ctx = ToContext(runtime);
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(TransitionLaneContext ctx, WfExecutedResult result)
        {
            // 逆向运行时可能已指向退回目标，办理群必须从原待办取。
            var source = ctx.RunningActivityInstance;
            if (!string.IsNullOrWhiteSpace(Context.TaskId))
            {
                var task = Sail.ManagerFactory.Tasks.GetTaskView(Kit, Context.TaskId);
                if (!string.IsNullOrWhiteSpace(task?.FissionCohortId))
                    source = Sail.ManagerFactory.Activities.GetById(Kit, task.ActivityInstanceId);
            }
            if (!FissionRuntime.TryGateHandle(Sail, Kit, Context, source, result))
                return;
            if (Context.LeaveVetoNested && !string.IsNullOrEmpty(source?.FissionCohortId))
            {
                // Leave 已完成本席投票。沿用设计的逆向落点，不把否决退回改成整批终止。
                ExecuteRuntimeAndCopyResult(ctx, result);
                FissionRuntime.AfterSendBack(Sail, Kit, Context, source, result);
                return;
            }
            if (FissionRuntime.TrySplitAndHandle(Sail, Kit, Context, source, "Reject", result))
                return;
            if (FissionRuntime.TryPartialReject(Sail, Kit, Context, source, result))
                return;
            ExecuteRuntimeAndCopyResult(ctx, result);
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.rejectprocess.error", error);
        }

        void EnsureControlSheet()
        {
            if (Context == null)
                return;
            Context.ControlParameterSheet ??= new ControlParameterSheet();
        }
    }
}
