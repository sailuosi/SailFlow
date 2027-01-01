using sailflow.biz.Approval;
using sailflow.hosting;
using sailflow.hooks;

namespace SleveenAdmin.Sailflow.FormBiz;

/// <summary>§H：按 BizChannel 路由；同通道重复登记失败。HTTP 仍可用 FormCode 作为别名查找。</summary>
public sealed class SailFormBizRegistry
{
    readonly SailApprovalBusinessRegistry _inner;

    public SailFormBizRegistry(IEnumerable<ISailFormBizHandler> handlers)
    {
        _inner = new SailApprovalBusinessRegistry(handlers);
    }

    public ISailFormBizHandler? TryGet(string? bizChannel)
    {
        var h = _inner.TryGet(bizChannel);
        if (h == null) return null;
        return h as ISailFormBizHandler ?? new Wrapper(h);
    }

    public ISailFormBizHandler GetRequired(string bizChannel)
    {
        var h = TryGet(bizChannel);
        if (h == null)
            throw new InvalidOperationException(
                $"No form biz handler registered for BizChannel '{bizChannel}'.");
        return h;
    }

    public IReadOnlyCollection<string> RegisteredCodes => _inner.RegisteredCodes;

    sealed class Wrapper(ISailApprovalBusiness inner) : ISailFormBizHandler
    {
        public string BizChannel => inner.BizChannel;
        public string[]? GroupCodes => inner.GroupCodes;
        public string[]? AppTypes => inner.AppTypes;
        public string[]? ProcessIds => inner.ProcessIds;
        public void OnNextStepPrepare(NextStepRouteBuilder route) => inner.OnNextStepPrepare(route);
        public void OnInit(SailApprovalBusinessContext ctx) => inner.OnInit(ctx);
        public void OnQuery(SailApprovalBusinessContext ctx) => inner.OnQuery(ctx);
        public void OnSubmit(SailApprovalBusinessContext ctx) => inner.OnSubmit(ctx);
        public void OnStarted(SailApprovalBusinessContext ctx) => inner.OnStarted(ctx);
        public void OnItemConsent(SailApprovalBusinessContext ctx) => inner.OnItemConsent(ctx);
        public void OnItemBackToModify(SailApprovalBusinessContext ctx) => inner.OnItemBackToModify(ctx);
        public void OnItemRejected(SailApprovalBusinessContext ctx) => inner.OnItemRejected(ctx);
        public void OnItemReleased(SailApprovalBusinessContext ctx) => inner.OnItemReleased(ctx);
        public void OnConsent(SailApprovalBusinessContext ctx) => inner.OnConsent(ctx);
        public void OnBackToModify(SailApprovalBusinessContext ctx) => inner.OnBackToModify(ctx);
        public void OnCancel(SailApprovalBusinessContext ctx) => inner.OnCancel(ctx);
        public void OnFinish(SailApprovalBusinessContext ctx) => inner.OnFinish(ctx);
        public void OnAborted(SailApprovalBusinessContext ctx) => inner.OnAborted(ctx);
        public void OnReversed(SailApprovalBusinessContext ctx) => inner.OnReversed(ctx);
        public HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
            => inner.OnCompleting(operation, ctx);
    }
}
