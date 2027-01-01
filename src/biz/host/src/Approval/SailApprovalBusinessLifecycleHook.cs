using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.utils;
using sailflow.data;
using sailflow.hooks;

namespace sailflow.biz.Approval;

/// <summary>
/// Sync：引擎终态事件 → <see cref="ISailApprovalBusiness.OnFinish"/> / <see cref="ISailApprovalBusiness.OnAborted"/> / <see cref="ISailApprovalBusiness.OnReversed"/>。
/// 失败即抛（FailFast）；勿另挂第二套终态回写 Hook。子流程实例不回写业务单据。
/// </summary>
public sealed class SailApprovalBusinessLifecycleHook : FlowHookBase
{
    public const string HookName = "sail.approval.lifecycle";

    readonly SailApprovalBusinessRegistry _registry;

    public SailApprovalBusinessLifecycleHook(SailApprovalBusinessRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public SailApprovalBusinessLifecycleHook(IEnumerable<ISailApprovalBusiness> handlers)
        : this(new SailApprovalBusinessRegistry(handlers))
    {
    }

    public override string Name => HookName;
    public override string Title => "审批业务终态回写";

    public override void Handle(FlowHookContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizChannel)) return;
        var handler = _registry.TryGet(ctx.BizChannel);
        if (handler == null) return;
        if (!SailApprovalBusinessScope.Matches(handler, ctx)) return;
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;

        var row = TryReadProcessInstance(ctx);
        if (row == null)
            return;
        if (IsSubProcessInstance(row))
            return;
        if (row.ProcessState is not short s)
            return;
        var state = (ProcessStateEnum)s;
        var decision = SailApprovalLifecycleMapper.Map(ctx.EventType, state, ctx.Operation);


        var bizCtx = new SailApprovalBusinessContext
        {
            BizChannel = ctx.BizChannel,
            BizPK = ctx.BizPK,
            ProcessId = ctx.ProcessId ?? "",
            Version = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version,
            ProcessInstanceId = string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)
                ? ""
                : ctx.ProcessInstanceId.Trim(),
            FinishEvent = ctx.EventType,
            Outcome = decision.Outcome,
            AbortKind = decision.AbortKind,
            FissionLiveCount = ctx.FissionLiveCount,
            FissionRejectedCount = ctx.FissionRejectedCount,
            Kit = ctx.Kit
        };

        if (ctx.FissionChanges != null)
        {
            foreach (var item in ctx.FissionChanges)
            {
                bizCtx.Item = item;
                switch (ctx.EventType)
                {
                    case sailflow.events.EventFireTypeEnum.OnItemConsent: handler.OnItemConsent(bizCtx); break;
                    case sailflow.events.EventFireTypeEnum.OnItemBackToModify: handler.OnItemBackToModify(bizCtx); break;
                    case sailflow.events.EventFireTypeEnum.OnItemRejected: handler.OnItemRejected(bizCtx); break;
                    case sailflow.events.EventFireTypeEnum.OnItemReleased: handler.OnItemReleased(bizCtx); break;
                }
            }
            return;
        }
        if (decision.Kind == SailApprovalLifecycleKind.None) return;
        if (decision.Kind == SailApprovalLifecycleKind.Finish)
            handler.OnFinish(bizCtx);
        else if (decision.Kind == SailApprovalLifecycleKind.Reverse)
            handler.OnReversed(bizCtx);
        else
            handler.OnAborted(bizCtx);
    }

    static ProcessInstanceEntity? TryReadProcessInstance(FlowHookContext ctx)
    {
        if (ctx.Kit == null || string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            return null;
        try
        {
            return ctx.Kit.findRowById<ProcessInstanceEntity>(ctx.ProcessInstanceId.Trim());
        }
        catch
        {
            return null;
        }
    }

    /// <summary>与 <c>ProcessInstanceManager.IsSubProcess</c> 同口径：唤起活动实例与活动定义均非空。</summary>
    static bool IsSubProcessInstance(ProcessInstanceEntity row)
        => !string.IsNullOrWhiteSpace(row.InvokedActInstanceId)
           && !string.IsNullOrEmpty(row.InvokedActivityId);
}
