using System;
using sailflow.hosting;
using sailflow.hooks;

namespace sailflow.biz.Approval;

/// <summary>可选空实现，业务 Handler 按需 override。</summary>
public abstract class SailApprovalBusinessBase : ISailApprovalBusiness
{
    public abstract string BizChannel { get; }

    /// <inheritdoc />
    [Obsolete("Use BizChannel")]
    public virtual string FormCode => BizChannel;

    public virtual string[]? GroupCodes => null;
    public virtual string[]? AppTypes => null;
    public virtual string[]? ProcessIds => null;

    public virtual void OnNextStepPrepare(NextStepRouteBuilder route) { }

    public virtual void OnInit(SailApprovalBusinessContext ctx) { }
    public virtual void OnQuery(SailApprovalBusinessContext ctx) { }
    public virtual void OnSubmit(SailApprovalBusinessContext ctx) { }
    public virtual void OnStarted(SailApprovalBusinessContext ctx) { }
    public virtual void OnItemConsent(SailApprovalBusinessContext ctx) { }
    public virtual void OnItemBackToModify(SailApprovalBusinessContext ctx) { }
    public virtual void OnItemRejected(SailApprovalBusinessContext ctx) { }
    public virtual void OnItemReleased(SailApprovalBusinessContext ctx) { }
    public virtual void OnConsent(SailApprovalBusinessContext ctx) { }
    public virtual void OnBackToModify(SailApprovalBusinessContext ctx) { }
    public virtual void OnCancel(SailApprovalBusinessContext ctx) { }
    public virtual void OnFinish(SailApprovalBusinessContext ctx) { }
    public virtual void OnAborted(SailApprovalBusinessContext ctx) { }
    public virtual void OnReversed(SailApprovalBusinessContext ctx) { }

    public virtual HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
        => null;
}
