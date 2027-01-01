using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using sailflow.data;
using mooSQL.data;
using sailflow.hub.Localize;
using sailflow.utils;
using sailflow.xml;
using sailflow.run;


using sailflow.hosting;
namespace sailflow.run{
    /// <summary>
    /// 开始节点执行器
    /// </summary>
    internal class NodeMediatorStartConditional : NodeMediator
    {
        internal NodeMediatorStartConditional(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
        {

        }

        /// <summary>
        /// 执行工作项
        /// </summary>
        public override void ExecuteWorkItem(ActivityInstanceEntity activityInstance)
        {
            try
            {
                //判断条件表达式是否满足（须已配置 NextStep Evaluator；无静默回落）
                var expression = ActivityForwardContext.CurrentActivity.TriggerDetail.Expression;
                var dvKeyValuePair = ActivityForwardContext.ActivityResource.Context.Conditions;

                var pipeline = sailflow.nextStep.NextStepConditionRequire.GetPipelineRequired(Sail);
                var pe = ActivityForwardContext.ProcessModel?.ProcessEntity;
                var cmd = ActivityForwardContext.ActivityResource?.Context;
                var result = pipeline.Evaluate(new sailflow.nextStep.ConditionEvaluateContext
                {
                    Sail = Sail,
                    Expression = expression,
                    Variables = dvKeyValuePair,
                    ProcessId = pe?.ProcessId,
                    ProcessCode = pe?.ProcessCode,
                    BizChannel = cmd?.BizChannel,
                    BizType = cmd?.BizType,
                    CurrentActivityId = ActivityForwardContext.CurrentActivity?.ActivityId,
                    CurrentActivityCode = ActivityForwardContext.CurrentActivity?.ActivityCode,
                    Phase = sailflow.nextStep.NextStepRoutePhase.Send
                });

                if (result == true)
                {
                    var pim = Sail.ProcessInstances;
                    var kit = Kit;
                    var newId = pim.Insert(kit, ActivityForwardContext.ProcessInstance,
                        ActivityForwardContext.ActivityResource?.Context);
                    ActivityForwardContext.ProcessInstance.ProcessInstanceId = newId;

                    //工作项执行前
                    OnBeforeExecuteWorkItem();

                    CompleteAutomaticlly(ActivityForwardContext.ProcessInstance,
                        ActivityForwardContext.ActivityResource,
                        Kit);

                    //工作项执行后
                    OnAfterExecuteWorkItem();

                    //执行开始节点后的后续节点集合
                    ContinueForwardCurrentNode(ActivityForwardContext.IsNotParsedByTransition, Kit);
                }
                else
                {
                    throw new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediatorstartconditional.ExecuteWorkItem.exception"));
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        /// <summary>
        /// 置开始节点为结束状态
        /// </summary>
        /// <param name="processInstance"></param>
        /// <param name="activityResource"></param>
        /// <param name="kit"></param>
        /// <returns></returns>
        private NodeAutoExecutedResult CompleteAutomaticlly(ProcessInstanceEntity processInstance,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            var fromActivityInstance = CreateActivityInstanceObject(LinkContext.FromActivity, processInstance, activityResource.Context);

            IActivityInstanceManager.Insert(kit, fromActivityInstance);

            IActivityInstanceManager.Complete(kit, fromActivityInstance.ActivityInstanceId, activityResource.Context);

            fromActivityInstance.ActivityState = (short)ActivityStateEnum.Completed;
            LinkContext.FromActivityInstance = fromActivityInstance;

            NodeAutoExecutedResult result = NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.Successed);
            return result;
        }
    }
}
