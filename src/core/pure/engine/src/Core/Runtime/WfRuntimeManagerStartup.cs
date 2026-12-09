using sailflow.data;
using mooSQL.data;
using sailflow.result;
using sailflow.run;

using sailflow.factory;
namespace sailflow.run{
    /// <summary>
    /// 流程启动运行时
    /// </summary>
    internal class WfRuntimeManagerStartup : WfRuntimeManager
    {
        /// <summary>
        /// 启动执行方法
        /// </summary>
        /// <param name="kit"></param>
        internal override void ExecuteInstanceImp(SQLBuilder kit)
        {
            var processInstance = Sail.ProcessInstances
                .CreateNewProcessInstanceObject(base.CmdContext, base.ProcessModel.ProcessEntity, kit: kit);

            var startActivity = base.ProcessModel.GetStartActivity();
            var startExecutionContext = ActivityForwardContext.CreateStartupContext(base.ProcessModel,
                processInstance,
                startActivity,
                base.ActivityResource);

            INodeMediator mediator = Sail.MediatorFactory.CreateNodeMediator(startExecutionContext, kit);
            mediator.LinkContext.FromActivityInstance = RunningActivityInstance;
            mediator.ExecuteWorkItem(null);

            WfExecutedResult result = base.WfExecutedResult;
            result.ProcessInstanceIdStarted = processInstance.ProcessInstanceId;
            result.Status = WfExecutedStatus.Success;
        }
    }
}
