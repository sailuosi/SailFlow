using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.result;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// 驳回处理
    /// </summary>
    internal class WfRuntimeManagerReject : WfRuntimeManager
    {
        /// <summary>
        /// 驳回执行方法
        /// </summary>
        /// <param name="kit"></param>
        internal override void ExecuteInstanceImp(SQLBuilder kit)
        {
            WfExecutedResult result = base.WfExecutedResult;

            var tm = Sail.ManagerFactory.Tasks;
            var existing = this.TaskView != null
                ? tm.GetTask(kit.useSQL(), this.TaskView.TaskId)
                : null;
            if (existing == null
                || (existing.TaskState != (short)TaskStateEnum.Completed
                    && existing.TaskState != (short)TaskStateEnum.Closed))
                tm.Complete(kit.useSQL(), this.TaskView.TaskId, base.CmdContext);

            // 仅取消当前流程实例下其它在办节点（勿按 BizPK 跨实例）
            var aim = Sail.ManagerFactory.Activities;
            var piId = base.BackwardContext.BackwardFromActivityInstance.ProcessInstanceId
                ?? base.ProcessInstanceId;
            var runningList = aim.GetActivityInstanceList(kit.useSQL(), piId);
            foreach (var ai in runningList)
            {
                if (ai.ActivityInstanceId == base.BackwardContext.BackwardFromActivityInstance.ActivityInstanceId)
                    continue;
                if (ai.ActivityState != (short)ActivityStateEnum.Ready
                    && ai.ActivityState != (short)ActivityStateEnum.Running)
                    continue;
                aim.Cancel(kit.useSQL(), ai.ActivityInstanceId, base.CmdContext);
            }

            var nodeMediatorBackward = new NodeMediatorBackward(base.BackwardContext, kit, Sail);
            nodeMediatorBackward.CreateBackwardActivityTaskTransitionInstance(base.BackwardContext.ProcessInstance,
                base.BackwardContext.BackwardFromActivityInstance,
                BackwardTypeEnum.Sendback,
                base.BackwardContext.BackwardToTargetTransitionId,
                TransitionTypeEnum.Sendback,
                TransitionFlyingTypeEnum.NotFlying,
                base.ActivityResource,
                kit);

            aim.SendBack(kit.useSQL(), base.BackwardContext.BackwardFromActivityInstance.ActivityInstanceId, base.ActivityResource.Context);

            result.BackwardTaskReceiver = base.BackwardContext.BackwardTaskReceiver;
            result.Status = WfExecutedStatus.Success;
        }
    }
}
