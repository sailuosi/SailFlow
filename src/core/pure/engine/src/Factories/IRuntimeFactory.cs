using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.utils;
using sailflow.data;
using sailflow.run;
using sailflow.result;
using sailflow.xml;

namespace sailflow.factory;
/// <summary>
/// A · Runtime 工厂槽（可覆写）：按命令类型创建 B 级 <see cref="IWfRuntime"/> 编排袋，以及活动资源袋。
/// </summary>
public interface IRuntimeFactory
{
    /// <summary>由下一步办理人映射构造活动资源袋。</summary>
    ActivityResource CreateActivityResource(
        FlowCommandContext context,
        IDictionary<string, PerformerList> nextActivityPerformers,
        IDictionary<string, string> conditionValuePair = null);

    /// <summary>由下一步组件树构造活动资源袋。</summary>
    ActivityResource CreateActivityResource(
        IProcessModel processModel,
        NextActivityComponent root,
        FlowCommandContext context,
        IDictionary<string, string> conditionValuePair);

    /// <summary>启动主流程。</summary>
    IWfRuntime CreateRuntimeInstanceStartup(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>启动子流程。</summary>
    IWfRuntime CreateRuntimeInstanceStartupSub(
        FlowCommandContext context,
        ProcessInstanceEntity processInstance,
        SubProcessNode subProcessNode,
        PerformerList performerList,
        SQLBuilder kit,
        ref WfExecutedResult result);

    /// <summary>人工办理推进（同意/发送等）。</summary>
    IWfRuntime CreateRuntimeInstanceAppRunning(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>人工办理推进（异步）。</summary>
    Task<(IWfRuntime Manager, WfExecutedResult Result)> CreateRuntimeInstanceAppRunningAsync(
        FlowCommandContext context, SQLBuilder kit, CancellationToken cancellationToken);

    /// <summary>自动节点连续跑。</summary>
    IWfRuntime CreateRuntimeInstanceRunAuto(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>自动节点连续跑（异步）。</summary>
    Task<(IWfRuntime Manager, WfExecutedResult Result)> CreateRuntimeInstanceRunAutoAsync(
        FlowCommandContext context, SQLBuilder kit, CancellationToken cancellationToken);

    /// <summary>撤回。</summary>
    IWfRuntime CreateRuntimeInstanceWithdraw(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>撤回（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceWithdraw(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>退回。</summary>
    IWfRuntime CreateRuntimeInstanceSendBack(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>退回（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceSendBack(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>退回后重发。</summary>
    IWfRuntime CreateRuntimeInstanceResend(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>退回后重发（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceResend(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>改签/修订。</summary>
    IWfRuntime CreateRuntimeInstanceRevise(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>改签/修订（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceRevise(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>反转/撤销类命令。</summary>
    IWfRuntime CreateRuntimeInstanceReverse(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>反转/撤销（与办理事务共用 kit；按 ProcessInstanceId 定位）。</summary>
    IWfRuntime CreateRuntimeInstanceReverse(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>拒绝。</summary>
    IWfRuntime CreateRuntimeInstanceReject(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>拒绝（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceReject(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>关闭流程。</summary>
    IWfRuntime CreateRuntimeInstanceClose(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>关闭流程（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceClose(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>跳转。</summary>
    IWfRuntime CreateRuntimeInstanceJump(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>跳转（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceJump(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);

    /// <summary>加签。</summary>
    IWfRuntime CreateRuntimeInstanceSignForward(
        FlowCommandContext context, ref WfExecutedResult result);

    /// <summary>加签（与办理事务共用 kit）。</summary>
    IWfRuntime CreateRuntimeInstanceSignForward(
        FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result);
}
