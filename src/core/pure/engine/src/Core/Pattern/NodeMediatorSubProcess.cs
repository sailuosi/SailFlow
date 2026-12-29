using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.hub.Localize;
using sailflow.xml;
using sailflow.result;
using sailflow.run;
using sailflow.assignee;


using sailflow.hosting;
using sailflow.factory;
namespace sailflow.run{
    /// <summary>
    /// 子流程节点执行器
    /// </summary>
    internal class NodeMediatorSubProcess : NodeMediator
    {
        internal NodeMediatorSubProcess(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
        {

        }

        internal NodeMediatorSubProcess(SQLBuilder kit, SailClient client)
            : base(kit, client)
        {
        }

        /// <summary>
        /// 执行工作项
        /// </summary>
        public override void ExecuteWorkItem(ActivityInstanceEntity activityInstance)
        {
            try
            {
                if (base.LinkContext.FromActivity.ActivityType == ActivityTypeEnum.SubProcessNode)
                {
                    //检查子流程是否结束（同步续推优先用刚 Complete 的子 PI Id）
                    var context = ActivityForwardContext.ActivityResource?.Context;
                    bool isCompleted = SubProcessMainContinueHelper.IsInvokedSubProcessCompleted(
                        Sail,
                        this.Kit,
                        context,
                        base.LinkContext.FromActivityInstance);
                    if (isCompleted == false)
                    {
                        throw new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediatorsubprocess.ExecuteWorkItem.notcompleted.warn",
                            string.Format("Activity:{0}", base.LinkContext.FromActivity.ActivityName)));
                    }
                }

                //完成当前的任务节点
                //完成当前工作项
                bool canContinueForwardCurrentNode = CompleteWorkItem(ActivityForwardContext.TaskId,
                    ActivityForwardContext.ActivityResource,
                    this.Kit);

                //获取下一步节点列表：并继续执行
                //获取下一节点列表并继续执行
                if (canContinueForwardCurrentNode)
                {
                    ContinueForwardCurrentNode(ActivityForwardContext.IsNotParsedByTransition, this.Kit);
                }
            }
            catch (System.Exception ex)
            {
                throw;
            }
        }

        /// <summary>
        /// 完成工作项
        /// </summary>
        internal bool CompleteWorkItem(string taskId,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            FlowCommandContext context = new FlowCommandContext
            {
                UserId = activityResource.Context.UserId,
                UserName = activityResource.Context.UserName
            };

            if (taskId != null)
            {
                if (base.ITaskManager.TryCompleteAsDelegationReturn(
                        kit, taskId, activityResource.Context))
                    return false;

                base.ITaskManager.Complete(kit, taskId, activityResource.Context);
            }

            base.IActivityInstanceManager.Complete(kit, base.LinkContext.FromActivityInstance.ActivityInstanceId, activityResource.Context);
            base.LinkContext.FromActivityInstance.ActivityState = (short)ActivityStateEnum.Completed;

            var miDetail = base.LinkContext.FromActivity.MultiSignDetail;
            if (miDetail == null
                || miDetail.ComplexType != ComplexTypeEnum.SignTogether
                || string.IsNullOrEmpty(base.LinkContext.FromActivityInstance.MainActInstanceId))
                return true;

            var mainActivityInstance = base.IActivityInstanceManager.GetById(
                kit, base.LinkContext.FromActivityInstance.MainActInstanceId);
            if (mainActivityInstance == null)
                throw new WfRuntimeException(
                    "SubProcess main activity instance missing: "
                    + base.LinkContext.FromActivityInstance.MainActInstanceId);

            var passed = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                kit,
                base.LinkContext.FromActivityInstance,
                mainActivityInstance);

            if (passed == NodePassedTypeEnum.NotPassed)
                return ApplyLeaveVetoAsReject(kit, activityResource, mainActivityInstance);

            if (passed == NodePassedTypeEnum.Passed)
            {
                base.IActivityInstanceManager.Complete(kit, mainActivityInstance, context);
                base.IActivityInstanceManager.CancelUnCompletedMultipleInstance(
                    kit, mainActivityInstance.ActivityInstanceId, context);
                base.LinkContext.FromActivityInstance = mainActivityInstance;
                return true;
            }

            // Waiting：串行唤醒下一 Suspended 子（OrderBy CompleteOrder，禁止下标硬取）
            var mergeType = mainActivityInstance.MergeType
                ?? (short)(miDetail.MergeType);
            if (mergeType == (short)MergeTypeEnum.Sequence)
            {
                var suspended = base.IActivityInstanceManager.GetActivityMulitipleInstanceWithState(
                        kit,
                        mainActivityInstance.ActivityInstanceId,
                        mainActivityInstance.ProcessInstanceId,
                        (short)ActivityStateEnum.Suspended)
                    .OrderBy(a => a.CompleteOrder ?? 0)
                    .ToList();

                if (suspended.Count > 0)
                {
                    var next = suspended[0];
                    if (!base.IActivityInstanceManager.TryResumeFromSuspended(kit, next, context))
                    {
                        base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                        return false;
                    }
                    base.IProcessInstanceManager.RecallSubProcess(
                        kit, next.ActivityInstanceId, activityResource.Context);
                    base.FireActivityReady(kit, next, context);
                    base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.ForwardToNextSequenceTask;
                    return false;
                }
            }

            base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
            return false;
        }

        /// <summary>
        /// 创建活动任务转移数据
        /// </summary>
        public override void CreateActivityTaskTransitionInstance(Activity toActivity,
           ProcessInstanceEntity processInstance,
           ActivityInstanceEntity fromActivityInstance,
           string transitionId,
           TransitionTypeEnum transitionType,
           TransitionFlyingTypeEnum flyingType,
           ActivityResource activityResource,
           SQLBuilder kit)
        {
            Boolean isParallel = false;
            if (fromActivityInstance.ActivityType == (short)ActivityTypeEnum.GatewayNode)
            {
                var processModel = Sail.ProcessModelFactory.CreateByProcessInstance(kit, processInstance);
                var activityNode = processModel.GetActivity(fromActivityInstance.ActivityId);
                isParallel = processModel.IsAndSplitMI(activityNode);
            }

            if (isParallel)
            {
                var entity = new ActivityInstanceEntity();
                var plist = AssigneeRoleHelper.HostPerformers(
                    activityResource.NextActivityPerformers[toActivity.ActivityId]);
                //创建并行多实例分支
                for (var i = 0; i < plist.Count; i++)
                {
                    var performer = plist[i];
                    CreateSubProcessNode(toActivity, processInstance, fromActivityInstance, transitionId, transitionType,
                       flyingType, activityResource, performer, kit);
                }
            }
            else
            {
                if (toActivity.MultiSignDetail != null
                    && toActivity.MultiSignDetail.ComplexType == ComplexTypeEnum.SignTogether)
                {
                    CreateMultipleInstance(toActivity, processInstance, fromActivityInstance,
                        transitionId, transitionType, flyingType, activityResource, kit);
                }
                else
                {
                    CreateSubProcessNode(toActivity, processInstance, fromActivityInstance, transitionId, transitionType,
                        flyingType, activityResource, null, kit);
                }
            }
        }

        /// <summary>
        /// 创建子流程节点数据以及子流程记录
        /// </summary>
        private void CreateSubProcessNode(Activity toActivity,
           ProcessInstanceEntity processInstance,
           ActivityInstanceEntity fromActivityInstance,
           string transitionId,
           TransitionTypeEnum transitionType,
           TransitionFlyingTypeEnum flyingType,
           ActivityResource activityResource,
           Performer performer,
           SQLBuilder kit)
        {
            WfExecutedResult startedResult = WfExecutedResult.Default();

            var toActivityInstance = CreateActivityInstanceObject(toActivity, processInstance, activityResource.Context);
            toActivityInstance.FissionCohortId = fromActivityInstance?.FissionCohortId;
            toActivityInstance.ActivityState = (short)ActivityStateEnum.Ready;
            if (performer != null)
            {
                //并行容器中的子流程节点，每个人发起一个子流程
                //并行容器中的子流程节点，每个办理人发起一个子流程
                toActivityInstance.SignIds = performer.UserId;
                toActivityInstance.SignNames = performer.UserName;
                base.IActivityInstanceManager.Insert(kit, toActivityInstance);
                this.ITaskManager.Insert(kit, toActivityInstance, performer, activityResource.Context);
            }
            else
            {
                toActivityInstance = GenerateActivitySignInfo(toActivityInstance, activityResource);
                base.IActivityInstanceManager.Insert(kit, toActivityInstance);
                base.CreateNewTask(toActivityInstance, activityResource, kit);
            }

            var newTransitionInstanceId = InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                activityResource.Context,
                kit);

            //启动子流程
            var subProcessNode = (SubProcessNode)toActivity.Node;
            subProcessNode.ActivityInstance = toActivityInstance;

            //复制子流程启动用户信息
            FlowCommandContext subContext = null;
            var performerList = new PerformerList();
            if (performer != null)
            {
                subContext = CreateSubProcessContext(activityResource.Context,
                    new Performer(performer.UserId, performer.UserName),
                    kit);
                performerList.Add(performer);
            }
            else
            {
                subContext = CreateSubProcessContext(activityResource.Context,
                   new Performer(activityResource.Context.UserId, activityResource.Context.UserName),
                   kit);
                performerList = activityResource.NextActivityPerformers[toActivity.ActivityId];
            }

            FissionRuntime.PrepareChild(Sail, kit, toActivityInstance, subContext);
            var runtimeInstance = Sail.RuntimeFactory.CreateRuntimeInstanceStartupSub(subContext,
                processInstance,
                subProcessNode,
                performerList,
                kit,
                ref startedResult);

            EnsureSubProcessStartupNotFailed(runtimeInstance, startedResult, "Sub-process startup");
            runtimeInstance.OnWfProcessExecuted += runtimeInstance_OnWfProcessStarted;
            ExecuteSubProcessStartupWithGate(runtimeInstance, subContext, kit);
            EnsureSubProcessStartupSucceeded(runtimeInstance, startedResult, "Sub-process startup");

            void runtimeInstance_OnWfProcessStarted(object sender, WfEventArgs args)
            {
                startedResult = args.WfExecutedResult;
            }
        }

        static void EnsureSubProcessStartupNotFailed(
            IWfRuntime runtimeInstance,
            WfExecutedResult startedResult,
            string prefix)
        {
            var status = runtimeInstance?.WfExecutedResult?.Status ?? startedResult?.Status;
            if (status != WfExecutedStatus.Exception && status != WfExecutedStatus.Failed)
                return;
            throw new WfRuntimeException(
                runtimeInstance?.WfExecutedResult?.Message
                ?? startedResult?.Message
                ?? prefix + " failed. Status=" + status);
        }

        static void EnsureSubProcessStartupSucceeded(
            IWfRuntime runtimeInstance,
            WfExecutedResult startedResult,
            string prefix)
        {
            var executed = runtimeInstance?.WfExecutedResult ?? startedResult;
            if (executed?.Status == WfExecutedStatus.Success)
                return;
            if (executed != null && executed.IsValidationReject())
                throw new WfGateRejectException(executed);
            throw new WfRuntimeException(
                executed?.Message
                ?? prefix + " failed. Status=" + executed?.Status);
        }

        /// <summary>
        /// 会签类型的主节点, 多实例节点处理
        /// </summary>
        internal new void CreateMultipleInstance(Activity toActivity,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            String transitionId,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            // 实例化主节点 Activity
            var toActivityInstance = CreateActivityInstanceObject(toActivity,
                processInstance, activityResource.Context);
            toActivityInstance.ActivityState = (short)ActivityStateEnum.Suspended;
            toActivityInstance.ComplexType = (short)ComplexTypeEnum.SignTogether;
            if (toActivity.MultiSignDetail.MergeType == MergeTypeEnum.Parallel)
            {
                toActivityInstance.CompleteOrder = toActivity.MultiSignDetail.CompleteOrder;
            }
            toActivityInstance = GenerateActivitySignInfo(toActivityInstance, activityResource);

            if (activityResource.AutoApprovePending)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.AssigneeAutoApproveNotForMultiSign,
                    "SignTogether (sub-process) cannot auto-approve with zero performers. ReasonCode="
                    + AssigneeReasonCodes.AssigneeAutoApproveNotForMultiSign);
            }

            activityResource.NextActivityPerformers ??= new Dictionary<string, PerformerList>();
            if (!activityResource.NextActivityPerformers.TryGetValue(toActivity.ActivityId, out var plist)
                || plist == null
                || plist.Count == 0)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.AssigneeEmpty,
                    "SignTogether requires performers. ReasonCode=" + AssigneeReasonCodes.AssigneeEmpty);
            }

            base.IActivityInstanceManager.Insert(kit, toActivityInstance);

            InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                activityResource.Context,
                kit);

            // 插入会签子节点并启动子 PI：全有或全无（任一座失败抛错，由父事务 kit 整批回滚）
            var subProcessNode = (SubProcessNode)toActivity.Node;
            var previousInvokedAi = subProcessNode.ActivityInstance;
            try
            {
                for (short i = 0; i < plist.Count; i++)
                {
                    var entity = base.IActivityInstanceManager.CreateActivityInstanceObject(toActivityInstance);
                    entity.SignIds = plist[i].UserId;
                    entity.SignNames = plist[i].UserName;
                    entity.GroupId = plist[i].GroupId;
                    entity.GroupName = plist[i].GroupName;
                    entity.GroupRole = plist[i].GroupRole;
                    entity.UnitId = plist[i].UnitId;
                    entity.UnitCode = plist[i].UnitCode;
                    entity.UnitName = plist[i].UnitName;
                    entity.Weight = plist[i].Weight > 0 ? plist[i].Weight : 1m;
                    entity.ProxySignId = plist[i].ProxySignId;
                    entity.MainActInstanceId = toActivityInstance.ActivityInstanceId;
                    entity.CompleteOrder = (short)(i + 1);

                    // 只有第一个节点处于运行状态，其它节点挂起
                    if ((i > 0) && (toActivity.MultiSignDetail.MergeType == MergeTypeEnum.Sequence))
                    {
                        entity.ActivityState = (short)ActivityStateEnum.Suspended;
                    }

                    entity.ActivityInstanceId = base.IActivityInstanceManager.Insert(kit, entity);

                    base.ITaskManager.Insert(kit, entity, plist[i], activityResource.Context);

                    // 启动子流程：必须复用父事务 kit，禁止另开连接
                    subProcessNode.ActivityInstance = entity;
                    var subContext = CreateSubProcessContext(activityResource.Context, plist[i], kit);

                    WfExecutedResult startedResult = WfExecutedResult.Default();
                    // 每子流程仅传本席办理人（对齐 CreateSubProcessNode）；禁止全员 plist
                    var seatPerformers = new PerformerList { plist[i] };
                    var runtimeInstance = Sail.RuntimeFactory.CreateRuntimeInstanceStartupSub(
                        subContext,
                        processInstance,
                        subProcessNode,
                        seatPerformers,
                        kit,
                        ref startedResult);

                    if (runtimeInstance.WfExecutedResult.Status == WfExecutedStatus.Exception)
                    {
                        throw new WfRuntimeException(
                            runtimeInstance.WfExecutedResult.Message
                            ?? "Sub-process SignTogether create failed at seat " + (i + 1));
                    }

                    ExecuteSubProcessStartupWithGate(runtimeInstance, subContext, kit);

                    // Execute 可能吞 WfAssigneeException 只写 Status——任一座非 Success 必须中断，禁止留下已启动席
                    if (runtimeInstance.WfExecutedResult.Status != WfExecutedStatus.Success)
                    {
                        if (runtimeInstance.WfExecutedResult.IsValidationReject())
                            throw new WfGateRejectException(runtimeInstance.WfExecutedResult);
                        throw new WfRuntimeException(
                            runtimeInstance.WfExecutedResult.Message
                            ?? "Sub-process SignTogether startup failed at seat " + (i + 1)
                            + ". Status=" + runtimeInstance.WfExecutedResult.Status);
                    }

                    // 串行会签时仅第一个子流程运行，其余子流程挂起
                    if ((i > 0) && (toActivity.MultiSignDetail.MergeType == MergeTypeEnum.Sequence))
                    {
                        base.IProcessInstanceManager.Suspend(
                            kit,
                            startedResult.ProcessInstanceIdStarted,
                            subContext);
                    }
                }
            }
            finally
            {
                subProcessNode.ActivityInstance = previousInvokedAi;
            }
        }

        /// <summary>
        /// 创建子流程时，重新生成runner信息
        /// </summary>
        /// <returns></returns>
        private FlowCommandContext CreateSubProcessContext(FlowCommandContext context, 
            Performer performer,
            SQLBuilder kit)
        {
            FlowCommandContext subContext = new FlowCommandContext();
            subContext.ProcessId = context.ProcessId;
            subContext.BizCode = context.BizCode;
            subContext.BizPK = context.BizPK;
            subContext.BizChannel = context.BizChannel;
            subContext.Version = context.Version;
            subContext.UserId = performer.UserId;
            subContext.UserName = performer.UserName;
            if (context?.Conditions != null)
                subContext.Conditions = new Dictionary<string, string>(context.Conditions);

            // 动态子流程（按变量解析定义）另案；勿再使用 int.TryParse 旧主键路径。

            return subContext;
        }
    }
}
