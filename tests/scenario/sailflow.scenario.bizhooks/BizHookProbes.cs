using sailflow.biz.Approval;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.nextStep;
using sailflow.scenario.core.Hooks;

namespace sailflow.scenario.bizhooks;

public static class BizHookProbes
{
    public const string H03ProcessId = "b1e0e001-5eed-4000-8000-0000000000a3";
    public const string H05ProcessId = "b1e0e001-5eed-4000-8000-0000000000a5";
    public const string H18ProcessId = "b1e0e001-5eed-4000-8000-000000000020";
    public const string H25ProcessId = "b1e0e001-5eed-4000-8000-0000000000e5";
    public const string H32ProcessId = "b1e0e001-5eed-4000-8000-0000000000c2";
    public const string H33ProcessCode = "H33_PREPARE";
    public const string ScenarioGroupChannel = "scenario-group";
    public const string ApprovalFacadeGroup = "approval-facade";

    /// <summary>
    /// 注册 Sync 探针：Started / Completed(OnFinish) / Rejected；
    /// Gate 拒绝 H03；Sync Hook 记 H05 推进；Notifier 记账 Created/Urged 等。
    /// </summary>
    public static void Register(ISailCollection services, HookLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(ledger);

        services.AddHook(
            new ProbeFlowHook("ProcessStatus", ledger, StatusPayload),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events =
                [
                    EventFireTypeEnum.OnProcessStarted,
                    EventFireTypeEnum.OnProcessCompleted,
                    EventFireTypeEnum.OnProcessRejected,
                    EventFireTypeEnum.OnProcessTerminated
                ];
            });

        services.AddHook(
            new ProbeFlowHook("OnFinish", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnProcessCompleted];
            });

        services.AddGate(
            new ProbeFlowGate("Gate", ledger, [H03ProcessId]),
            o =>
            {
                o.Match = HookMatch.Whitelist;
                o.ProcessIds = [H03ProcessId];
            });

        services.AddGate(
            new ProbeFlowGate("GateKit", ledger, []),
            o =>
            {
                o.Match = HookMatch.All;
            });

        services.AddGate(
            new ProbeActivityGate("SubStartGate", ledger, "SubStart_1", "H18_BLOCK", H18ProcessId),
            o =>
            {
                o.Match = HookMatch.All;
            });

        services.AddHook(
            new ProbeFlowHook("SyncRewrite", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.Whitelist;
                o.ProcessIds = [H05ProcessId];
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnProcessContinued];
            });

        services.AddHook(
            new ProbeFlowHook("Scene", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString(),
                ["signId"] = ctx.SignId ?? "",
                ["kit"] = ctx.Kit != null ? "1" : "0",
                ["operation"] = ctx.Operation.ToString(),
                ["taskId"] = ctx.TaskId ?? "",
                ["hasTaskId"] = string.IsNullOrWhiteSpace(ctx.TaskId) ? "0" : "1",
                ["activityCode"] = ctx.ActivityCode ?? "",
                ["activityId"] = ctx.ActivityId ?? "",
                ["processId"] = ctx.ProcessId ?? "",
                ["processCode"] = ctx.ProcessCode ?? ""
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events =
                [
                    EventFireTypeEnum.OnProcessContinued,
                    EventFireTypeEnum.OnProcessClosed,
                    EventFireTypeEnum.OnProcessJumped,
                    EventFireTypeEnum.OnProcessResent,
                    EventFireTypeEnum.OnProcessReversed,
                    EventFireTypeEnum.OnProcessSendBacked,
                    EventFireTypeEnum.OnProcessWithdrawn,
                    EventFireTypeEnum.OnProcessRejected,
                    EventFireTypeEnum.OnProcessTerminated,
                    EventFireTypeEnum.OnTaskCancelled,
                    EventFireTypeEnum.OnTaskEntrusted,
                    EventFireTypeEnum.OnTaskCreated,
                    EventFireTypeEnum.OnTaskReopened,
                    EventFireTypeEnum.OnActivityCreated,
                    EventFireTypeEnum.OnActivityReady,
                    EventFireTypeEnum.OnActivityCompleted,
                    EventFireTypeEnum.OnCopytoCreated
                ];
            });

        services.AddHook(
            new ProbeFlowHook("OnReversed", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnProcessReversed];
            });

        services.AddHook(
            new ProbeFlowHook("TaskCreated", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnTaskCreated];
            });

        services.AddHook(
            new ProbeFlowHook("TaskReopened", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnTaskReopened];
            });

        services.AddHook(
            new ProbeFlowHook("Consulted", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnProcessConsulted];
            });

        services.AddNotifier(
            new ProbeTaskNotifier("TaskNotifier", ledger),
            o =>
            {
                o.Match = HookMatch.All;
                o.TaskKinds =
                [
                    TaskNotifyKind.Created,
                    TaskNotifyKind.Completed,
                    TaskNotifyKind.Cancelled,
                    TaskNotifyKind.Urged,
                    TaskNotifyKind.Entrusted,
                    TaskNotifyKind.Reopened
                ];
            });
    }

    /// <summary>官方门面挂载：Lifecycle + Completing + OnNextStepPrepare。</summary>
    public static IReadOnlyList<ISailApprovalBusiness> ApprovalHandlers(HookLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        return
        [
            new ScenarioApprovalProbe(ledger),
            new ScenarioGroupApprovalProbe(ledger)
        ];
    }

    static IReadOnlyDictionary<string, string> StatusPayload(FlowHookContext ctx)
    {
        var status = ctx.EventType switch
        {
            EventFireTypeEnum.OnProcessStarted => "started",
            EventFireTypeEnum.OnProcessCompleted => "completed",
            EventFireTypeEnum.OnProcessRejected => "rejected",
            EventFireTypeEnum.OnProcessTerminated => "terminated",
            _ => ctx.EventType.ToString()
        };
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["status"] = status,
            ["event"] = ctx.EventType.ToString(),
            ["processId"] = ctx.ProcessId ?? "",
            ["processCode"] = ctx.ProcessCode ?? ""
        };
    }

    /// <summary>审批门面探针：BizChannel=scenario，只记主实例业务回写，不记引擎 OnProcessCompleted。</summary>
    sealed class ScenarioApprovalProbe : SailApprovalBusinessBase
    {
        readonly HookLedger _ledger;

        public ScenarioApprovalProbe(HookLedger ledger) => _ledger = ledger;

        public override string BizChannel => "scenario";

        public override void OnNextStepPrepare(NextStepRouteBuilder route)
            => route.IfCondition<ScenarioApprovalDaysPrepare>(o =>
            {
                o.Order = 40;
                o.ProcessCodes = [H33ProcessCode];
            });

        public override HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
        {
            if (operation == FlowOperation.Run
                && string.Equals(ctx.ProcessId, H32ProcessId, StringComparison.OrdinalIgnoreCase))
            {
                return HookResult.Reject("approval completing blocked", "APPROVAL_BLOCK");
            }

            return null;
        }

        public override void OnFinish(SailApprovalBusinessContext ctx)
            => _ledger.Append("BizFinish", "OnFinish", ctx.ProcessInstanceId);

        public override void OnAborted(SailApprovalBusinessContext ctx)
            => _ledger.Append("BizAborted", "OnAborted", ctx.ProcessInstanceId);

        public override void OnReversed(SailApprovalBusinessContext ctx)
            => _ledger.Append("BizReversed", "OnReversed", ctx.ProcessInstanceId);
    }

    /// <summary>分组范围探针：仅 <c>sf:groupCode=approval-facade</c> 时回写。</summary>
    sealed class ScenarioGroupApprovalProbe : SailApprovalBusinessBase
    {
        readonly HookLedger _ledger;

        public ScenarioGroupApprovalProbe(HookLedger ledger) => _ledger = ledger;

        public override string BizChannel => ScenarioGroupChannel;
        public override string[]? GroupCodes => [ApprovalFacadeGroup];

        public override void OnFinish(SailApprovalBusinessContext ctx)
            => _ledger.Append("BizFinish", "OnFinish", ctx.ProcessInstanceId);

        public override void OnAborted(SailApprovalBusinessContext ctx)
            => _ledger.Append("BizAborted", "OnAborted", ctx.ProcessInstanceId);

        public override void OnReversed(SailApprovalBusinessContext ctx)
            => _ledger.Append("BizReversed", "OnReversed", ctx.ProcessInstanceId);
    }

    sealed class ScenarioApprovalDaysPrepare : NextStepPrepare
    {
        protected override void Contribute(NextStepRouteContext ctx)
            => SetIfAbsent(ctx, "days", "1");
    }
}
