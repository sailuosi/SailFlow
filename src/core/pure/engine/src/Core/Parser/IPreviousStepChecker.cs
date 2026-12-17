using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.assignee;
using sailflow.utils;
using sailflow.hooks;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.run;
/// <summary>
/// 上一跳/退回可达性检查：根据运行节点与轨迹推演可退目标，并标出是否已越过网关。
/// 供退回命令与办理页选退目标使用；不改写流转内核。
/// 契约位于 pure；默认实现在 sailflow.runtime。
/// </summary>
public interface IPreviousStepChecker
{
    /// <summary>按待办 Id 取可退上一跳活动树；<paramref name="hasGatewayPassed"/> 标是否已越过网关。</summary>
    IList<NodeView> GetPreviousActivityTree(string taskId, out Boolean hasGatewayPassed);

    /// <summary>按命令上下文取可退上一跳活动树。</summary>
    IList<NodeView> GetPreviousActivityTree(FlowCommandContext context, out Boolean hasGatewayPassed);

    /// <summary>按运行节点与模型取上一跳活动列表。</summary>
    IList<Activity> GetPreviousActivityList(ActivityInstanceEntity runningNode, IProcessModel processModel, out Boolean hasGatewayPassed);

    /// <summary>多实例节点中按完成序取前一兄弟实例。</summary>
    ActivityInstanceEntity GetPreviousOfMultipleInstanceNode(string mainActivityInstanceId, string activityInstanceId, float completeOrder);

    /// <summary>取上一跳活动实例列表；可回溯退回来源。</summary>
    IList<ActivityInstanceEntity> GetPreviousActivityInstanceList(ActivityInstanceEntity runningNode, bool isLookUpBackSource, out bool hasPassedGatewayNode);

    /// <summary>取上一跳活动实例列表（共用事务 kit）。</summary>
    IList<ActivityInstanceEntity> GetPreviousActivityInstanceList(SQLBuilder kit, ActivityInstanceEntity runningNode, bool isLookUpBackSource, out bool hasPassedGatewayNode);
}
