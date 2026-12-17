using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.result;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// 驳回处理（不写 BackSrc；BackwardType=Reject；与 SendBack 划界）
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

            // 取消范围对齐 SendBack：仅在显式 IsCancellingBrothersNode 时取消同实例其它在办节点
            var aim = Sail.ManagerFactory.Activities;
            var cancelBrothers = base.ActivityResource?.Context?.ControlParameterSheet?.IsCancellingBrothersNode == 1;
            if (cancelBrothers)
            {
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
            }

            var nodeMediatorBackward = new NodeMediatorBackward(base.BackwardContext, kit, Sail);
            nodeMediatorBackward.CreateBackwardActivityTaskTransitionInstance(base.BackwardContext.ProcessInstance,
                base.BackwardContext.BackwardFromActivityInstance,
                BackwardTypeEnum.Reject,
                base.BackwardContext.BackwardToTargetTransitionId,
                TransitionTypeEnum.Backward,
                TransitionFlyingTypeEnum.NotFlying,
                base.ActivityResource,
                kit);

            // 驳回人 AI 已随任务 Complete；禁止 SendBack（会写 Sendbacked + BackSrc 语义）
            result.BackwardTaskReceiver = base.BackwardContext.BackwardTaskReceiver;
            result.Status = WfExecutedStatus.Success;
        }
    }
}
