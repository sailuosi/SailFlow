using System.Linq;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.result;
using sailflow.run;

using sailflow.factory;
using sailflow.xml;
namespace sailflow.run{
    /// <summary>
    /// 跳转方式的处理
    /// </summary>
    internal class WfRuntimeManagerJump : WfRuntimeManager
    {
        /// <summary>
        /// 跳转执行方法
        /// </summary>
        /// <param name="kit"></param>
        internal override void ExecuteInstanceImp(SQLBuilder kit)
        {
            WfExecutedResult result = base.WfExecutedResult;

            var aim = Sail.ManagerFactory.Activities;
            if (base.TaskView != null && !string.IsNullOrWhiteSpace(base.TaskView.TaskId))
                Sail.ManagerFactory.Tasks.Complete(kit, base.TaskView.TaskId, this.CmdContext);

            aim.Complete(kit, base.RunningActivityInstance.ActivityInstanceId, this.CmdContext);

            //构建跳转上下文：目标节点用 Jumpforward，勿按当前 Task 再建办理 mediator
            var jumpActivityId = base.CmdContext.NextActivityPerformers.First().Key;
            var jumpforwardActivity = base.ProcessModel.GetActivity(jumpActivityId);
            var processInstance = Sail.ProcessInstances.GetById(kit, base.RunningActivityInstance.ProcessInstanceId);

            var jumpforwardExecutionContext = ActivityForwardContext.CreateJumpforwardContext(
                jumpforwardActivity,
                base.ProcessModel,
                processInstance,
                base.ActivityResource);
            jumpforwardExecutionContext.FromActivityInstance = base.RunningActivityInstance;

            INodeMediator mediator = Sail.MediatorFactory.CreateNodeMediator(jumpforwardExecutionContext, kit);
            mediator.LinkContext.FromActivityInstance = base.RunningActivityInstance;
            mediator.LinkContext.CurrentActivity = jumpforwardActivity;

            var flyingType = ResolveJumpFlyingType(kit, processInstance, jumpforwardActivity, jumpActivityId);
            mediator.CreateActivityTaskTransitionInstance(jumpforwardActivity,
                processInstance,
                base.RunningActivityInstance,
                WfDefine.WF_XPDL_JUMP_BYPASS_GUID,
                TransitionTypeEnum.Forward,
                flyingType,
                base.ActivityResource,
                kit);

            if (!string.IsNullOrEmpty(base.RunningActivityInstance.FissionCohortId))
                FissionRuntime.BindNextParentTask(Sail, kit, new FlowCommandContext
                    { CohortId = base.RunningActivityInstance.FissionCohortId });
            if (mediator is NodeMediatorEnd)
                mediator.ExecuteWorkItem(null);

            result.Status = WfExecutedStatus.Success;
            result.Message = mediator.GetNodeMediatedMessage();
        }

        TransitionFlyingTypeEnum ResolveJumpFlyingType(
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            Activity jumpforwardActivity,
            string jumpActivityId)
        {
            if (jumpforwardActivity != null
                && jumpforwardActivity.ActivityType == ActivityTypeEnum.StartNode)
                return TransitionFlyingTypeEnum.BackwardFlying;

            if (processInstance == null || string.IsNullOrWhiteSpace(jumpActivityId))
                return TransitionFlyingTypeEnum.ForwardFlying;

            var latest = Sail.ManagerFactory.Activities.GetActivityInstanceLatest(
                kit, processInstance.ProcessInstanceId, jumpActivityId);
            if (latest != null && latest.ActivityState == (short)ActivityStateEnum.Completed)
                return TransitionFlyingTypeEnum.BackwardFlying;

            return TransitionFlyingTypeEnum.ForwardFlying;
        }
    }
}
