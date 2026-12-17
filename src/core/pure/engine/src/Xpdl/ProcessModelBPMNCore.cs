using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.xml;
using sailflow.hub.Localize;
using sailflow.hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using sailflow.factory;
using sailflow.nextStep;
using sailflow.log;

namespace sailflow.xml
{
    internal class ProcessModelBPMNCore
    {
        /// <summary>
        /// 条件边有表达式但变量袋为空：按 false 不命中，并打 Warning（P1-N13）。
        /// Preview/Send 共用同一语义。
        /// </summary>
        internal static void LogEmptyConditionVariables(
            SailClient client,
            Transition transition,
            NextStepRoutePhase phase)
        {
            client?.Log?.Warning(
                SailLogCategories.Transition,
                "条件边有表达式但变量袋为空，按 false 不命中. transition={0} phase={1} expr={2}",
                transition?.TransitionId ?? "-",
                phase.ToString(),
                transition?.Condition?.ConditionText ?? "-");
        }

        /// <summary>
        /// 获取下一步节点列表，伴随运行时条件信息
        /// </summary>
        internal NextActivityMatchedResult GetNextActivityTreeListCore(SailClient client, IProcessModel processModel,
            string currentActivityId,
            string activityInstanceId,
            IDictionary<string, string> conditionKeyValuePair,
            SQLBuilder kit,
            FlowCommandContext context = null)
        {
            try
            {
                NextActivityMatchedResult result = null;
                NextActivityMatchedType resultType = NextActivityMatchedType.Unknown;

                // Client 级 Prepare：写同一条件袋（预览 / 发送同源）
                var currentActivity = processModel?.GetActivity(currentActivityId);
                conditionKeyValuePair = NextStepRouteRuntime.ApplyPrepare(
                    client,
                    conditionKeyValuePair,
                    currentActivity,
                    processModel?.ProcessEntity,
                    string.IsNullOrEmpty(activityInstanceId)
                        ? NextStepRoutePhase.Preview
                        : NextStepRoutePhase.Send,
                    context: context,
                    activityInstanceId: activityInstanceId);

                //创建“下一步节点”的根节点
                //Create the root node for the 'next step node'
                NextActivityComponent root = NextActivityComponents.CreateNextActivityComponent();

                //开始正常情况下的路径查找
                //Start normal path search
                List<Transition> transitionList = GetForwardTransitionList(client, processModel,
                    currentActivityId,
                    conditionKeyValuePair).ToList();

                if (transitionList.Count > 0)
                {
                    //遍历连线，获取下一步节点的列表
                    //Traverse the connection to obtain the list of next nodes
                    NextActivityComponent child = null;
                    foreach (Transition transition in transitionList)
                    {
                        // 残缺连线（无 targetRef / 目标活动不存在）：跳过，避免 ToActivity NRE
                        if (transition?.ToActivity == null)
                            continue;

                        if (XPDLHelper.IsSimpleComponentNode(transition.ToActivity.ActivityType) == true)
                        {
                            child = NextActivityComponents.CreateNextActivityComponent(transition, transition.ToActivity);
                        }
                        else if (XPDLHelper.IsGatewayComponentNode(transition.ToActivity.ActivityType) == true)
                        {
                            NextActivityScheduleBase activitySchedule = client.ProcessModelFactory.CreateActivityScheduleGateway(processModel,
                                transition.ToActivity.GatewayDetail.SplitJoinType,
                                activityInstanceId);

                            //获取网关后面的节点
                            //Get the nodes behind the gateway
                            child = activitySchedule.GetNextActivityListFromGateway(transition,
                                transition.ToActivity,
                                conditionKeyValuePair,
                                kit,
                                out resultType);
                        }
                        else if (XPDLHelper.IsCrossOverComponentNode(transition.ToActivity.ActivityType) == true)
                        {
                            //事件类型的特殊节点处理，跟网关类似
                            //Special node handling for event types, similar to gateways
                            NextActivityScheduleBase activitySchedule = DefaultProcessModelFactory.CreateActivityScheduleIntermediate(processModel);
                            child = activitySchedule.GetNextActivityListFromGateway(transition,
                                transition.ToActivity,
                                conditionKeyValuePair,
                                kit,
                                out resultType);
                        }
                        else
                        {
                            var errMsg = string.Format("Unknown node type：{0}", transition.ToActivity.ActivityType.ToString());
                            ILogManager.RecordLog(client, client.Messages.GetEngineMessage("processmodel.getnextactivitylist.error"),
                                LogEventType.Exception,
                                LogPriority.Normal,
                                null,
                                new WfXpdlException(errMsg));
                            throw new XmlDefinitionException(errMsg);
                        }

                        if (child != null)
                        {
                            root.Add(child);
                            resultType = NextActivityMatchedType.Successed;
                        }
                    }
                }
                else
                {
                    resultType = NextActivityMatchedType.NoneTransitionFilteredByCondition;
                }
                result = NextActivityMatchedResult.CreateNextActivityMatchedResultObject(resultType, root);
                return result;
            }
            catch (System.Exception e)
            {
                ILogManager.RecordLog(client, client.Messages.GetEngineMessage("processmodel.getnextactivitylist.error"),
                    LogEventType.Exception,
                    LogPriority.Normal,
                    null,
                    new WfXpdlException(e.Message));
                throw new WfXpdlException(client.Messages.GetEngineMessage("processmodel.getnextactivitylist.error", e.Message),
                    e);
            }
        }

        private IList<Transition> GetForwardTransitionList(
            SailClient client,
            IProcessModel processModel,
            string fromActivityId,
            IDictionary<string, string> conditionKeyValuePair)
        {
            var validTransitionList = new List<Transition>();
            var transitionList = ProcessModelHelper.GetForwardTransitionList(processModel.Process, fromActivityId);
            foreach (var transition in transitionList)
            {
                bool isValidTranstion = IsValidTransition(client, processModel, transition, conditionKeyValuePair);
                if (isValidTranstion) validTransitionList.Add(transition);
            }
            return validTransitionList;
        }

        /// <summary>
        /// 连线是否满足条件；条件为空时默认有效。
        /// </summary>
        private bool IsValidTransition(
            SailClient client,
            IProcessModel processModel,
            Transition transition,
            IDictionary<string, string> conditionKeyValuePair)
        {
            bool isValid = false;

            if (transition.Condition != null && !string.IsNullOrEmpty(transition.Condition.ConditionText))
            {
                if (conditionKeyValuePair != null && conditionKeyValuePair.Count != 0)
                {
                    isValid = ParseCondition(client, processModel, transition, conditionKeyValuePair);
                }
                else
                {
                    // 空袋：false + 日志（与 Send 正式路径同一语义）
                    LogEmptyConditionVariables(client, transition, NextStepRoutePhase.Send);
                }
            }
            else
            {
                isValid = true;
            }
            return isValid;
        }

        private bool ParseCondition(
            SailClient client,
            IProcessModel processModel,
            Transition transition,
            IDictionary<string, string> conditionKeyValuePair)
        {
            var expression = transition.Condition.ConditionText;
            var pipeline = NextStepConditionRequire.GetPipelineRequired(client);
            var entity = processModel?.ProcessEntity;
            // P1-N13：预览与发送共用 Send 语义，避免 Preview/Send 分叉
            return pipeline.Evaluate(new ConditionEvaluateContext
            {
                Sail = client,
                Expression = expression,
                Variables = conditionKeyValuePair,
                ProcessId = entity?.ProcessId,
                ProcessCode = entity?.ProcessCode,
                TransitionId = transition?.TransitionId,
                Phase = NextStepRoutePhase.Send
            });
        }
    }
}
