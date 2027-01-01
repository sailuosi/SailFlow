using System;
using System.Collections.Generic;
using System.Threading;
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

        /// <summary>
        /// 活动 Hook 组袋：ProcessId / Version / 业务键以当前 PI 和活动实例为准，不改写办理中的 live context。
        /// ProcessCode 不沿用命令袋，留给 BuildHookContext 按当前 ProcessId/Version 解析。
        /// </summary>
        public static FlowCommandContext WithActivityInstanceKeys(
            FlowCommandContext command,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity activityInstance)
        {
            var operation = command?.CommandOperation
                ?? FlowCommandAmbient.Current?.CommandOperation
                ?? FlowOperation.Run;
            return new FlowCommandContext
            {
                ProcessInstanceId = activityInstance?.ProcessInstanceId
                    ?? processInstance?.ProcessInstanceId
                    ?? command?.ProcessInstanceId,
                ProcessId = FirstNonEmpty(activityInstance?.ProcessId, processInstance?.ProcessId, command?.ProcessId),
                Version = FirstNonEmpty(processInstance?.Version, command?.Version),
                BizChannel = FirstNonEmpty(processInstance?.BizChannel, activityInstance?.BizChannel, command?.BizChannel),
                BizPK = FirstNonEmpty(processInstance?.BizPK, activityInstance?.BizPK, command?.BizPK),
                BizType = FirstNonEmpty(processInstance?.BizType, command?.BizType),
                BizCode = FirstNonEmpty(processInstance?.BizCode, activityInstance?.BizCode, command?.BizCode),
                UserId = command?.UserId,
                UserName = command?.UserName,
                TaskId = command?.TaskId,
                ActivityInstanceId = activityInstance?.ActivityInstanceId ?? command?.ActivityInstanceId,
                CommandOperation = operation,
                Conditions = command?.Conditions,
                NextActivityPerformers = command?.NextActivityPerformers,
                ControlParameterSheet = command?.ControlParameterSheet,
                DynamicVariables = command?.DynamicVariables,
                Tips = command?.Tips,
            };
        }

        static string FirstNonEmpty(params string[] values)
        {
            if (values == null)
                return null;
            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
            return null;
        }

        static readonly AsyncLocal<CompletedHookScope> CompletedScope = new();

        /// <summary>办理命令内办结钩子去重作用域。嵌套 Lane 共用外层作用域。</summary>
        public static IDisposable BeginCompletedHookScope()
        {
            var previous = CompletedScope.Value;
            if (previous != null)
                return NoopScope.Instance;
            var scope = new CompletedHookScope();
            CompletedScope.Value = scope;
            return new CompletedHookScopePop(previous);
        }

        /// <summary>记录本命令内刚 Complete 的实例，供动词成功后再发 <c>OnProcessCompleted</c>。</summary>
        public static void NoteProcessInstanceCompleted(string processInstanceId)
        {
            if (string.IsNullOrWhiteSpace(processInstanceId))
                return;
            EnsureCompletedScope().Pending.Add(processInstanceId.Trim());
        }

        /// <summary>动词成功 Hook 之后：本命令实例若已 Completed 则补发，并冲刷其它已办结实例。</summary>
        public static void FlushCompletedAfterVerb(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId)
        {
            FireProcessCompletedIfNeeded(sail, kit, context, processInstanceId, activityInstance, taskId);
            var pending = CompletedScope.Value?.Pending;
            if (pending == null || pending.Count == 0)
                return;
            foreach (var id in pending)
            {
                if (string.Equals(id, processInstanceId, StringComparison.OrdinalIgnoreCase))
                    continue;
                FireProcessCompletedIfNeeded(sail, kit, context, id, activityInstance: null, taskId);
            }
        }

        /// <summary>实例已 Completed 时发 OnProcessCompleted。同一命令内同一实例只发一次。</summary>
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

            var id = processInstanceId.Trim();
            var scope = CompletedScope.Value;
            if (scope != null && scope.Fired.Contains(id))
                return;

            var entity = sail.ProcessInstances.GetById(kit, id);
            if (entity == null || entity.ProcessState != (short)ProcessStateEnum.Completed)
                return;

            scope?.Fired.Add(id);

            var operation = context?.CommandOperation ?? FlowOperation.Run;
            var hookCtx = BuildHookContext(
                sail,
                kit,
                context,
                id,
                activityInstance,
                taskId,
                EventFireTypeEnum.OnProcessCompleted,
                operation);
            AfterSuccess(sail, kit, hookCtx, EventFireTypeEnum.OnProcessCompleted);
        }

        static CompletedHookScope EnsureCompletedScope()
        {
            var scope = CompletedScope.Value;
            if (scope != null)
                return scope;
            scope = new CompletedHookScope();
            CompletedScope.Value = scope;
            return scope;
        }

        sealed class CompletedHookScope
        {
            public HashSet<string> Pending { get; } = new(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> Fired { get; } = new(StringComparer.OrdinalIgnoreCase);
        }

        sealed class CompletedHookScopePop : IDisposable
        {
            readonly CompletedHookScope _previous;
            bool _disposed;

            public CompletedHookScopePop(CompletedHookScope previous) => _previous = previous;

            public void Dispose()
            {
                if (_disposed)
                    return;
                _disposed = true;
                CompletedScope.Value = _previous;
            }
        }

        sealed class NoopScope : IDisposable
        {
            public static readonly NoopScope Instance = new();
            public void Dispose() { }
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
