
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.hub.Localize;
using sailflow.xml;
using sailflow.run;

using sailflow.hosting;
namespace sailflow.run{
    /// <summary>
    /// 中间事件节点(条件)处理类
    /// </summary>
    internal class NodeMediatorInterConditional : NodeMediator, ICreatedAutomaticlly, ICompletedAutomaticlly
    {
        internal NodeMediatorInterConditional(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
        {

        }

        /// <summary>
        /// 自动创建：挂起等待条件满足（推进走 InterConditionalGo）
        /// </summary>
        public ActivityInstanceEntity CreatedAutomaticlly(Activity toActivity, ProcessInstanceEntity processInstance, FlowCommandContext context, SQLBuilder kit)
        {
            var condActivityInstance = CreateActivityInstanceObject(toActivity, processInstance, context);
            //保存下一步办理人信息
            condActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(context.NextActivityPerformers, Sail.JsonSerializer);
            condActivityInstance.SignIds = WfDefine.SYSTEM_JOBTIMER_USER_ID;
            condActivityInstance.SignNames = WfDefine.SYSTEM_JOBTIMER_USER_NAME;
            condActivityInstance.ActivityState = (short)ActivityStateEnum.Running;

            //作业定时器信息
            condActivityInstance.JobTimerType = (short)JobTimerTypeEnum.Conditional;
            condActivityInstance.JobTimerStatus = (short)JobTimerStatusEnum.Ready;
            condActivityInstance.TriggerExpression = toActivity.TriggerDetail.Expression;

            base.InsertActivityInstance(condActivityInstance,
                kit);

            return condActivityInstance;
        }

        public override void ExecuteWorkItem(ActivityInstanceEntity activityInstance)
        {
            try
            {
                OnBeforeExecuteWorkItem();

                OnAfterExecuteWorkItem();
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        #region ICompleteAutomaticlly Member
        /// <summary>
        /// 首跳挂起：只挂转入边与系统待办，不 Complete
        /// </summary>
        public NodeAutoExecutedResult CompleteAutomaticlly(ProcessInstanceEntity processInstance,
            string transitionId,
            Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            Activity toActivity,
            ActivityInstanceEntity toActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            LinkContext.CurrentActivityInstance = toActivityInstance;

            //写入转移实例数据
            base.InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                TransitionTypeEnum.Forward,
                TransitionFlyingTypeEnum.NotFlying,
                context,
                kit);

            //插入任务数据
            var tm = Sail.ManagerFactory.Tasks;
            var newTaskId = tm.Insert(kit, toActivityInstance,
                new Performer(WfDefine.SYSTEM_JOBTIMER_USER_ID, WfDefine.SYSTEM_JOBTIMER_USER_NAME)
                {
                    SignKind = (int)SignKindEnum.Fake,
                    TaskType = (short)TaskTypeEnum.Automantic
                },
                context);

            return NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.WaitingForStimulus);
        }
        #endregion
    }
}
