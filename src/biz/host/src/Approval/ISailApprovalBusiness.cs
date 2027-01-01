using System;
using sailflow.hosting;
using sailflow.hooks;

namespace sailflow.biz.Approval;

/// <summary>
/// 审批业务门面：一业务一类，路由键为 <see cref="BizChannel"/>。
/// 终态二分：到 End → <see cref="OnFinish"/>；未到 End → <see cref="OnAborted"/>。
/// </summary>
public interface ISailApprovalBusiness
{
    /// <summary>路由键，与实例 / Runner 的 BizChannel 对齐。</summary>
    string BizChannel { get; }

    /// <summary>已废弃，改用 <see cref="BizChannel"/>。</summary>
    [Obsolete("Use BizChannel")]
    string FormCode => BizChannel;

    /// <summary>定义级分组（BPMN <c>sf:groupCode</c>）；空=不限。</summary>
    string[]? GroupCodes => null;

    /// <summary>定义级分类（ProcessEntity.AppType）；空=不限。</summary>
    string[]? AppTypes => null;

    /// <summary>流程定义 Id；空=不限。</summary>
    string[]? ProcessIds => null;

    /// <summary>
    /// 登记本业务的下一跳 Prepare。默认空实现。
    /// UseApprovalBusiness 挂载时对每个已登记 Handler 调用一次，并传入同一个 NextStepRouteBuilder。
    /// </summary>
    void OnNextStepPrepare(NextStepRouteBuilder route) { }

    /// <summary>业务初始化（注册/装载时）。</summary>
    void OnInit(SailApprovalBusinessContext ctx);
    /// <summary>查询/加载业务单据。</summary>
    void OnQuery(SailApprovalBusinessContext ctx);

    /// <summary>首次提交：落业务表并写出 BizPK / Conditions；Start 由 Host 模板调用。</summary>
    void OnSubmit(SailApprovalBusinessContext ctx);

    /// <summary>StartProcess 成功后回写实例 Id 等。</summary>
    void OnStarted(SailApprovalBusinessContext ctx);

    /// <summary>同意/继续办理节点回调。</summary>
    void OnItemConsent(SailApprovalBusinessContext ctx) { }
    void OnItemBackToModify(SailApprovalBusinessContext ctx) { }
    void OnItemRejected(SailApprovalBusinessContext ctx) { }
    void OnItemReleased(SailApprovalBusinessContext ctx) { }
    void OnConsent(SailApprovalBusinessContext ctx);
    /// <summary>退回修改回调。</summary>
    void OnBackToModify(SailApprovalBusinessContext ctx);
    /// <summary>取消办理回调。</summary>
    void OnCancel(SailApprovalBusinessContext ctx);

    /// <summary>到达结束节点的办结；<see cref="SailApprovalBusinessContext.Outcome"/> 区分通过/驳回。</summary>
    void OnFinish(SailApprovalBusinessContext ctx);

    /// <summary>未到结束节点的终局（关闭/取消/作废/终止/撤回等）。</summary>
    void OnAborted(SailApprovalBusinessContext ctx);

    /// <summary>返签：实例从终态拉回审批中。</summary>
    void OnReversed(SailApprovalBusinessContext ctx);

    /// <summary>
    /// 办理前 Gate（Completing）。返回 null 或 Ok 通过；Reject 拦下；抛错 FailFast。
    /// </summary>
    HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx);
}
