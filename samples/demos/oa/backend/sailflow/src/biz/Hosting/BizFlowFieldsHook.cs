using sailflow.events;
using sailflow.hooks;
using sailflow.hosting;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Biz.Hosting;

/// <summary>
/// Sync：任务创建 / 办结类事件 → 回写业务表 FlowProgress / FlowBizState（及终态进度）。
/// </summary>
public sealed class BizFlowFieldsHook(SailClient sail) : FlowHookBase
{
    public const string HookName = "oa.biz.flow.fields";

    readonly BizFlowFieldsRouter _router = new(sail);

    public override string Name => HookName;
    public override string Title => "业务表流程进度/bizState 回写";

    public override void Handle(FlowHookContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizChannel) || string.IsNullOrWhiteSpace(ctx.BizPK))
            return;

        var kit = ctx.RequireKit(Name);
        var state = BizFlowFieldsRouter.TryResolveProcessState(kit, ctx.ProcessInstanceId)
                    ?? (short)ProcessStateEnum.Running;
        var activityName = BizFlowFieldsRouter.TryResolveActivityName(kit, ctx.TaskId, ctx.ActivityInstanceId)
                           ?? ctx.ActivityCode;
        var progress = BizFlowFields.FormatProgress(state, activityName);
        int? bizState = ctx.ActivityBizState != 0 ? ctx.ActivityBizState : null;

        var patch = new BizFlowFields.Patch
        {
            FlowNo = string.IsNullOrWhiteSpace(ctx.ProcessCode) ? null : ctx.ProcessCode.Trim(),
            FlowProgress = progress,
            FlowBizState = bizState,
            FlowStarted = 1
        };

        _router.Apply(ctx.BizChannel, ctx.BizPK, patch, kit);
    }
}
