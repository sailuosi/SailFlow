using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.xml;
using sailflow.events;
using sailflow.run;
using sailflow.result;

using sailflow.hosting;
using sailflow.hooks;
using sailflow.factory;
namespace sailflow.run{
    /// <summary>
    /// 结束节点处理类
    /// </summary>
    internal class NodeMediatorEnd : NodeMediator
    {
        internal NodeMediatorEnd(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
        {
            
        }

        /// <summary>
        /// 执行工作项
        /// </summary>
        public override void ExecuteWorkItem(ActivityInstanceEntity activityInstance)
        {
            OnBeforeExecuteWorkItem();

            var pim = Sail.ProcessInstances;
            var kit = this.Kit;
            if (!TryCompleteProcessAtEnd(out var processInstance))
            {
                OnAfterExecuteWorkItem();
                return;
            }

            //如果当前流程是子流程，则子流程完成，主流程流转到下一节点
            //若当前为子流程，则完成子流程并推动主流程进入下一节点
            if (pim.IsSubProcess(processInstance) == true)
            {
                ContinueMainProcessRunning(Sail, processInstance, kit);
            }

            OnAfterExecuteWorkItem();
        }

        /// <summary>
        /// 继续执行主流程
        /// </summary>
        /// <param name="processInstance"></param>
        /// <param name="kit"></param>
        internal static void ContinueMainProcessRunning(SailClient sail, ProcessInstanceEntity processInstance,
            SQLBuilder kit)
        {
            var context = SubProcessMainContinueHelper.FillNextActivityPerformers(
                sail,
                processInstance.InvokedActInstanceId,
                processInstance.InvokedActivityId,
                kit,
                processInstance.ProcessInstanceId);

            FissionRuntime.ReturnFromChild(sail, kit, context, processInstance);
            //继续下一步
            var runAppResult = WfExecutedResult.Default();
            var runtimeInstance = sail.RuntimeFactory.CreateRuntimeInstanceAppRunning(context, kit, ref runAppResult);
            if (runAppResult.Status == WfExecutedStatus.Exception)
            {
                throw new WfRuntimeException(sail.Messages.GetEngineMessage("nodemediatorend.ContinueMainProcessRunning.warn", runAppResult.Message));
            }

            runtimeInstance.Execute(kit);
            runAppResult = runtimeInstance.WfExecutedResult;
            if (runAppResult.Status == WfExecutedStatus.Success)
            {
                FissionRuntime.BindNextParentTask(sail, kit, context);
                var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                    sail, kit, context,
                    runtimeInstance.ProcessInstanceId,
                    runtimeInstance.RunningActivityInstance,
                    runtimeInstance.TaskView?.TaskId,
                    EventFireTypeEnum.OnProcessContinued,
                    FlowOperation.Run);
                FlowCapabilityPipeline.AfterSuccess(
                    sail, kit, hookCtx, EventFireTypeEnum.OnProcessContinued);
                FlowCapabilityPipeline.FlushCompletedAfterVerb(
                    sail, kit, context,
                    runtimeInstance.ProcessInstanceId,
                    runtimeInstance.RunningActivityInstance,
                    runtimeInstance.TaskView?.TaskId);
            }
        }

        /// <summary>
        /// 结束节点活动及转移实例化，没有任务数据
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
            var toActivityInstance = base.CreateActivityInstanceObject(toActivity,
                processInstance, activityResource.Context);

            base.IActivityInstanceManager.Insert(kit, toActivityInstance);

            base.IActivityInstanceManager.Complete(kit, toActivityInstance.ActivityInstanceId, activityResource.Context);

            base.InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                activityResource.Context,
                kit);
        }
    }
}
