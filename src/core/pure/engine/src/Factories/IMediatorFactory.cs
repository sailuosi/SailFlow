using mooSQL.data;
using sailflow.run;
using sailflow.events;
using sailflow.xml;

namespace sailflow.factory;
/// <summary>
/// A · Mediator 工厂槽（可覆写）：按节点类型创建 B 级 Mediator / 事件服务 / 退回执行表面。
/// </summary>
public interface IMediatorFactory
{
    /// <summary>创建节点内事件/委托上下文服务。</summary>
    EventServiceBase CreateEventService(
        EventScopeTypeEnum scopeType, SQLBuilder kit, EventContext context);

    /// <summary>创建退回执行器。</summary>
    INodeSendBack CreateNodeSendBack(
        SendBackOperation sendbackOperation, SQLBuilder kit);

    /// <summary>创建普通节点 Mediator。</summary>
    INodeMediator CreateNodeMediator(
        ActivityForwardContext forwardContext, SQLBuilder kit);

    /// <summary>创建网关 Mediator。</summary>
    INodeMediatorGateway CreateNodeMediatorGateway(
        Activity gActivity, IProcessModel processModel, SQLBuilder kit);

    /// <summary>创建事件节点 Mediator。</summary>
    INodeMediator CreateNodeMediatorEvent(
        ActivityForwardContext forwardContext,
        Activity eventActivity,
        IProcessModel processModel,
        SQLBuilder kit);

    /// <summary>创建结束节点 Mediator。</summary>
    INodeMediator CreateNodeMediatorEnd(
        ActivityForwardContext forwardContext,
        Activity endActivity,
        SQLBuilder kit);

    /// <summary>创建子流程节点 Mediator（带前进上下文）。</summary>
    INodeMediator CreateNodeMediatorSubProcess(
        ActivityForwardContext forwardContext, Activity activity, SQLBuilder kit);

    /// <summary>创建子流程节点 Mediator（仅活动）。</summary>
    INodeMediator CreateNodeMediatorSubProcess(Activity activity, SQLBuilder kit);
}
