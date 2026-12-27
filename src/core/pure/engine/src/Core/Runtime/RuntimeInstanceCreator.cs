using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using sailflow.data;
using mooSQL.data;
using sailflow.hub.Localize;
using sailflow.utils;
using sailflow.factory;
using sailflow.result;
using sailflow.xml;
using sailflow.run;
using sailflow.hosting;

namespace sailflow.run{
    /// <summary>
    /// Runtime 实例创建（A 协作者，挂 <see cref="DefaultRuntimeFactory"/>；非 static 表面）。
    /// </summary>
    internal sealed class RuntimeInstanceCreator
    {
        private readonly SailClient _sail;

        public RuntimeInstanceCreator(SailClient sail)
        {
            _sail = sail ?? throw new ArgumentNullException(nameof(sail));
        }

        #region WfRuntimeManager Startup
        /// <summary>
        /// 启动流程
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceStartup(FlowCommandContext context, ref WfExecutedResult result)
        {
            using var kit = _sail.UseRunSQL();
            return CreateRuntimeInstanceStartup(context, kit, ref result);
        }

        /// <summary>Start 查重与后续 Insert 共用同一 kit/事务。</summary>
        public WfRuntimeManager CreateRuntimeInstanceStartup(FlowCommandContext context, SQLBuilder kit, ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerStartup();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            var pim = _sail.ProcessInstances;
            ProcessInstanceEntity processInstance = pim.GetProcessInstanceCurrent(
                kit,
                context.BizPK,
                context.ProcessId,
                context.Version);

            //不能同时启动多个主流程
            //Cannot start multiple main processes simultaneously
            if (processInstance != null
                && string.IsNullOrEmpty(processInstance.SubProcessId)
                && processInstance.ProcessState == (short)ProcessStateEnum.Running)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Started_IsRunningAlready;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceStartup.error");
                return rmins;
            }

            rmins.CmdContext = context;

            //获取流程第一个可办理节点
            //Obtain the first available processing node in the process
            rmins.ProcessModel = _sail.ProcessModelFactory.CreateByProcess(kit, context.ProcessId, context.Version);
            var startActivity = rmins.ProcessModel.GetStartActivity();
            var nextActivityTree = rmins.ProcessModel.GetFirstActivityTreeView(startActivity, context.Conditions);

            // 下一跳办理人：
            // - 客户端已传 NextActivityPerformers（发起/自选）→ 直接用
            // - 定时/消息/信号/条件启动且无操作人 → 按定义角色展开
            // - 否则留空，交 Assignee 管道解析（RoleGroup/FixedUsers…）；selectModel=Pick 空入参则 R4 拒绝
            // 禁止默认把发起人塞进下一跳（会掩盖未选人却“发起成功、待办归属错误”）
            if (context.NextActivityPerformers != null && context.NextActivityPerformers.Count > 0)
            {
                rmins.CmdContext.NextActivityPerformers = context.NextActivityPerformers;
            }
            else if (startActivity.TriggerDetail != null
                && (startActivity.TriggerDetail.TriggerType == TriggerTypeEnum.Timer
                    || startActivity.TriggerDetail.TriggerType == TriggerTypeEnum.Message
                    || startActivity.TriggerDetail.TriggerType == TriggerTypeEnum.Signal
                    || startActivity.TriggerDetail.TriggerType == TriggerTypeEnum.Conditional)
                && string.IsNullOrEmpty(context.UserId))
            {
                rmins.CmdContext.NextActivityPerformers = rmins.ProcessModel.GetActivityPerformers(nextActivityTree);
            }
            else
            {
                rmins.CmdContext.NextActivityPerformers = new Dictionary<string, PerformerList>();
            }
            rmins.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(context, rmins.CmdContext.NextActivityPerformers, context.Conditions);

            return rmins;
        }

        /// <summary>
        /// 子流程启动
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceStartupSub(FlowCommandContext context,
            ProcessInstanceEntity processInstance,
            SubProcessNode subProcessNode,
            PerformerList performerList,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerStartupSub();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            var pim = _sail.ProcessInstances;
            var invokedId = subProcessNode?.ActivityInstance?.ActivityInstanceId;
            ProcessInstanceEntity subProcessInstance;
            if (!string.IsNullOrWhiteSpace(invokedId))
            {
                subProcessInstance = pim.GetOpenSubProcessByInvoked(kit, invokedId);
            }
            else if (subProcessNode?.SubProcessNested != null)
            {
                // 嵌套 BPMN 节点 id 不是 Guid，禁止写入 pi_sub_proc_id 查询条件
                var nestedActivityId = subProcessNode.ActivityInstance?.ActivityId
                    ?? subProcessNode.Activity?.ActivityId;
                subProcessInstance = pim.GetSubProcessInstanceByInvokedActivity(
                    kit,
                    context.BizPK,
                    context.ProcessId,
                    nestedActivityId);
            }
            else
            {
                subProcessInstance = pim.GetSubProcessInstance(kit,
                    context.BizPK,
                    context.ProcessId,
                    subProcessNode.SubProcessId);
            }

            //不能同时启动多个主流程
            //Cannot start multiple main processes simultaneously
            if (subProcessInstance != null
                && subProcessInstance.ProcessState == (short)ProcessStateEnum.Running)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Started_IsRunningAlready;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceStartup.error");
                return rmins;
            }

            rmins.CmdContext = context;
            if (context.Conditions != null)
                rmins.CmdContext.Conditions = new Dictionary<string, string>(context.Conditions);
            rmins.ProcessInstance = subProcessInstance;
            rmins.InvokedSubProcessNode = subProcessNode;
            rmins.ProcessModel = _sail.ProcessModelFactory.CreateSubByNode(kit, subProcessNode);

            var startActivity = rmins.ProcessModel.GetStartActivity();
            var firstMatched = rmins.ProcessModel.GetFirstActivityList(
                startActivity,
                rmins.CmdContext.Conditions,
                rmins.CmdContext);
            var performers = new Dictionary<string, PerformerList>();
            CollectLeafActivityIds(firstMatched?.Root, performers, performerList);
            if (performers.Count == 0)
            {
                var subFirstActivity = rmins.ProcessModel.GetFirstActivity();
                performers[subFirstActivity.ActivityId] = performerList;
            }

            rmins.CmdContext.NextActivityPerformers = performers;
            rmins.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(
                rmins.CmdContext,
                rmins.CmdContext.NextActivityPerformers,
                rmins.CmdContext.Conditions);

            return rmins;
        }
        #endregion

        #region WfRuntimeManager Running
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceAppRunning(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerRun();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            //检查传入参数是否有效
            //Check if the incoming parameters are valid
            if (string.IsNullOrEmpty(context.BizChannel)
                || string.IsNullOrEmpty(context.BizPK)
                || string.IsNullOrEmpty(context.ProcessId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.missing.error");
                return rmins;
            }
            rmins.CmdContext = context;

            var aim = _sail.ManagerFactory.Activities;
            TaskViewEntity taskView = null;
            var runningNode = aim.GetRunningNode(kit, context, out taskView);

            // 以当前待办 Task.SignId 为准（活动 SignIds 仅汇总展示）；AdminOps 可代办
            var tmRun = _sail.ManagerFactory.Tasks;
            if (taskView == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error")))
            {
                return rmins;
            }

            var isRunning = tmRun.CheckTaskStateInRunningState(taskView);
            if (isRunning == false)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            //用于流程注册事件时的流程实例ID提供
            //Provide process instance Id for process registration events
            var processInstance = _sail.ProcessInstances.GetById(kit, runningNode.ProcessInstanceId);
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            var processModel = _sail.ProcessModelFactory.CreateByTask(kit, taskView);


            //判断当前节点上的必填输出变量是否存在
            //Judge whether the required output variable on the current node exists
            var currentNode = processModel.GetActivity(taskView.ActivityId);

            //检查节点上的输出变量定义，并把必填的输出变量，加入到Condition对象里面去
            //Check the output variable definition on the node and add the required output variable to the Condition object
            context.Conditions = MergeHandleConditions(kit, taskView, context.Conditions);

            var pvr = _sail.ManagerFactory.ProcessVariableResolver;
            var isVariableRequiredChecked = pvr.CheckVariableRequired(kit, taskView, currentNode, context.Conditions);
            if (isVariableRequiredChecked == false)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_VariableRequiredFailed;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.variable.error");
                return rmins;
            }

            var activityResource = _sail.RuntimeFactory.CreateActivityResource(context,
                context.NextActivityPerformers,
                context.Conditions);

            rmins.TaskView = taskView;
            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessModel = processModel;
            rmins.ActivityResource = activityResource;

            return rmins;
        }

        /// <summary>
        /// 异步创建 Run 运行时：预载热点走 Manager *Async(ct)；后续 Execute 仍同步（阶段 3 首刀）。
        /// </summary>
        public async Task<(WfRuntimeManager Manager, WfExecutedResult Result)> CreateRuntimeInstanceAppRunningAsync(FlowCommandContext context,
            SQLBuilder kit,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = new WfExecutedResult();
            var rmins = new WfRuntimeManagerRun();
            rmins.WfExecutedResult = result;
            rmins.Sail = _sail;

            if (string.IsNullOrEmpty(context.BizChannel)
                || string.IsNullOrEmpty(context.BizPK)
                || string.IsNullOrEmpty(context.ProcessId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.missing.error");
                return (rmins, result);
            }
            rmins.CmdContext = context;

            var aim = _sail.ManagerFactory.Activities;
            var (runningNode, taskView) = await aim.GetRunningNodeAsync(kit, context, cancellationToken)
                .ConfigureAwait(false);

            var tmRunAsync = _sail.ManagerFactory.Tasks;
            if (taskView == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error")))
            {
                return (rmins, result);
            }

            var isRunning = _sail.ManagerFactory.Tasks.CheckTaskStateInRunningState(taskView);
            if (isRunning == false)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return (rmins, result);
            }

            // 与同步路径一致：预载 PI（存在性/同事务读）；ProcessId 仍取自 runningNode
            _ = await _sail.ProcessInstances
                .GetByIdAsync(kit, runningNode.ProcessInstanceId, cancellationToken)
                .ConfigureAwait(false);
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            var processModel = _sail.ProcessModelFactory.CreateByTask(kit, taskView);

            var currentNode = processModel.GetActivity(taskView.ActivityId);
            context.Conditions = MergeHandleConditions(kit, taskView, context.Conditions);
            var pvr = _sail.ManagerFactory.ProcessVariableResolver;
            var isVariableRequiredChecked = pvr.CheckVariableRequired(kit, taskView, currentNode, context.Conditions);
            if (isVariableRequiredChecked == false)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_VariableRequiredFailed;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.variable.error");
                return (rmins, result);
            }

            var activityResource = _sail.RuntimeFactory.CreateActivityResource(context,
                context.NextActivityPerformers,
                context.Conditions);

            rmins.TaskView = taskView;
            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessModel = processModel;
            rmins.ActivityResource = activityResource;

            return (rmins, result);
        }
        #endregion

        #region WfRuntimeManager Run Automatically
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceRunAuto(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            //检查传入参数是否有效
            //Check if the incoming parameters are valid
            var rmins = new WfRuntimeManagerRun();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;
            if (string.IsNullOrEmpty(context.BizChannel)
                || string.IsNullOrEmpty(context.BizPK)
                || string.IsNullOrEmpty(context.ProcessId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.missing.error");
                return rmins;
            }
            rmins.CmdContext = context;

            var aim = _sail.ManagerFactory.Activities;
            var runningNode = kit != null
                ? aim.GetById(kit, context.ActivityInstanceId)
                : aim.GetById(context.ActivityInstanceId);

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready
                    && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            //用于流程注册事件时的流程实例ID提供
            ProcessInstanceEntity processInstance;
            if (kit != null)
            {
                processInstance = _sail.ProcessInstances.GetById(kit, runningNode.ProcessInstanceId);
            }
            else
            {
                using var own = _sail.UseRunSQL();
                processInstance = _sail.ProcessInstances.GetById(own, runningNode.ProcessInstanceId);
            }

            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            var processModel = _sail.ProcessModelFactory.CreateByProcess( processInstance.ProcessId, processInstance.Version);
            context.Conditions = MergeHandleConditions(
                kit,
                new TaskViewEntity
                {
                    ProcessInstanceId = runningNode.ProcessInstanceId,
                    ActivityInstanceId = runningNode.ActivityInstanceId
                },
                context.Conditions);
            var activityResource = _sail.RuntimeFactory.CreateActivityResource(context,
                context.NextActivityPerformers,
                context.Conditions);

            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessModel = processModel;
            rmins.ActivityResource = activityResource;

            return rmins;
        }

        /// <summary>
        /// 异步创建 RunAuto 运行时：AI/PI 预载走 Manager *Async(ct)（阶段 3 首刀）。
        /// </summary>
        public async Task<(WfRuntimeManager Manager, WfExecutedResult Result)> CreateRuntimeInstanceRunAutoAsync(FlowCommandContext context,
            SQLBuilder kit,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = new WfExecutedResult();
            var rmins = new WfRuntimeManagerRun();
            rmins.WfExecutedResult = result;
            rmins.Sail = _sail;
            if (string.IsNullOrEmpty(context.BizChannel)
                || string.IsNullOrEmpty(context.BizPK)
                || string.IsNullOrEmpty(context.ProcessId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.missing.error");
                return (rmins, result);
            }
            rmins.CmdContext = context;

            var aim = _sail.ManagerFactory.Activities;
            var runningNode = await aim.GetByIdAsync(kit, context.ActivityInstanceId, cancellationToken)
                .ConfigureAwait(false);

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready
                    && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return (rmins, result);
            }

            var processInstance = await _sail.ProcessInstances
                .GetByIdAsync(kit, runningNode.ProcessInstanceId, cancellationToken)
                .ConfigureAwait(false);
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            var processModel = _sail.ProcessModelFactory.CreateByProcess( processInstance.ProcessId, processInstance.Version);
            context.Conditions = MergeHandleConditions(
                kit,
                new TaskViewEntity
                {
                    ProcessInstanceId = runningNode.ProcessInstanceId,
                    ActivityInstanceId = runningNode.ActivityInstanceId
                },
                context.Conditions);
            var activityResource = _sail.RuntimeFactory.CreateActivityResource(context,
                context.NextActivityPerformers,
                context.Conditions);

            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessModel = processModel;
            rmins.ActivityResource = activityResource;

            return (rmins, result);
        }
        #endregion

        #region WfRuntimeManager Jump
        /// <summary>
        /// 创建跳转实例信息
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceJump(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceJump(context, kit: null, ref result);

        public WfRuntimeManager CreateRuntimeInstanceJump(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerJump();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            //检查传入参数是否有效
            //Check if the incoming parameters are valid
            if (string.IsNullOrEmpty(context.BizChannel)
               || string.IsNullOrEmpty(context.BizPK)
               || string.IsNullOrEmpty(context.ProcessId)
               || context.NextActivityPerformers == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceJump.missing.error");
                return rmins;
            }

            if (context.AdminOps != true)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_ErrorArguments;
                result.Message = "Jump requires AdminOps.";
                return rmins;
            }

            //流程跳转时，只能跳转到一个节点
            //When a process jumps, it can only jump to one node
            if (context.NextActivityPerformers.Count() > 1)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_OverOneStep;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceJump.jump.error",
                    context.NextActivityPerformers.Count().ToString());
                return rmins;
            }

            var aim = _sail.ManagerFactory.Activities;
            TaskViewEntity taskView = null;
            var runningNode = kit != null
                ? aim.GetRunningNode(kit, context, out taskView)
                : aim.GetRunningNode(context, out taskView);

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready
                    && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_OtherError;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nonerun.error");
                return rmins;
            }

            if (taskView == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error")))
            {
                return rmins;
            }

            if (!_sail.ManagerFactory.Tasks.CheckTaskStateInRunningState(taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            rmins.TaskView = taskView;
            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.ProcessId = context.ProcessId;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;
            rmins.CmdContext.NextActivityPerformers = context.NextActivityPerformers;
            rmins.CmdContext.AdminOps = context.AdminOps;

            //用于流程注册时间调用时候的流程实例ID提供
            //Provide process instance Id for process registration events
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            rmins.RunningActivityInstance = runningNode;
            rmins.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(context, rmins.CmdContext.NextActivityPerformers);

            var processModel = _sail.ProcessModelFactory.CreateByTask( taskView);
            rmins.ProcessModel = processModel;

            return rmins;
        }
        #endregion

        #region WfRuntimeManager Reject
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceReject(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceReject(context, kit: null, ref result);

        public WfRuntimeManager CreateRuntimeInstanceReject(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerReject();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            //检查传入参数是否有效
            //Check if the incoming parameters are valid
            if (string.IsNullOrEmpty(context.BizChannel)
               || string.IsNullOrEmpty(context.BizPK)
               || string.IsNullOrEmpty(context.ProcessId)
               || context.NextActivityPerformers == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceReject.missing.error");
                return rmins;
            }

            if (context.NextActivityPerformers.Count() > 1)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_OverOneStep;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceReject.jump.error",
                    context.NextActivityPerformers.Count().ToString());
                return rmins;
            }

            var aim = _sail.ManagerFactory.Activities;
            TaskViewEntity taskView = null;
            var runningNode = kit != null
                ? aim.GetRunningNode(kit, context, out taskView)
                : aim.GetRunningNode(context, out taskView);

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready
                    && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_OtherError;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nonerun.error");
                return rmins;
            }

            if (taskView == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error")))
            {
                return rmins;
            }

            if (!AllowRejectTaskState(context, taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            rmins.TaskView = taskView;
            rmins.CmdContext = context;
            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.ProcessId = context.ProcessId;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;

            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;

            var processModel = _sail.ProcessModelFactory.CreateByTask( taskView);
            rmins.ProcessModel = processModel;

            //获取跳转节点信息
            //Obtain jump node information
            var jumpBackActivityId = context.NextActivityPerformers.First().Key;
            var jumpBackActivityInstance = kit != null
                ? aim.GetActivityInstanceLatest(kit, runningNode.ProcessInstanceId, jumpBackActivityId)
                : aim.GetActivityInstanceLatest(runningNode.ProcessInstanceId, jumpBackActivityId);


            //跳转到曾经执行过的节点上,可以作为跳回方式处理
            //Jumping to a node that has been executed before can be handled as a bounce back method
            rmins.IsBackward = true;
            rmins.BackwardContext.ProcessInstance = kit != null
                ? _sail.ProcessInstances.GetById(kit, runningNode.ProcessInstanceId)
                : _sail.ProcessInstances.GetById(runningNode.ProcessInstanceId);
            rmins.BackwardContext.BackwardToTaskActivity = processModel.GetActivity(jumpBackActivityId);

            //获取当前运行节点的上一步节点
            //Retrieve the previous node of the current running node
            bool hasGatewayNode = false;
            var tim = _sail.ManagerFactory.Transitions;
            var lastTaskTransitionInstance = kit != null
                ? tim.GetLastTaskTransition(kit, context.BizChannel, context.BizPK, context.ProcessId)
                : tim.GetLastTaskTransition(context.BizChannel, context.BizPK, context.ProcessId);

            var npc = _sail.ManagerFactory.PreviousSteps;
            var previousActivityInstanceList = (kit != null
                    ? npc.GetPreviousActivityInstanceList(kit, runningNode, true, out hasGatewayNode)
                    : npc.GetPreviousActivityInstanceList(runningNode, true, out hasGatewayNode))
                .ToList();
            var previousActivityInstance = (previousActivityInstanceList.Count > 0) ? previousActivityInstanceList[0] : null;

            //仅仅是回跳到上一步节点，即按SendBack方式处理
            //Just jump back to the previous node and process it according to the SendBack method
            if (previousActivityInstance != null && previousActivityInstance.ActivityId == jumpBackActivityId)
            {
                rmins.BackwardContext.BackwardToTaskActivityInstance = previousActivityInstance;
                rmins.BackwardContext.BackwardToTargetTransitionId =
                    hasGatewayNode == false ? lastTaskTransitionInstance.TransitionId : WfDefine.WF_XPDL_GATEWAY_BYPASS_GUID;        //如果中间有Gateway节点，则没有直接相连的TransitonGUID

                rmins.BackwardContext.BackwardFromActivity = processModel.GetActivity(runningNode.ActivityId);
                rmins.BackwardContext.BackwardFromActivityInstance = runningNode;
                rmins.BackwardContext.BackwardTaskReceiver = WfBackwardTaskReceiver.Instance(
                    previousActivityInstance.ActivityName,
                    previousActivityInstance.EndedUserId,
                    previousActivityInstance.EndedUserName);

                rmins.CmdContext.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(
                    previousActivityInstance.ActivityId,
                    previousActivityInstance.EndedUserId,
                    previousActivityInstance.EndedUserName);
            }
            else
            {
                //回跳到早前节点
                //Jump back to the previous node
                if (jumpBackActivityInstance.ActivityState != (short)ActivityStateEnum.Completed)
                {
                    result.Status = WfExecutedStatus.Exception;
                    result.ExceptionType = WfExceptionType.Jump_NotActivityBackCompleted;
                    result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceReject.back.error");

                    return rmins;
                }

                rmins.BackwardContext.BackwardToTaskActivityInstance = jumpBackActivityInstance;

                //判断两个节点是否有Transition的定义存在
                //Determine whether there is a definition of transition between two nodes
                var transition = processModel.GetForwardTransition(runningNode.ActivityId, jumpBackActivityId);
                rmins.BackwardContext.BackwardToTargetTransitionId = transition != null ? transition.TransitionId : WfDefine.WF_XPDL_GATEWAY_BYPASS_GUID;

                rmins.BackwardContext.BackwardFromActivity = processModel.GetActivity(runningNode.ActivityId);
                rmins.BackwardContext.BackwardFromActivityInstance = runningNode;
                rmins.BackwardContext.BackwardTaskReceiver = WfBackwardTaskReceiver.Instance(
                    jumpBackActivityInstance.ActivityName,
                    jumpBackActivityInstance.EndedUserId,
                    jumpBackActivityInstance.EndedUserName);

                rmins.CmdContext.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(
                    jumpBackActivityInstance.ActivityId,
                    jumpBackActivityInstance.EndedUserId,
                    jumpBackActivityInstance.EndedUserName);
            }

            var activityResourceBack = _sail.RuntimeFactory.CreateActivityResource(rmins.CmdContext,
                rmins.CmdContext.NextActivityPerformers,
                context.Conditions);
            activityResourceBack.AllowSameAsStarterPolicy = false;
            rmins.ActivityResource = activityResourceBack;

            return rmins;
        }
        #endregion

        #region WfRuntimeManager Close
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceClose(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceClose(context, kit: null, ref result);

        public WfRuntimeManager CreateRuntimeInstanceClose(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerClose();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            //检查传入参数是否有效
            //Check if the incoming parameters are valid
            if (string.IsNullOrEmpty(context.BizChannel)
               || string.IsNullOrEmpty(context.BizPK)
               || string.IsNullOrEmpty(context.ProcessId)
               || context.NextActivityPerformers == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceClose.missing.error");
                return rmins;
            }

            //流程跳转时，只能跳转到一个节点
            //When a process jumps, it can only jump to one node
            if (context.NextActivityPerformers.Count() > 1)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_OverOneStep;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceClose.jump.error",
                    context.NextActivityPerformers.Count().ToString());
                return rmins;
            }

            var aim = _sail.ManagerFactory.Activities;
            TaskViewEntity taskView = null;
            ActivityInstanceEntity runningNode = null;

            // 有 TaskId：标准选型。无 TaskId：按 Biz/PI 取在办节点，供发起人撤销（多并行不因无本人待办抛 unique）
            if (!string.IsNullOrWhiteSpace(context.TaskId))
            {
                runningNode = kit != null
                    ? aim.GetRunningNode(kit, context, out taskView)
                    : aim.GetRunningNode(context, out taskView);
            }
            else
            {
                SQLBuilder sql = kit;
                SQLBuilder ownKit = null;
                if (sql == null)
                {
                    ownKit = _sail.UseRunSQL();
                    sql = ownKit;
                }

                try
                {
                    var list = aim.GetRunningActivityInstanceList(
                            sql, context.BizPK, context.ProcessId, context.Version)
                        .ToList();
                    if (!string.IsNullOrEmpty(context.ProcessInstanceId))
                    {
                        list = list
                            .Where(a => string.Equals(
                                a.ProcessInstanceId,
                                context.ProcessInstanceId,
                                StringComparison.Ordinal))
                            .ToList();
                    }

                    // P2-N2：多并行禁止 FirstOrDefault，须显式 TaskId
                    if (list.Count > 1)
                    {
                        result.Status = WfExecutedStatus.Exception;
                        result.ExceptionType = WfExceptionType.Jump_AmbiguousRunningNode;
                        result.ReasonCode = WfExceptionType.Jump_AmbiguousRunningNode;
                        result.Message = _sail.Messages.GetEngineMessage(
                            "wfruntimemanagerfactory.CreateRuntimeInstanceClose.ambiguous.error");
                        return rmins;
                    }

                    runningNode = list.Count == 1 ? list[0] : null;
                    if (runningNode != null)
                    {
                        taskView = _sail.ManagerFactory.Tasks.GetTaskOfMineByActivityInstance(
                            sql, runningNode.ActivityInstanceId, context.UserId);
                    }
                }
                finally
                {
                    ownKit?.Dispose();
                }
            }

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready
                    && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Jump_OtherError;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nonerun.error");
                return rmins;
            }

            ProcessInstanceEntity pi;
            if (kit != null)
                pi = _sail.ProcessInstances.GetById(kit, runningNode.ProcessInstanceId);
            else
                pi = _sail.ProcessInstances.GetById(runningNode.ProcessInstanceId);

            if (!TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error"),
                    allowStarter: true,
                    starterUserId: pi?.CreatedUserId))
            {
                return rmins;
            }

            if (taskView != null
                && !_sail.ManagerFactory.Tasks.CheckTaskStateInRunningState(taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            rmins.TaskView = taskView;
            rmins.CmdContext = context;
            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.ProcessId = context.ProcessId;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;

            //用于流程注册时间调用时候的流程实例ID提供
            //Provide process instance Id for process registration time call
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;

            var processModel = taskView != null
                ? _sail.ProcessModelFactory.CreateByTask(taskView)
                : _sail.ProcessModelFactory.CreateByProcessInstance(pi);
            rmins.ProcessModel = processModel;

            var endActivityId = context.NextActivityPerformers.First().Key;
            var activityResource = _sail.RuntimeFactory.CreateActivityResource(context, context.NextActivityPerformers);
            rmins.ActivityResource = activityResource;
            rmins.RunningActivityInstance = runningNode;

            return rmins;
        }
        #endregion

        #region WfRuntimeManager SendBack
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        internal WfRuntimeManager CreateRuntimeInstanceSendBack(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceSendBack(context, kit: null, ref result);

        internal WfRuntimeManager CreateRuntimeInstanceSendBack(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerSendBack();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            //没有指定退回节点信息
            //No sendback node information specified
            if (context.NextPerformerType != NextPerformerIntTypeEnum.Traced
                && (context.NextActivityPerformers == null || context.NextActivityPerformers.Count == 0))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_IsNull;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.null.error");

                return rmins;
            }

            //先查找当前用户正在办理的运行节点
            //First, search for the running node that the current user is currently processing
            var aim = _sail.ManagerFactory.Activities;
            TaskViewEntity taskView = null;
            var runningNode = kit != null
                ? aim.GetRunningNode(kit, context, out taskView)
                : aim.GetRunningNode(context, out taskView);

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nonerun.error");

                return rmins;
            }

            if (taskView == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.Sendback_NotMineTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nonetask.error")))
            {
                return rmins;
            }

            if (!_sail.ManagerFactory.Tasks.CheckTaskStateInRunningState(taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            var activityType = EnumHelper.ParseEnum<ActivityTypeEnum>(runningNode.ActivityType.ToString());
            if (XPDLHelper.IsSimpleComponentNode(activityType) == false
                 && XPDLHelper.IsCrossOverComponentNode(activityType) == false)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_NotTaskNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nottask.error");
                return rmins;
            }

            //获取上一步节点信息
            //Obtain the previous node information
            var hasGatewayPassed = false;
            var processInstance = kit != null
                ? _sail.ProcessInstances.GetById(kit, runningNode.ProcessInstanceId)
                : _sail.ProcessInstances.GetById(runningNode.ProcessInstanceId);
            var processModel = _sail.ProcessModelFactory.CreateByProcessInstance( processInstance);
            var previousStepChecker = _sail.ManagerFactory.PreviousSteps;
            var previousActivityList = previousStepChecker.GetPreviousActivityList(runningNode, processModel, out hasGatewayPassed);

            //判断退回是否有效
            //Determine if the return is valid
            if (previousActivityList == null || previousActivityList.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_IsNull;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.empty.error");
                return rmins;
            }

            //前端用户指定退回步骤的模式
            //Front end user specifies the mode of return steps
            if (context.NextPerformerType != NextPerformerIntTypeEnum.Traced)
            {
                if (context.NextActivityPerformers == null || context.NextActivityPerformers.Count == 0)
                {
                    result.Status = WfExecutedStatus.Exception;
                    result.ExceptionType = WfExceptionType.Sendback_IsNull;
                    result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.noneperformer.error");

                    return rmins;
                }

                // 直线上一跳唯一时：Prev 必须落到该上一岗；History/Starter 允许落到已办结办理岗
                if (previousActivityList.Count == 1)
                {
                    var onlyActivityId = previousActivityList[0].ActivityId;
                    foreach (var step in context.NextActivityPerformers)
                    {
                        if (step.Key == onlyActivityId)
                            continue;
                        if (IsCompletedSendBackWorkItem(kit, processModel, runningNode, step.Key))
                            continue;

                        result.Status = WfExecutedStatus.Exception;
                        result.ExceptionType = WfExceptionType.Sendback_IsTooManyPrevious;
                        result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.notunique.error");
                        return rmins;
                    }
                }
            }
            else
            {
                //Traced 用于直接返回上一步使用，测试模式
                //Traced is used to directly return to the previous step for testing mode
                var prevActivity = previousActivityList[0];
                var performerList = PerformerBuilder.CreatePerformerList(runningNode.CreatedUserId, runningNode.CreatedUserName);
                context.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(prevActivity.ActivityId, performerList);
            }

            rmins.TaskView = taskView;
            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            rmins.ProcessInstance = processInstance;
            rmins.ProcessModel = processModel;

            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;
            rmins.CmdContext.NextActivityPerformers = context.NextActivityPerformers;

            //设置退回选项类
            //Set sendback options
            var sendbackOperation = new SendBackOperation();
            sendbackOperation.BackwardType = BackwardTypeEnum.Sendback;
            sendbackOperation.ProcessInstance = processInstance;
            sendbackOperation.BackwardFromActivityInstance = runningNode;
            sendbackOperation.HasGatewayPassed = hasGatewayPassed;
            sendbackOperation.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(context, rmins.CmdContext.NextActivityPerformers);
            sendbackOperation.ActivityResource.AllowSameAsStarterPolicy = false;
            sendbackOperation.ProcessModel = processModel;
            sendbackOperation.IsCancellingBrothersNode = (context.ControlParameterSheet != null 
                    && context.ControlParameterSheet.IsCancellingBrothersNode == 1) ? true : false;

            rmins.SendBackOperation = sendbackOperation;

            return rmins;
        }

        /// <summary>
        /// 判断传递的步骤是否在列表中
        /// </summary>
        private static bool IsInvalidStepsInPrevousActivityList(IList<Activity> previousActivityList, 
            IDictionary<string, PerformerList> steps,
            IList<Activity> sendbackPreviousActivityList)
        {
            var isInvalid = false;
            foreach (var key in steps.Keys)
            {
                var activity = previousActivityList.Single(s => s.ActivityId == key);
                if (activity == null)
                {
                    isInvalid = true;
                    break;
                }
                else if (activity.ActivityType == ActivityTypeEnum.StartNode)
                {
                    isInvalid = true;
                    break;
                }
                else
                {
                    sendbackPreviousActivityList.Add(activity);
                }
            }
            return isInvalid;
        }


        /// <summary>
        /// 过滤前置节点
        /// </summary>
        private static IList<Activity> FilterPreviousActivityList(IList<Activity> previousActivityList,
            IList<ActivityInstanceEntity> previousActivityInstanceList)
        {
            IList<Activity> activityList = new List<Activity>();
            foreach (var activity in previousActivityList)
            {
                var list = previousActivityInstanceList.Where(a => a.ActivityId == activity.ActivityId).ToList();
                if (list != null && list.Count > 0)
                {
                    activityList.Add(activity);
                }
            }
            return activityList;
        }
        #endregion

        #region WfRuntimeManager Withdraw
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        internal WfRuntimeManager CreateRuntimeInstanceWithdraw(FlowCommandContext context,
           ref WfExecutedResult result)
            => CreateRuntimeInstanceWithdraw(context, kit: null, ref result);

        internal WfRuntimeManager CreateRuntimeInstanceWithdraw(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerSendBack();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            if (context.TaskId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Withdraw_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.missingtaskid.error");
                return rmins;
            }
            //获取已经完成任务的信息
            //Retrieve information on completed tasks
            var tm = _sail.ManagerFactory.Tasks;
            var taskDone = kit != null
                ? tm.GetTaskView(kit, context.TaskId)
                : tm.GetTaskView(context.TaskId);

            if (taskDone == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskDone,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.Sendback_NotMineTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.nonetask.error")))
            {
                return rmins;
            }

            context.NextActivityPerformers = NextStepUtility.CreateNextStepPerformerList(taskDone.ActivityId,
                taskDone.SignId, taskDone.SignName);

            //没有指定退回节点信息
            //No return node information specified
            if (context.NextActivityPerformers == null || context.NextActivityPerformers.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_IsNull;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.noneperformer.error");

                return rmins;
            }

            //获取待办任务
            //Get todo tasks
            var tim = _sail.ManagerFactory.Transitions;
            var nextStepList = (kit != null
                    ? tim.GetTargetActivityInstanceList(kit, taskDone.ActivityInstanceId)
                    : tim.GetTargetActivityInstanceList(taskDone.ActivityInstanceId))
                .ToList();

            var openTargets = nextStepList
                .Where(a => a != null
                    && (a.ActivityState == (short)ActivityStateEnum.Ready
                        || a.ActivityState == (short)ActivityStateEnum.Running))
                .ToList();

            // 串行会签席间推进不写连线，撤回改按 CompleteOrder 找下一席
            var doneAi = kit != null
                ? _sail.ManagerFactory.Activities.GetById(kit, taskDone.ActivityInstanceId)
                : _sail.ManagerFactory.Activities.GetById(taskDone.ActivityInstanceId);
            var sequenceNext = TryFindOpenSequenceSibling(kit, doneAi);
            if (sequenceNext != null)
                openTargets = [sequenceNext];

            if (openTargets.Count != 1)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.nonerun.error");
                return rmins;
            }

            ActivityInstanceEntity runningNode = openTargets[0];

            if (runningNode.ActivityType == (short)ActivityTypeEnum.MultiSignNode
                && string.IsNullOrWhiteSpace(runningNode.MainActInstanceId))
            {
                SQLBuilder sql = kit;
                SQLBuilder ownKit = null;
                if (sql == null)
                {
                    ownKit = _sail.UseRunSQL();
                    sql = ownKit;
                }

                try
                {
                    var aim = _sail.ManagerFactory.Activities;
                    var childList = (aim.GetActivityMulitipleInstanceWithStateBatch(
                            sql,
                            runningNode.ProcessInstanceId,
                            runningNode.ActivityInstanceId,
                            (short)ActivityStateEnum.Ready)
                        ?? Enumerable.Empty<ActivityInstanceEntity>())
                        .Concat(aim.GetActivityMulitipleInstanceWithStateBatch(
                            sql,
                            runningNode.ProcessInstanceId,
                            runningNode.ActivityInstanceId,
                            (short)ActivityStateEnum.Running)
                            ?? Enumerable.Empty<ActivityInstanceEntity>())
                        .Where(a => a != null)
                        .GroupBy(a => a.ActivityInstanceId)
                        .Select(g => g.First())
                        .ToList();
                    if (childList.Count != 1)
                    {
                        result.Status = WfExecutedStatus.Exception;
                        result.ExceptionType = WfExceptionType.Sendback_NotInRunning;
                        result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.nonerun.error");
                        return rmins;
                    }
                    runningNode = childList[0];
                }
                finally
                {
                    ownKit?.Dispose();
                }
            }

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready && runningNode.ActivityState !=(short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.nonerun.error");

                return rmins;
            }

            var activityType = EnumHelper.ParseEnum<ActivityTypeEnum>(runningNode.ActivityType.ToString());
            if (XPDLHelper.IsSimpleComponentNode(activityType) == false
                 && XPDLHelper.IsCrossOverComponentNode(activityType) == false)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_NotTaskNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.nottask.error");
                return rmins;
            }

            var taskToDo = PickOpenTaskView(tm, kit, runningNode.ProcessInstanceId, runningNode.ActivityInstanceId);
            if (taskToDo == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_NotMineTask;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.nonetask.error");
                return rmins;
            }
            // 保留撤回操作者 UserId/UserName，勿改写成下一节点办理人

            //获取上一步节点信息
            //Obtain the previous node information
            var hasGatewayPassed = false;
            var processInstance = kit != null
                ? _sail.ProcessInstances.GetById(kit, runningNode.ProcessInstanceId)
                : _sail.ProcessInstances.GetById(runningNode.ProcessInstanceId);
            
            var previousStepChecker = _sail.ManagerFactory.PreviousSteps;
            var processModel = _sail.ProcessModelFactory.CreateByTask( taskToDo);
            var previousActivityList = previousStepChecker.GetPreviousActivityList(runningNode, processModel, out hasGatewayPassed);

            //判断退回是否有效
            //Determine if the return is valid
            if (previousActivityList == null || previousActivityList.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Sendback_IsNull;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.empty.error");
                return rmins;
            }

            //检查节点是否一致
            //Check if the nodes are consistent
            if (previousActivityList.Count == 1)
            {
                var onlyActivityId = previousActivityList[0].ActivityId;
                var isOnly = true;
                foreach (var step in context.NextActivityPerformers)
                {
                    if (step.Key != onlyActivityId)
                    {
                        isOnly = false;
                        break;
                    }
                }

                //存在不一致的退回节点
                //There are inconsistent return nodes
                if (isOnly == false)
                {
                    result.Status = WfExecutedStatus.Exception;
                    result.ExceptionType = WfExceptionType.Sendback_IsTooManyPrevious;
                    result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceWithdraw.notunique.error");

                    return rmins;
                }
            }

            rmins.TaskView = taskToDo;
            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;
            rmins.ProcessInstance = processInstance;
            rmins.ProcessModel = processModel;

            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;
            rmins.CmdContext.NextActivityPerformers = context.NextActivityPerformers;

            //设置退回选项类
            //Set return option class
            var sendbackOperation = new SendBackOperation();
            sendbackOperation.BackwardType = BackwardTypeEnum.Withdrawed;
            sendbackOperation.ProcessInstance = processInstance;
            sendbackOperation.BackwardFromActivityInstance = runningNode;
            sendbackOperation.HasGatewayPassed = hasGatewayPassed;
            sendbackOperation.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(context, rmins.CmdContext.NextActivityPerformers);
            sendbackOperation.ActivityResource.AllowSameAsStarterPolicy = false;
            sendbackOperation.ProcessModel = processModel;

            //撤销时默认撤销各个并行分支
            //Default revocation of each parallel branch during revocation
            sendbackOperation.IsCancellingBrothersNode = true;          

            rmins.SendBackOperation = sendbackOperation;

            return rmins;
        }
        #endregion

        #region WfRuntimeManager Resend
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        internal WfRuntimeManager CreateRuntimeInstanceResend(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceResend(context, kit: null, ref result);

        internal WfRuntimeManager CreateRuntimeInstanceResend(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            WfRuntimeManager rmins = new WfRuntimeManagerResend();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            if (context.TaskId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resend_NotTaskNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceResend.missingtaskid.error");

                return rmins;
            }

            //获取退回源活动实例数据
            //Retrieve the data of the returned source activity instance
            var tm = _sail.ManagerFactory.Tasks;
            var taskView = kit != null
                ? tm.GetTaskView(kit, context.TaskId)
                : tm.GetTaskView(context.TaskId);
            if (taskView == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resend_NotTaskNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceResend.missingtaskid.error");
                return rmins;
            }

            if (!TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error")))
            {
                return rmins;
            }

            if (!tm.CheckTaskStateInRunningState(taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            var aim = _sail.ManagerFactory.Activities;
            var runningActivityInstance = kit != null
                ? aim.GetById(kit, taskView.ActivityInstanceId)
                : aim.GetById(taskView.ActivityInstanceId);
            if (runningActivityInstance == null || runningActivityInstance.BackSrcActInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resend_WithoutBackSourceNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceResend.nonebacksrc.error");

                return rmins;
            }
            var backSrcActivityInstance = kit != null
                ? aim.GetById(kit, runningActivityInstance.BackSrcActInstanceId)
                : aim.GetById(runningActivityInstance.BackSrcActInstanceId);

            rmins.TaskView = taskView;
            rmins.RunningActivityInstance = runningActivityInstance;
            rmins.ProcessModel = _sail.ProcessModelFactory.CreateByTask( taskView);

            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;
            if (context.ControlParameterSheet != null
                && context.ControlParameterSheet.RecreatedMultipleInstanceWhenResending == 1)
            {
                rmins.CmdContext.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(
                    backSrcActivityInstance.ActivityId,
                    context.NextActivityPerformers[backSrcActivityInstance.ActivityId]);
            }
            else
            {
                rmins.CmdContext.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(
                    backSrcActivityInstance.ActivityId,
                    runningActivityInstance.CreatedUserId,
                    runningActivityInstance.CreatedUserName);
            }
            rmins.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(context, rmins.CmdContext.NextActivityPerformers);

            //用于流程注册事件时的流程实例ID提供
            //Provide process instance Id for process registration events
            rmins.ProcessInstanceId = runningActivityInstance.ProcessInstanceId;

            return rmins;
        }
        #endregion

        #region WfRuntimerManager Revise
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceRevise(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceRevise(context, kit: null, ref result);

        public WfRuntimeManager CreateRuntimeInstanceRevise(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            WfRuntimeManager rmins = new WfRuntimeManagerRevise();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            if (context.TaskId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resend_NotTaskNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceRevise.missingtaskid.error");

                return rmins;
            }

            //获取退回源活动实例数据
            //Retrieve the data of the returned source activity instance
            var tm = _sail.ManagerFactory.Tasks;
            var taskView = kit != null
                ? tm.GetTaskView(kit, context.TaskId)
                : tm.GetTaskView(context.TaskId);
            if (taskView == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resend_NotTaskNode;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceRevise.missingtaskid.error");
                return rmins;
            }

            if (!TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.nonetask.error")))
            {
                return rmins;
            }

            if (!tm.CheckTaskStateInRunningState(taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            var aim = _sail.ManagerFactory.Activities;

            rmins.TaskView = taskView;
            rmins.RunningActivityInstance = kit != null
                ? aim.GetById(kit, taskView.ActivityInstanceId)
                : aim.GetById(taskView.ActivityInstanceId);
            rmins.ProcessModel = _sail.ProcessModelFactory.CreateByTask( taskView);

            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;
            rmins.CmdContext.NextActivityPerformers = context.NextActivityPerformers;
            rmins.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(context, rmins.CmdContext.NextActivityPerformers);

            //用于流程注册事件时的流程实例ID提供
            //Provide process instance Id for process registration events
            rmins.ProcessInstanceId = taskView.ProcessInstanceId;

            return rmins;
        }
        #endregion

        #region WfRuntimeManager Reverse
        /// <summary>
        /// 创建返签运行时（无 kit：自开连接读；办理信封内请用 kit 重载）。
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceReverse(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceReverse(context, kit: null, ref result);

        /// <summary>
        /// 按 <see cref="FlowCommandContext.ProcessInstanceId"/> 定位可返签实例；禁止 Latest 回落。
        /// 办结从结束节点回溯；终止/取消/作废落到最后一个已办完的人工岗。
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceReverse(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerReverse();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            if (string.IsNullOrWhiteSpace(context?.ProcessInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Reverse_ErrorArguments;
                result.Message = "Reverse requires ProcessInstanceId.";
                return rmins;
            }

            var pim = _sail.ProcessInstances;
            var processInstance = kit != null
                ? pim.GetById(kit, context.ProcessInstanceId.Trim())
                : pim.GetById(context.ProcessInstanceId.Trim());
            if (processInstance == null || !IsReverseAllowedState(processInstance.ProcessState))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Reverse_NotInCompleted;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceReverse.error");
                return rmins;
            }

            rmins.ProcessInstanceId = processInstance.ProcessInstanceId;

            var processModel = _sail.ProcessModelFactory.CreateByProcessInstance(processInstance);
            ActivityInstanceEntity fromActivityInstance;
            Activity fromActivity;
            ActivityInstanceEntity lastTaskActivityInstance;
            bool hasGatewayNode;
            bool skippedNonWorkItem;
            string reverseTransitionId;

            if (processInstance.ProcessState == (short)ProcessStateEnum.Completed)
            {
                if (!TryResolveCompletedReverseAnchor(
                        kit,
                        processInstance,
                        processModel,
                        result,
                        out fromActivityInstance,
                        out fromActivity,
                        out lastTaskActivityInstance,
                        out hasGatewayNode,
                        out skippedNonWorkItem,
                        out reverseTransitionId))
                    return rmins;
            }
            else if (!TryResolveAbortedReverseAnchor(
                         kit,
                         processInstance,
                         processModel,
                         result,
                         out fromActivityInstance,
                         out fromActivity,
                         out lastTaskActivityInstance))
            {
                return rmins;
            }
            else
            {
                hasGatewayNode = true;
                skippedNonWorkItem = true;
                reverseTransitionId = string.Empty;
            }

            // 属主：AdminOps 豁免；否则须为该人工 AI 办理人（对齐 Withdraw；主体=EndedUserId）。
            var tm = _sail.ManagerFactory.Tasks;
            var lastTaskView = kit != null
                ? tm.GetTaskViewByActivity(
                    kit, processInstance.ProcessInstanceId, lastTaskActivityInstance.ActivityInstanceId)
                : tm.GetTaskViewByActivity(
                    processInstance.ProcessInstanceId, lastTaskActivityInstance.ActivityInstanceId);
            var ownershipSignId = !string.IsNullOrWhiteSpace(lastTaskActivityInstance.EndedUserId)
                ? lastTaskActivityInstance.EndedUserId
                : lastTaskView?.SignId;
            var ownershipView = new TaskViewEntity
            {
                TaskId = lastTaskView?.TaskId,
                SignId = ownershipSignId,
                ActivityInstanceId = lastTaskActivityInstance.ActivityInstanceId
            };

            if (!TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    ownershipView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.Reverse_NotMineTask,
                    _sail.Messages.GetEngineMessage(
                        "wfruntimemanagerfactory.CreateRuntimeInstanceReverse.nonetask.error")))
            {
                return rmins;
            }

            var lastTaskActivity = processModel.GetActivity(lastTaskActivityInstance.ActivityId);

            rmins.CmdContext.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(
                lastTaskActivityInstance.ActivityId,
                lastTaskActivityInstance.EndedUserId,
                lastTaskActivityInstance.EndedUserName);

            rmins.ActivityResource = _sail.RuntimeFactory.CreateActivityResource(
                context, rmins.CmdContext.NextActivityPerformers);
            rmins.ActivityResource.AllowSameAsStarterPolicy = false;
            rmins.CmdContext.BizChannel = context.BizChannel;
            rmins.CmdContext.BizPK = context.BizPK;
            rmins.CmdContext.ProcessId = context.ProcessId;
            rmins.CmdContext.ProcessInstanceId = processInstance.ProcessInstanceId;
            rmins.CmdContext.UserId = context.UserId;
            rmins.CmdContext.UserName = context.UserName;

            rmins.BackwardContext.ProcessInstance = processInstance;
            rmins.BackwardContext.BackwardToTaskActivity = lastTaskActivity;
            rmins.BackwardContext.BackwardToTaskActivityInstance = lastTaskActivityInstance;
            // 中间隔了网关或自动节点，或非办结终态没有结束边时，不能直接当返签目标 Transition。
            rmins.BackwardContext.BackwardToTargetTransitionId =
                hasGatewayNode == false && skippedNonWorkItem == false
                    ? reverseTransitionId
                    : string.Empty;
            rmins.BackwardContext.BackwardFromActivity = fromActivity;
            rmins.BackwardContext.BackwardFromActivityInstance = fromActivityInstance;
            rmins.BackwardContext.BackwardTaskReceiver = WfBackwardTaskReceiver.Instance(
                lastTaskActivityInstance.ActivityName,
                lastTaskActivityInstance.EndedUserId,
                lastTaskActivityInstance.EndedUserName);

            return rmins;
        }

        static bool IsReverseAllowedState(short? processState)
        {
            return processState == (short)ProcessStateEnum.Completed
                   || processState == (short)ProcessStateEnum.Terminated
                   || processState == (short)ProcessStateEnum.Canceled
                   || processState == (short)ProcessStateEnum.Discarded;
        }

        bool TryResolveCompletedReverseAnchor(
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            IProcessModel processModel,
            WfExecutedResult result,
            out ActivityInstanceEntity fromActivityInstance,
            out Activity fromActivity,
            out ActivityInstanceEntity lastTaskActivityInstance,
            out bool hasGatewayNode,
            out bool skippedNonWorkItem,
            out string reverseTransitionId)
        {
            fromActivityInstance = null;
            fromActivity = null;
            lastTaskActivityInstance = null;
            hasGatewayNode = false;
            skippedNonWorkItem = false;
            reverseTransitionId = string.Empty;

            var tim = _sail.ManagerFactory.Transitions;
            var endTracks = kit != null
                ? tim.GetTransitionInstanceListByProcessInstance(
                    kit, processInstance.BizPK, processInstance.ProcessId, processInstance.ProcessInstanceId)
                : tim.GetTransitionInstanceListByProcessInstance(
                    processInstance.BizPK, processInstance.ProcessId, processInstance.ProcessInstanceId);
            var endTransitionInstance = TrackKinds.GraphTracks(endTracks)
                .Where(t => t.ToActType == (short)ActivityTypeEnum.EndNode)
                .OrderByDescending(t => t.CreatedDateTime)
                .FirstOrDefault();
            if (endTransitionInstance == null
                || string.IsNullOrWhiteSpace(endTransitionInstance.ToActInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Reverse_ErrorArguments;
                result.Message = "Reverse end transition not found for process instance.";
                return false;
            }

            fromActivity = processModel.GetActivity(endTransitionInstance.ToActId);
            var aim = _sail.ManagerFactory.Activities;
            fromActivityInstance = kit != null
                ? aim.GetById(kit, endTransitionInstance.ToActInstanceId)
                : aim.GetById(endTransitionInstance.ToActInstanceId);
            if (fromActivityInstance == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Reverse_ErrorArguments;
                result.Message = "Reverse end activity instance not found.";
                return false;
            }

            var npc = _sail.ManagerFactory.PreviousSteps;
            lastTaskActivityInstance = ResolveLastHumanWorkItemBefore(
                kit, npc, fromActivityInstance, out hasGatewayNode, out skippedNonWorkItem);
            if (lastTaskActivityInstance == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Reverse_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceReverse.noprevious.error");
                return false;
            }

            reverseTransitionId = endTransitionInstance.TransitionId;
            return true;
        }

        bool TryResolveAbortedReverseAnchor(
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            IProcessModel processModel,
            WfExecutedResult result,
            out ActivityInstanceEntity fromActivityInstance,
            out Activity fromActivity,
            out ActivityInstanceEntity lastTaskActivityInstance)
        {
            fromActivityInstance = null;
            fromActivity = null;
            lastTaskActivityInstance = null;

            var activities = ListProcessActivityInstances(kit, processInstance.ProcessInstanceId);
            lastTaskActivityInstance = activities
                .Where(ai => ai != null
                             && IsHumanWorkItem(ai)
                             && ai.ActivityState == (short)ActivityStateEnum.Completed)
                .OrderByDescending(ai => ai.EndedDateTime ?? ai.CreatedDateTime)
                .FirstOrDefault();
            if (lastTaskActivityInstance == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Reverse_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceReverse.noprevious.error");
                return false;
            }

            fromActivityInstance = activities
                .Where(ai => ai != null
                             && IsHumanWorkItem(ai)
                             && (ai.ActivityState == (short)ActivityStateEnum.Terminated
                                 || ai.ActivityState == (short)ActivityStateEnum.Cancelled))
                .OrderByDescending(ai => ai.EndedDateTime ?? ai.CreatedDateTime)
                .FirstOrDefault()
                ?? lastTaskActivityInstance;
            fromActivity = processModel.GetActivity(fromActivityInstance.ActivityId);
            return true;
        }

        IList<ActivityInstanceEntity> ListProcessActivityInstances(SQLBuilder kit, string processInstanceId)
        {
            var aim = _sail.ManagerFactory.Activities;
            if (kit != null)
                return aim.GetActivityInstanceList(kit, processInstanceId) ?? new List<ActivityInstanceEntity>();
            var localKit = _sail.UseRunSQL();
            return aim.GetActivityInstanceList(localKit, processInstanceId) ?? new List<ActivityInstanceEntity>();
        }

        static bool IsHumanWorkItem(ActivityInstanceEntity activityInstance)
        {
            if (activityInstance?.ActivityType == null)
                return false;
            var activityType = EnumHelper.ParseEnum<ActivityTypeEnum>(activityInstance.ActivityType.ToString());
            return XPDLHelper.IsWorkItem(activityType);
        }

        /// <summary>
        /// 显式驳回要求待办打开。Leave 否决嵌套时，本次 Run 已办结的投票席且活动仍打开，允许继续回跳。
        /// </summary>
        bool IsCompletedSendBackWorkItem(
            SQLBuilder kit,
            IProcessModel processModel,
            ActivityInstanceEntity runningNode,
            string activityId)
        {
            if (processModel == null || runningNode == null || string.IsNullOrWhiteSpace(activityId))
                return false;
            var activity = processModel.GetActivity(activityId);
            if (activity == null
                || activity.ActivityType == ActivityTypeEnum.StartNode
                || !XPDLHelper.IsWorkItem(activity.ActivityType))
                return false;

            var aim = _sail.ManagerFactory.Activities;
            var completed = kit != null
                ? aim.GetActivityInstanceListCompletedSimple(kit, runningNode.ProcessInstanceId, activityId)
                : aim.GetActivityInstanceListCompletedSimple(runningNode.ProcessInstanceId, activityId);
            return completed != null && completed.Count > 0;
        }

        bool AllowRejectTaskState(FlowCommandContext context, TaskViewEntity taskView)
        {
            if (_sail.ManagerFactory.Tasks.CheckTaskStateInRunningState(taskView))
                return true;
            if (context?.LeaveVetoNested != true || taskView == null)
                return false;
            if (taskView.TaskState != (short)TaskStateEnum.Completed)
                return false;
            if (taskView.ActivityState != (short)ActivityStateEnum.Ready
                && taskView.ActivityState != (short)ActivityStateEnum.Running)
                return false;
            if (taskView.ProcessState != null
                && taskView.ProcessState != (short)ProcessStateEnum.Running)
                return false;
            return true;
        }

        /// <summary>
        /// 从 <paramref name="fromAi"/>（通常为 End）向前回溯，跳过非工作项（服务/AI/脚本等），
        /// 返回最后一个人工办理 AI；网关由 PreviousStepChecker 展开。
        /// </summary>
        static ActivityInstanceEntity ResolveLastHumanWorkItemBefore(
            SQLBuilder kit,
            IPreviousStepChecker npc,
            ActivityInstanceEntity fromAi,
            out bool hasGatewayNode,
            out bool skippedNonWorkItem)
        {
            hasGatewayNode = false;
            skippedNonWorkItem = false;
            if (npc == null || fromAi == null)
                return null;

            var current = fromAi;
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const int maxHops = 64;
            for (var hop = 0; hop < maxHops; hop++)
            {
                if (!visited.Add(current.ActivityInstanceId))
                    return null;

                bool hopGateway = false;
                var previousList = (kit != null
                        ? npc.GetPreviousActivityInstanceList(kit, current, false, out hopGateway)
                        : npc.GetPreviousActivityInstanceList(current, false, out hopGateway))
                    ?.Where(a => a != null)
                    .ToList();
                if (hopGateway)
                    hasGatewayNode = true;
                if (previousList == null || previousList.Count == 0)
                    return null;

                ActivityInstanceEntity workItem = null;
                ActivityInstanceEntity autoFallback = null;
                foreach (var ai in previousList)
                {
                    var activityType = EnumHelper.ParseEnum<ActivityTypeEnum>(ai.ActivityType.ToString());
                    if (XPDLHelper.IsWorkItem(activityType))
                    {
                        workItem = ai;
                        break;
                    }

                    if (autoFallback == null
                        && activityType != ActivityTypeEnum.StartNode
                        && activityType != ActivityTypeEnum.EndNode)
                    {
                        autoFallback = ai;
                    }
                }

                if (workItem != null)
                    return workItem;

                if (autoFallback == null)
                    return null;

                skippedNonWorkItem = true;
                current = autoFallback;
            }

            return null;
        }

        static void CollectLeafActivityIds(
            NextActivityComponent node,
            IDictionary<string, PerformerList> performers,
            PerformerList performerList)
        {
            if (node == null)
                return;
            if (node.HasChildren)
            {
                foreach (NextActivityComponent child in node)
                    CollectLeafActivityIds(child, performers, performerList);
                return;
            }

            var activityId = node.Activity?.ActivityId;
            if (!string.IsNullOrWhiteSpace(activityId) && !performers.ContainsKey(activityId))
                performers[activityId] = performerList;
        }

        IDictionary<string, string> MergeHandleConditions(
            SQLBuilder kit,
            TaskViewEntity taskView,
            IDictionary<string, string> request)
        {
            var bag = request ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            return _sail.ManagerFactory.ProcessVariables.GetVariableByTask(kit, taskView, bag) ?? bag;
        }

        static TaskViewEntity PickOpenTaskView(
            sailflow.data.ITaskManager tm,
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId)
        {
            var view = kit != null
                ? tm.GetTaskViewByActivity(kit, processInstanceId, activityInstanceId)
                : tm.GetTaskViewByActivity(processInstanceId, activityInstanceId);
            if (view != null
                && (view.TaskState == (short)TaskStateEnum.Waiting
                    || view.TaskState == (short)TaskStateEnum.Reading))
                return view;
            return null;
        }
        #endregion

        #region WfRuntimeManager SignForward
        /// <summary>
        /// 创建运行时实例对象
        /// </summary>
        public WfRuntimeManager CreateRuntimeInstanceSignForward(FlowCommandContext context,
            ref WfExecutedResult result)
            => CreateRuntimeInstanceSignForward(context, kit: null, ref result);

        public WfRuntimeManager CreateRuntimeInstanceSignForward(FlowCommandContext context,
            SQLBuilder kit,
            ref WfExecutedResult result)
        {
            var rmins = new WfRuntimeManagerSignForward();
            rmins.WfExecutedResult = result = new WfExecutedResult();
            rmins.Sail = _sail;

            if (string.IsNullOrEmpty(context.BizChannel)
                || string.IsNullOrEmpty(context.BizPK)
                || string.IsNullOrEmpty(context.ProcessId)
                || context.NextActivityPerformers == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.SignForward_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSignForward.missing.error");
                return rmins;
            }

            if (context.NextActivityPerformers.Count() == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.SignForward_NoneSigners;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSignForward.noneperformer.error");
                return rmins;
            }

            rmins.CmdContext = context;

            var aim = _sail.ManagerFactory.Activities;
            TaskViewEntity taskView = null;
            var runningNode = kit != null
                ? aim.GetRunningNode(kit, context, out taskView)
                : aim.GetRunningNode(context, out taskView);

            if (runningNode == null
                || (runningNode.ActivityState != (short)ActivityStateEnum.Ready
                    && runningNode.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.SignForward_ErrorArguments;
                result.Message = _sail.Messages.GetEngineMessage(
                    "wfruntimemanagerfactory.CreateRuntimeInstanceSendBack.nonerun.error");
                return rmins;
            }

            if (taskView == null
                || !TaskOwnershipGuard.TryAllowMineOrAdmin(
                    _sail,
                    taskView,
                    context.UserId,
                    context.AdminOps,
                    result,
                    WfExceptionType.RunApp_HasNoTask,
                    _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceSignForward.nonetask.error")))
            {
                return rmins;
            }

            if (!_sail.ManagerFactory.Tasks.CheckTaskStateInRunningState(taskView))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.RunApp_NotInRunning;
                result.Message = _sail.Messages.GetEngineMessage("wfruntimemanagerfactory.CreateRuntimeInstanceAppRunning.notrunning.error");
                return rmins;
            }

            //用于注册事件时候的流程Id
            //Process Id used for registering events
            rmins.ProcessInstanceId = runningNode.ProcessInstanceId;

            var processModel = _sail.ProcessModelFactory.CreateByTask( taskView);
            var activityResource = _sail.RuntimeFactory.CreateActivityResource(context, 
                context.NextActivityPerformers, 
                context.Conditions);
            rmins.TaskView = taskView;
            rmins.RunningActivityInstance = runningNode;
            rmins.ProcessModel = processModel;
            rmins.ActivityResource = activityResource;

            return rmins;
        }

        /// <summary>串行会签已办席：下一 CompleteOrder 且仍打开的兄弟席。</summary>
        ActivityInstanceEntity TryFindOpenSequenceSibling(SQLBuilder kit, ActivityInstanceEntity doneAi)
        {
            if (doneAi == null
                || string.IsNullOrWhiteSpace(doneAi.MainActInstanceId)
                || doneAi.CompleteOrder is not float order
                || order <= 0
                || IActivityInstanceManager.IsSignForwardContainer(doneAi))
                return null;

            var nextOrder = order + 1;
            SQLBuilder sql = kit;
            SQLBuilder ownKit = null;
            if (sql == null)
            {
                ownKit = _sail.UseRunSQL();
                sql = ownKit;
            }

            try
            {
                var aim = _sail.ManagerFactory.Activities;
                var ready = aim.GetActivityMulitipleInstanceWithState(
                    sql, doneAi.MainActInstanceId, doneAi.ProcessInstanceId, (short)ActivityStateEnum.Ready)
                    ?? [];
                var running = aim.GetActivityMulitipleInstanceWithState(
                    sql, doneAi.MainActInstanceId, doneAi.ProcessInstanceId, (short)ActivityStateEnum.Running)
                    ?? [];
                var hits = ready.Concat(running)
                    .Where(a => a != null
                        && a.CompleteOrder is float o
                        && Math.Abs(o - nextOrder) < 0.001f)
                    .GroupBy(a => a.ActivityInstanceId)
                    .Select(g => g.First())
                    .ToList();
                return hits.Count == 1 ? hits[0] : null;
            }
            finally
            {
                ownKit?.Dispose();
            }
        }
        #endregion

    }
}
