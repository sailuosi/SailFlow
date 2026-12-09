using System;
using mooSQL.data;
using sailflow.utils;
using sailflow.data;
using sailflow.xml;

namespace sailflow.run;
/// <summary>
/// B · 节点 Mediator 执行表面（工厂 Create 产物）：执行工作项，并创建下游活动/任务/轨迹。
/// 不承载 NextStep/Assignee 扩展策略；只消费已算好的下一步与办理人资源。
/// </summary>
public interface INodeMediator
{
    /// <summary>当前连线/节点执行上下文。</summary>
    LinkContext LinkContext { get; }

    /// <summary>执行当前活动实例上的工作项（人工办结后的自动续推等）。</summary>
    void ExecuteWorkItem(ActivityInstanceEntity activityInstance);

    /// <summary>创建目标活动实例、任务与转移轨迹（一次向前推进）。</summary>
    void CreateActivityTaskTransitionInstance(
        Activity toActivity,
        ProcessInstanceEntity processInstance,
        ActivityInstanceEntity fromActivityInstance,
        string transitionId,
        TransitionTypeEnum transitionType,
        TransitionFlyingTypeEnum flyingType,
        ActivityResource activityResource,
        SQLBuilder kit);

    /// <summary>本次调解产生的诊断/提示消息。</summary>
    string GetNodeMediatedMessage();
}
