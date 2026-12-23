using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.run;
using sailflow.result;
using sailflow.events;
using sailflow.hooks;

using sailflow.factory;
namespace sailflow.run{
    /// <summary>
    /// 应用执行运行时
    /// </summary>
    internal class WfRuntimeManagerRun : WfRuntimeManager
    {
        /// <summary>
        /// 运行执行方法
        /// </summary>
        /// <param name="kit"></param>
        internal override void ExecuteInstanceImp(SQLBuilder kit)
        {
            var result = base.WfExecutedResult;
            result.ProcessInstanceIdStarted = RunningActivityInstance.ProcessInstanceId;

            try
            {
                ActivityForwardContext runningExecutionContext = null;
                if (base.TaskView != null)
                {
                    runningExecutionContext = ActivityForwardContext.CreateRunningContextByTask(base.TaskView,
                        base.ProcessModel,
                        base.ActivityResource,
                        false,
                        kit, Sail);
                }
                else
                {
                    runningExecutionContext = ActivityForwardContext.CreateRunningContextByActivity(base.RunningActivityInstance,
                        base.ProcessModel,
                        base.ActivityResource,
                        false,
                        kit, Sail);
                }

                // 推进前校验已由 WorkflowService.TryGate 完成；不再触发 EventSubscription OnProcessRunning

                INodeMediator mediator = Sail.MediatorFactory.CreateNodeMediator(runningExecutionContext, kit);
                mediator.LinkContext.FromActivityInstance = RunningActivityInstance;
                mediator.ExecuteWorkItem(null);

                result.Status = WfExecutedStatus.Success;
                result.Message = mediator.GetNodeMediatedMessage();
            }
            catch (WfRuntimeException rx)
            {
                if (rx is WfAssigneeException ax)
                    result.ApplyAssigneeException(ax);
                else if (rx.InnerException is WfGateRejectException)
                    throw rx.InnerException;
                else
                {
                    result.Status = WfExecutedStatus.Failed;
                    result.ExceptionType = WfExceptionType.RunApp_RuntimeError;
                    result.Message = rx.Message;
                }
                throw;
            }
            catch (WfGateRejectException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                result.Status = WfExecutedStatus.Failed;
                result.ExceptionType = WfExceptionType.RunApp_RuntimeError;
                result.Message = ex.Message;
                throw;
            }
        }

    }
}
