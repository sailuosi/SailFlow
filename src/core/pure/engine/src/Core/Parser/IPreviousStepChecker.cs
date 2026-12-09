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
    IList<NodeView> GetPreviousActivityTree(string taskId, out Boolean hasGatewayPassed);

    IList<NodeView> GetPreviousActivityTree(FlowCommandContext context, out Boolean hasGatewayPassed);

    IList<Activity> GetPreviousActivityList(ActivityInstanceEntity runningNode, IProcessModel processModel, out Boolean hasGatewayPassed);

    ActivityInstanceEntity GetPreviousOfMultipleInstanceNode(string mainActivityInstanceId, string activityInstanceId, float completeOrder);

    IList<ActivityInstanceEntity> GetPreviousActivityInstanceList(ActivityInstanceEntity runningNode, bool isLookUpBackSource, out bool hasPassedGatewayNode);
}
