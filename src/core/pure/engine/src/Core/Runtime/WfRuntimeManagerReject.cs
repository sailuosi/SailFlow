using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.result;
using sailflow.run;
using sailflow.xml;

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
                ? tm.GetTask(kit, this.TaskView.TaskId)
                : null;
            if (existing == null
                || (existing.TaskState != (short)TaskStateEnum.Completed
                    && existing.TaskState != (short)TaskStateEnum.Closed))
                tm.Complete(kit, this.TaskView.TaskId, base.CmdContext);

            var aim = Sail.ManagerFactory.Activities;
            var fromAi = base.BackwardContext.BackwardFromActivityInstance;
            CloseLeavingActivity(kit, tm, aim, fromAi);

            // 取消范围对齐 SendBack：仅相邻并行兄弟支，并关掉打开待办
            var cancelBrothers = base.ActivityResource?.Context?.ControlParameterSheet?.IsCancellingBrothersNode == 1;
            if (cancelBrothers)
                CancelBrotherBranches(kit, tm, aim, fromAi);

            var nodeMediatorBackward = new NodeMediatorBackward(base.BackwardContext, kit, Sail);
            nodeMediatorBackward.CreateBackwardActivityTaskTransitionInstance(base.BackwardContext.ProcessInstance,
                fromAi,
                BackwardTypeEnum.Reject,
                base.BackwardContext.BackwardToTargetTransitionId,
                TransitionTypeEnum.Backward,
                TransitionFlyingTypeEnum.NotFlying,
                base.ActivityResource,
                kit);

            // 驳回离开活动记 Completed；不写 BackSrc，禁止走 SendBack
            result.BackwardTaskReceiver = base.BackwardContext.BackwardTaskReceiver;
            result.Status = WfExecutedStatus.Success;
        }

        void CloseLeavingActivity(
            SQLBuilder kit,
            ITaskManager tm,
            IActivityInstanceManager aim,
            ActivityInstanceEntity fromAi)
        {
            if (fromAi == null || string.IsNullOrEmpty(fromAi.ActivityInstanceId))
                return;

            var latest = aim.GetById(kit, fromAi.ActivityInstanceId) ?? fromAi;
            tm.CloseOpenApproverTasksOnActivity(kit, latest, base.CmdContext);
            var designed = base.ProcessModel?.GetActivity(latest.ActivityId);
            var roleLeave = RoleLeavePolicy.Resolve(
                designed?.RoleLeaveAssist,
                designed?.RoleLeaveInform);
            tm.CancelOpenParticipantsOnActivity(kit, latest, base.CmdContext, roleLeave);

            if (latest.ActivityState == (short)ActivityStateEnum.Ready
                || latest.ActivityState == (short)ActivityStateEnum.Running)
                aim.Complete(kit, latest.ActivityInstanceId, base.CmdContext);
        }

        void CancelBrotherBranches(
            SQLBuilder kit,
            ITaskManager tm,
            IActivityInstanceManager aim,
            ActivityInstanceEntity fromAi)
        {
            var toActivity = base.BackwardContext.BackwardToTaskActivity;
            if (toActivity == null || base.ProcessModel == null || fromAi == null)
                return;

            var activityList = base.ProcessModel.GetNextActivityListWithoutCondition(toActivity.ActivityId);
            if (activityList == null)
                return;

            foreach (var activity in activityList)
            {
                if (activity == null || activity.ActivityId == fromAi.ActivityId)
                    continue;
                var brother = aim.GetActivityInstanceLatest(kit, fromAi.ProcessInstanceId, activity.ActivityId);
                if (brother == null || aim.IncludeRunningState(brother) != true)
                    continue;

                aim.Cancel(kit, brother.ActivityInstanceId, base.CmdContext);
                CloseCancelledBrotherTasks(kit, tm, brother, activity);
            }
        }

        void CloseCancelledBrotherTasks(
            SQLBuilder kit,
            ITaskManager tm,
            ActivityInstanceEntity brother,
            Activity designed)
        {
            tm.CloseOpenApproverTasksOnActivity(kit, brother, base.CmdContext);
            var roleLeave = RoleLeavePolicy.Resolve(
                designed?.RoleLeaveAssist,
                designed?.RoleLeaveInform);
            tm.CancelOpenParticipantsOnActivity(kit, brother, base.CmdContext, roleLeave);
        }
    }
}
