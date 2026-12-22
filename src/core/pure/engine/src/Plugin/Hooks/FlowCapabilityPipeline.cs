using mooSQL.data;
using sailflow.utils;
using sailflow.data;
using sailflow.hosting;
using sailflow.result;
using sailflow.events;

namespace sailflow.hooks
{
    /// <summary>Gate / 成功 Hook 的公共编排（避免 WorkflowService 重复）。</summary>
    public static class FlowCapabilityPipeline
    {
        /// <summary>
        /// BuildGateContext。
        /// </summary>
        public static FlowHookContext BuildGateContext(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId,
            FlowOperation operation) =>
            BuildHookContext(
                sail,
                kit,
                context,
                processInstanceId,
                activityInstance,
                taskId,
                EventFireTypeEnum.OnValidating,
                operation);

        /// <summary>
        /// BuildHookContext。
        /// </summary>
        public static FlowHookContext BuildHookContext(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId,
            EventFireTypeEnum eventType,
            FlowOperation operation)
        {
            var dispatcher = sail.CapabilityDispatcher;
            var ctx = dispatcher.BuildHookContextFromRuntime(
                context,
                processInstanceId,
                activityInstance,
                taskId,
                eventType,
                operation);

            ctx.Version = context?.Version;
            ctx.ProcessCode = context?.ProcessCode ?? ctx.ProcessCode;

            if (kit != null && !string.IsNullOrWhiteSpace(processInstanceId))
            {
                if (string.IsNullOrEmpty(ctx.Version))
                {
                    var processInstance = sail.ProcessInstances.GetById(kit, processInstanceId);
                    ctx.Version = processInstance?.Version ?? ctx.Version;
                }
            }

            if (kit != null && string.IsNullOrEmpty(ctx.ProcessCode) && !string.IsNullOrEmpty(ctx.ProcessId))
                ctx.ProcessCode = dispatcher.ResolveProcessCode(kit, ctx.ProcessId, ctx.Version);

            FlowHookContextFill.ApplyCommandFields(sail, kit, context, ctx, operation);
            return ctx;
        }

        /// <summary>实例已 Completed 时发 OnProcessCompleted。</summary>
        public static void FireProcessCompletedIfNeeded(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId)
        {
            if (sail == null || kit == null || string.IsNullOrWhiteSpace(processInstanceId))
                return;

            var entity = sail.ProcessInstances.GetById(kit, processInstanceId);
            if (entity == null || entity.ProcessState != (short)ProcessStateEnum.Completed)
                return;

            var operation = context?.CommandOperation ?? FlowOperation.Run;
            var hookCtx = BuildHookContext(
                sail,
                kit,
                context,
                processInstanceId,
                activityInstance,
                taskId,
                EventFireTypeEnum.OnProcessCompleted,
                operation);
            AfterSuccess(sail, kit, hookCtx, EventFireTypeEnum.OnProcessCompleted);
        }

        /// <summary>RunGates；Reject 时已写入 <paramref name="result"/>。返回 false 表示应中止 Execute。</summary>
        public static bool TryGate(SailClient sail, SQLBuilder kit, FlowHookContext ctx, WfExecutedResult result)
        {
            if (sail.Capabilities.Gates.Count == 0)
                return true;

            var gateResult = sail.CapabilityDispatcher.RunGates(kit, ctx);
            if (gateResult != null && !gateResult.IsOk)
            {
                result.ApplyGateReject(gateResult);
                return false;
            }

            return true;
        }

        /// <summary>
        /// AfterSuccess。
        /// </summary>
        public static void AfterSuccess(
            SailClient sail,
            SQLBuilder kit,
            FlowHookContext ctx,
            EventFireTypeEnum successEvent)
        {
            var dispatcher = sail.CapabilityDispatcher;
            dispatcher.RunSyncHooks(kit, ctx, successEvent);
            dispatcher.EnqueueAsyncHooks(kit, ctx, successEvent);
        }
    }
}
