using sailflow.utils;
using sailflow.result;
using sailflow.xml;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sailflow.run{
    /// <summary>
    /// 工作流图执行器：遍历活动节点、处理网关、委托单节点执行。
    /// </summary>
    public class WorkflowNodeRunner
    {
        private readonly IProcessModel _processModel;
        private readonly IWorkflowActivityExecutor _activityExecutor;

        /// <summary>
        /// 初始化 WorkflowNodeRunner 的新实例。
        /// </summary>
        public WorkflowNodeRunner(IProcessModel processModel, IWorkflowActivityExecutor activityExecutor)
        {
            _processModel = processModel ?? throw new ArgumentNullException(nameof(processModel));
            _activityExecutor = activityExecutor ?? throw new ArgumentNullException(nameof(activityExecutor));
        }

        /// <summary>
        /// 从给定开始节点沿图执行
        /// </summary>
        public void Run(Activity startActivity, AutoExecutionContext context, WfExecutedResult result)
        {
            RunThroughlyCurrentNode(startActivity, context, result);
        }

        /// <summary>
        /// 递归执行活动节点
        /// </summary>
        public void RunThroughlyCurrentNode(Activity currentActivity,
            AutoExecutionContext context,
            WfExecutedResult result)
        {
            if (result.Status != WfExecutedStatus.Success)
                return;

            int incomingCount = _processModel.GetBackwardTransitionListCount(currentActivity.ActivityId);
            if (incomingCount > 1)
            {
                if (!context.JoinReachedCounts.TryGetValue(currentActivity.ActivityId, out int reached))
                    reached = 0;
                context.JoinReachedCounts[currentActivity.ActivityId] = reached + 1;
                if (reached + 1 < incomingCount)
                    return;
            }

            if (context.ExecutedActivityIds.Contains(currentActivity.ActivityId))
                return;

            context.ExecutedActivityIds.Add(currentActivity.ActivityId);

            if (currentActivity.ActivityType == ActivityTypeEnum.EndNode)
            {
                _activityExecutor.ExecuteEndActivity(currentActivity, context);
                return;
            }

            _activityExecutor.ExecuteActivity(currentActivity, context, result);

            if (result.Status != WfExecutedStatus.Success)
                return;

            var nextMatchedResult = GetNextActivityTree(currentActivity, context);

            if (nextMatchedResult == null || nextMatchedResult.MatchedType != NextActivityMatchedType.Successed
                || nextMatchedResult.Root == null || !nextMatchedResult.Root.HasChildren)
            {
                if (currentActivity.ActivityType != ActivityTypeEnum.EndNode)
                {
                    result.Status = WfExecutedStatus.Failed;
                    result.Message = $"No next activities found for activity: {currentActivity.ActivityId}";
                }
                return;
            }

            ContinueRunForwardRecursively(currentActivity, nextMatchedResult.Root, context, result);
        }

        /// <summary>
        /// 按树递归遍历下一节点
        /// </summary>
        public void ContinueRunForwardRecursively(Activity fromActivity,
            NextActivityComponent root,
            AutoExecutionContext context,
            WfExecutedResult result)
        {
            if (result.Status != WfExecutedStatus.Success)
                return;

            var nextActivities = GetNextActivitiesFromRoot(root);
            if (nextActivities == null || nextActivities.Count == 0)
                return;

            if (IsGatewayNode(fromActivity) && fromActivity.GatewayDetail != null)
            {
                HandleGatewayNode(fromActivity, nextActivities, context, result);
            }
            else
            {
                foreach (var nextActivity in nextActivities)
                {
                    RunThroughlyCurrentNode(nextActivity, context, result);
                    if (result.Status != WfExecutedStatus.Success)
                        break;
                }
            }
        }

        /// <summary>
        /// 获取下一步活动树（接口与引擎 WorkflowService / NodeMediator 一致）。
        /// </summary>
        public NextActivityMatchedResult GetNextActivityTree(Activity currentActivity, AutoExecutionContext context)
        {
            var activityResource = new ActivityResource(context.Context, null);
            return _processModel.GetNextActivityTreeListRuntime(
                currentActivity.ActivityId,
                null,
                context.Variables,
                activityResource,
                (a, b) => true,
                null);
        }

        /// <summary>
        /// 收集根节点的直接子活动
        /// </summary>
        public IList<Activity> GetNextActivitiesFromRoot(NextActivityComponent root)
        {
            var activities = new List<Activity>();
            if (root == null)
                return activities;
            if (!root.HasChildren)
            {
                if (root.Activity != null)
                    activities.Add(root.Activity);
                return activities;
            }
            foreach (NextActivityComponent comp in root)
            {
                if (comp?.Activity != null)
                    activities.Add(comp.Activity);
            }
            return activities;
        }

        /// <summary>
        /// 按 DirectionType 处理网关节点
        /// </summary>
        public void HandleGatewayNode(Activity gatewayNode,
            IList<Activity> nextActivities,
            AutoExecutionContext context,
            WfExecutedResult result)
        {
            if (gatewayNode == null || gatewayNode.GatewayDetail == null)
            {
                result.Status = WfExecutedStatus.Failed;
                result.Message = $"Invalid gateway node: {gatewayNode?.ActivityId}";
                return;
            }

            var directionType = gatewayNode.GatewayDetail.DirectionType;

            switch (directionType)
            {
                case GatewayDirectionEnum.AndSplit:
                case GatewayDirectionEnum.AndJoin:
                case GatewayDirectionEnum.AndSplitMI:
                case GatewayDirectionEnum.AndJoinMI:
                    HandleAndGatewayNode(nextActivities, context, result);
                    break;

                case GatewayDirectionEnum.XOrSplit:
                case GatewayDirectionEnum.XOrJoin:
                    HandleXOrGatewayNode(gatewayNode, nextActivities, context, result);
                    break;

                case GatewayDirectionEnum.OrSplit:
                case GatewayDirectionEnum.OrJoin:
                case GatewayDirectionEnum.ApprovalOrSplit:
                case GatewayDirectionEnum.EOrJoin:
                    HandleOrGatewayNode(gatewayNode, nextActivities, context, result);
                    break;

                case GatewayDirectionEnum.None:
                default:
                    foreach (var nextActivity in nextActivities)
                    {
                        RunThroughlyCurrentNode(nextActivity, context, result);
                        if (result.Status != WfExecutedStatus.Success)
                            break;
                    }
                    break;
            }
        }

        /// <summary>
        /// HandleAndGatewayNode。
        /// </summary>
        public void HandleAndGatewayNode(IList<Activity> nextActivities,
            AutoExecutionContext context,
            WfExecutedResult result)
        {
            foreach (var nextActivity in nextActivities)
            {
                RunThroughlyCurrentNode(nextActivity, context, result);
                if (result.Status != WfExecutedStatus.Success)
                    break;
            }
        }

        /// <summary>
        /// HandleXOrGatewayNode。
        /// </summary>
        public void HandleXOrGatewayNode(Activity gatewayNode,
            IList<Activity> nextActivities,
            AutoExecutionContext context,
            WfExecutedResult result)
        {
            Activity matchedActivity = null;

            foreach (var nextActivity in nextActivities)
            {
                var transition = _processModel.GetForwardTransition(gatewayNode.ActivityId, nextActivity.ActivityId);
                if (transition != null)
                {
                    if (EvaluateCondition(transition, context.Variables))
                    {
                        matchedActivity = nextActivity;
                        break;
                    }
                }
                else
                {
                    if (matchedActivity == null)
                        matchedActivity = nextActivity;
                }
            }

            if (matchedActivity != null)
            {
                RunThroughlyCurrentNode(matchedActivity, context, result);
            }
            else
            {
                result.Status = WfExecutedStatus.Failed;
                result.Message = $"No matching branch found for XOR gateway: {gatewayNode.ActivityId}";
            }
        }

        /// <summary>
        /// HandleOrGatewayNode。
        /// </summary>
        public void HandleOrGatewayNode(Activity gatewayNode,
            IList<Activity> nextActivities,
            AutoExecutionContext context,
            WfExecutedResult result)
        {
            bool hasMatch = false;

            foreach (var nextActivity in nextActivities)
            {
                var transition = _processModel.GetForwardTransition(gatewayNode.ActivityId, nextActivity.ActivityId);
                if (transition != null)
                {
                    if (EvaluateCondition(transition, context.Variables))
                    {
                        hasMatch = true;
                        RunThroughlyCurrentNode(nextActivity, context, result);
                        if (result.Status != WfExecutedStatus.Success)
                            break;
                    }
                }
                else
                {
                    hasMatch = true;
                    RunThroughlyCurrentNode(nextActivity, context, result);
                    if (result.Status != WfExecutedStatus.Success)
                        break;
                }
            }

            if (!hasMatch)
            {
                result.Status = WfExecutedStatus.Failed;
                result.Message = $"No matching branch found for OR gateway: {gatewayNode.ActivityId}";
            }
        }

        /// <summary>
        /// EvaluateCondition。
        /// </summary>
        public bool EvaluateCondition(Transition transition, IDictionary<string, string> variables)
        {
            if (transition == null || transition.Condition == null)
                return true;

            var condition = transition.Condition.ConditionText;
            if (string.IsNullOrEmpty(condition))
                return true;

            try
            {
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// IsGatewayNode。
        /// </summary>
        public static bool IsGatewayNode(Activity activity)
        {
            return activity.ActivityType == ActivityTypeEnum.GatewayNode;
        }
    }
}
