
using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.xml;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.result;
using sailflow.run;
using sailflow.events;
using sailflow.hooks;

using sailflow.factory;
using sailflow.lanes;
namespace sailflow.run{
    /// <summary>
    /// B · 节点执行编排袋（L-Cmd）。由 MediatorFactory 按次 Create；字段遵守专题 B.0。
    /// 对 A 仅只读引用（<see cref="Sail"/> / ManagerFactory）；不在袋内缓存 Manager 实例字段。
    /// 入参袋见 <see cref="FlowCommandContext"/>——本类不是命令入参 Context。
    /// </summary>
    internal abstract class NodeMediator : INodeMediator
    {
        #region 属性

        private ActivityForwardContext _activityForwardContext;
        protected ActivityForwardContext ActivityForwardContext
        {
            get
            {
                return _activityForwardContext;
            }
        }

        private BackwardContext _backwardContext;
        protected BackwardContext BackwardContext
        {
            get
            {
                return _backwardContext;
            }
        }

        private SQLBuilder _kit;
        protected SQLBuilder Kit
        {
            get
            {
                return _kit;
            }
        }

        private LinkContext _linkContext;
        public LinkContext LinkContext
        {
            get
            {
                if (_linkContext == null)
                    _linkContext = new LinkContext();

                return _linkContext;
            }
        }

        /// <summary>A · 经 ManagerFactory；不缓存字段。</summary>
        internal IActivityInstanceManager IActivityInstanceManager => Sail.ManagerFactory.Activities;

        /// <summary>A · 经 ManagerFactory；不缓存字段。</summary>
        internal ITaskManager ITaskManager => Sail.ManagerFactory.Tasks;

        /// <summary>A · 经 ManagerFactory；不缓存字段。</summary>
        internal IProcessInstanceManager IProcessInstanceManager => Sail.ProcessInstances;

        private WfNodeMediatedResult _wfNodeMediatedResult;
        internal WfNodeMediatedResult WfNodeMediatedResult
        {
            get
            {
                if (_wfNodeMediatedResult == null)
                {
                    _wfNodeMediatedResult = new WfNodeMediatedResult();
                }
                return _wfNodeMediatedResult;
            }
            set
            {
                _wfNodeMediatedResult = value;
            }
        }

        private ReturnDataContext _returnDataContext;
        public ReturnDataContext ReturnDataContext
        {
            get
            {
                if (_returnDataContext == null)
                {
                    _returnDataContext = new ReturnDataContext();
                }
                return _returnDataContext;
            }
        }

        private EventServiceBase _eventService;
        #endregion

        #region 抽象方法
        /// <summary>
        /// 执行当前节点工作项
        /// </summary>
        public abstract void ExecuteWorkItem(ActivityInstanceEntity activityInstance);
        #endregion

        #region 构造函数
        protected SailClient Sail { get; }

        internal NodeMediator(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            _activityForwardContext = forwardContext;
            _kit = kit;
            LinkContext.FromActivity = forwardContext.CurrentActivity;
        }

        internal NodeMediator(BackwardContext backwardContext, SQLBuilder kit, SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            _kit = kit;
            _backwardContext = backwardContext;
            LinkContext.FromActivity = backwardContext.BackwardFromActivity;
        }

        internal NodeMediator(SQLBuilder kit, SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            _kit = kit;
        }
        #endregion

        #region 执行方法
        /// <summary>
        /// 获取事件服务
        /// </summary>
        private EventServiceBase GetEventService()
        {
            if (_eventService == null)
            {
                string fromActivityInstanceId = null;
                string fromActivityId = string.Empty;
                string fromActivityName = string.Empty;
                if (IsNotNodeMediatorStart(this) == true && ActivityForwardContext.FromActivityInstance != null)
                {
                    fromActivityInstanceId = ActivityForwardContext.FromActivityInstance.ActivityInstanceId;
                    fromActivityId = ActivityForwardContext.FromActivityInstance.ActivityId;
                    fromActivityName = ActivityForwardContext.FromActivityInstance.ActivityName;
                }

                var eventContext = new EventContext
                {
                    BizPK = ActivityForwardContext.ProcessInstance.BizPK,
                    ProcessId = ActivityForwardContext.ProcessInstance.ProcessId,
                    ProcessInstanceId = ActivityForwardContext.ProcessInstance.ProcessInstanceId,
                    ActivityId = fromActivityId,
                    ActivityName = fromActivityName
                };
                _eventService = Sail.MediatorFactory.CreateEventService(EventScopeTypeEnum.Activity, this.Kit, eventContext);
            }
            return _eventService;
        }

        /// <summary>
        /// 供派生类获取内部事件服务
        /// </summary>
        protected IEventService GetInnerEventService()
        {
            return GetEventService() as IEventService;
        }

        /// <summary>
        /// 判断是否为非开始类型节点
        /// </summary>
        private bool IsNotNodeMediatorStart(NodeMediator nodeMediator)
        {
            if (!(nodeMediator is NodeMediatorStart)
                && !(nodeMediator is NodeMediatorStartMsgCatch)
                && !(nodeMediator is NodeMediatorStartMsgThrow)
                && !(nodeMediator is NodeMediatorStartSignalCatch)
                && !(nodeMediator is NodeMediatorStartSignalThrow)
                && !(nodeMediator is NodeMediatorStartTimer)
                && !(nodeMediator is NodeMediatorStartConditional))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 执行工作项之前
        /// </summary>
        protected void OnBeforeExecuteWorkItem()
        {
            var eventService = GetEventService();
            var actionList = LinkContext.FromActivity.ActionList;
            ActionExecutor.ExecuteActionListBefore(actionList, eventService as IEventService);

            FireActivityHook(EventFireTypeEnum.OnActivityExecuting);
        }

        /// <summary>
        /// 执行工作项之后
        /// </summary>
        protected void OnAfterExecuteWorkItem()
        {
            var eventService = GetEventService();
            var actionList = ((this is NodeMediatorEnd) || (this is NodeMediatorIntermediate)) ? LinkContext.CurrentActivity.ActionList : LinkContext.FromActivity.ActionList;
            ActionExecutor.ExecuteActionListAfter(actionList, eventService as IEventService);

            FireActivityHook(EventFireTypeEnum.OnActivityExecuted);
        }

        /// <summary>子流程启动对齐主流程：Start Gate → Execute → OnProcessStarted。</summary>
        protected void ExecuteSubProcessStartupWithGate(
            IWfRuntime runtime,
            FlowCommandContext subContext,
            SQLBuilder kit)
        {
            if (runtime == null)
                throw new WfRuntimeException("Sub-process startup runtime is null.");
            if (subContext != null)
                subContext.CommandOperation = FlowOperation.Start;
            BindReferencedSubProcessCommandKeys(runtime, subContext);

            using (FlowCommandAmbient.Push(subContext ?? FlowCommandAmbient.Current))
            {
            var startActivity = runtime.ProcessModel?.GetStartActivity();
            var gateCtx = FlowCapabilityPipeline.BuildGateContext(
                Sail, kit, subContext, runtime.ProcessInstanceId, null, null, FlowOperation.Start);
            if (startActivity != null)
            {
                gateCtx.ActivityId = startActivity.ActivityId;
                gateCtx.ActivityCode = startActivity.ActivityCode;
            }

            var gateResult = WfExecutedResult.Default();
            if (!FlowCapabilityPipeline.TryGate(Sail, kit, gateCtx, gateResult))
            {
                runtime.WfExecutedResult?.ApplyGateReject(
                    HookResult.Reject(gateResult.Message, gateResult.ValidationCode, gateResult.ValidationDetails));
                throw new WfGateRejectException(gateResult);
            }

            runtime.Execute(kit);

            var started = runtime.WfExecutedResult;
            if (started == null || started.Status != WfExecutedStatus.Success)
                return;

            var pi = !string.IsNullOrWhiteSpace(started.ProcessInstanceIdStarted)
                ? started.ProcessInstanceIdStarted
                : runtime.ProcessInstanceId;
            var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                Sail, kit, subContext, pi, runtime.RunningActivityInstance, null,
                EventFireTypeEnum.OnProcessStarted, FlowOperation.Start);
            FlowCapabilityPipeline.AfterSuccess(Sail, kit, hookCtx, EventFireTypeEnum.OnProcessStarted);
            FlowCapabilityPipeline.FlushCompletedAfterVerb(
                Sail, kit, subContext, pi, runtime.RunningActivityInstance, null);
            }
        }

        /// <summary>
        /// 引用子流程定义来自库表（有 ProcessDefId），启动袋改成子件自己的 ProcessId / Version / ProcessCode。
        /// 嵌套子图没有 ProcessDefId，实例键仍是父流程，不改写。
        /// </summary>
        static void BindReferencedSubProcessCommandKeys(IWfRuntime runtime, FlowCommandContext subContext)
        {
            var def = runtime?.ProcessModel?.ProcessEntity;
            if (subContext == null || def == null)
                return;
            if (string.IsNullOrWhiteSpace(def.ProcessDefId) || string.IsNullOrWhiteSpace(def.ProcessId))
                return;
            if (string.Equals(def.ProcessId, subContext.ProcessId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(def.Version ?? "", subContext.Version ?? "", StringComparison.OrdinalIgnoreCase))
                return;

            subContext.ProcessId = def.ProcessId;
            if (!string.IsNullOrWhiteSpace(def.Version))
                subContext.Version = def.Version;
            if (!string.IsNullOrWhiteSpace(def.ProcessCode))
                subContext.ProcessCode = def.ProcessCode;
        }

        /// <summary>活动生命周期走 Gate/Hook 三轨（不再走 EventSubscriptionList）。</summary>
        protected void FireActivityHook(EventFireTypeEnum eventType, ActivityInstanceEntity activityInstance = null)
        {
            var context = ActivityForwardContext?.ActivityResource?.Context;
            var processInstance = ActivityForwardContext?.ProcessInstance;
            if (context == null || processInstance?.ProcessInstanceId == null)
                return;

            var ai = activityInstance
                ?? ActivityForwardContext.FromActivityInstance
                ?? LinkContext?.FromActivityInstance;
            var keyed = FlowCapabilityPipeline.WithActivityInstanceKeys(context, processInstance, ai);

            var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                Sail,
                Kit,
                keyed,
                processInstance.ProcessInstanceId,
                ai,
                ActivityForwardContext.TaskId,
                eventType,
                keyed.CommandOperation ?? FlowOperation.Run);
            var def = ActivityForwardContext.CurrentActivity
                ?? LinkContext?.CurrentActivity
                ?? LinkContext?.FromActivity;
            if (def != null)
            {
                hookCtx.ActivityBizStage = def.BizStage;
                hookCtx.ActivityBizState = def.BizState;
                hookCtx.ActivityBizCode = def.BizCode;
            }
            FlowCapabilityPipeline.AfterSuccess(Sail, Kit, hookCtx, eventType);
        }

        /// <summary>
        /// 执行服务节点内容
        /// </summary>
        protected void OnExecutingServiceItem()
        {
            var eventService = GetEventService();
            var serviceList = LinkContext.CurrentActivity.ServiceList;
            if (serviceList == null || serviceList.Count == 0)
                throw new WfXpdlException(
                    "Service node requires at least one service. ReasonCode=ServiceListRequired");
            ServiceExecutor.ExecuteServiceList(serviceList, this.ActivityForwardContext, eventService as IEventService);
        }

        /// <summary>
        /// 执行 AI 服务节点内容
        /// </summary>
        protected void OnExecutingAIServiceItem(ActivityInstanceEntity fromActivityInstance,
            ActivityInstanceEntity currentActivityInstance)
        {
            var eventService = GetEventService();
            var fromActivity = LinkContext.FromActivity;
            var currentActivity = LinkContext.CurrentActivity;
            AiServiceExecutor.ExecuteAIServiceList(Sail, fromActivity, fromActivityInstance, currentActivity, currentActivityInstance, ActivityForwardContext, eventService as IEventService);
        }

        /// <summary>
        /// 执行脚本节点内容
        /// </summary>
        protected void OnExecutingScriptItem()
        {
            var eventService = GetEventService();
            var scriptList = LinkContext.CurrentActivity.ScriptList;
            if (scriptList == null || scriptList.Count == 0)
                throw new WfXpdlException(
                    "Script node requires at least one script. ReasonCode=ScriptListRequired");
            ScriptExecutor.ExecuteScriptList(scriptList, eventService as IEventService);
        }
        #endregion

        #region 流程运转逻辑
        /// <summary>
        /// 遍历并执行当前节点的后续节点。
        /// 正常流转需解析 Transition；跳转、退回等直接指定目标，不可等同于正常流转解析。
        /// </summary>
        internal void ContinueForwardCurrentNode(bool isNotParsedByTransition, SQLBuilder kit)
        {
            try
            {
                var mediatorResult = new List<WfNodeMediatedResult>();
                var activityResource = ActivityForwardContext.ActivityResource;

                if (isNotParsedByTransition == true)
                {
                    var root = NextActivityComponents.CreateNextActivityComponent();
                    var nextActivityComponent = NextActivityComponents.CreateNextActivityComponent(
                        this.LinkContext.FromActivity,
                        this.LinkContext.CurrentActivity);

                    root.Add(nextActivityComponent);

                    ContinueForwardCurrentNodeRecurisivly(this.LinkContext.FromActivity,
                        this.LinkContext.FromActivityInstance,
                        root,
                        activityResource.ConditionKeyValuePair,
                        isNotParsedByTransition,
                        activityResource,
                        ref mediatorResult);
                }
                else
                {
                    var nextActivityMatchedResult = this.ActivityForwardContext.ProcessModel.GetNextActivityTreeListRuntime(
                        this.LinkContext.FromActivityInstance.ActivityId,
                        this.LinkContext.FromActivityInstance.ActivityInstanceId,
                        activityResource.ConditionKeyValuePair,
                        activityResource,
                        (a, b) => a.NextActivityPerformers.ContainsKey(b.ActivityId),
                        kit);

                    if (nextActivityMatchedResult.MatchedType != NextActivityMatchedType.Successed
                        || nextActivityMatchedResult.Root.HasChildren == false)
                    {
                        throw new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNode.warn"));
                    }
                    
                    ContinueForwardCurrentNodeRecurisivly(this.LinkContext.FromActivity,
                        this.LinkContext.FromActivityInstance,
                        nextActivityMatchedResult.Root,
                        activityResource.ConditionKeyValuePair,
                        isNotParsedByTransition,
                        activityResource,
                        ref mediatorResult);
                }

                if (mediatorResult.Count() > 0)
                {
                    this.WfNodeMediatedResult = mediatorResult[0];
                }
            }
            catch (WfGateRejectException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                throw new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNode.error", ex.Message),
                    ex.InnerException != null? ex.InnerException : ex);
            }
        }

        /// <summary>
        /// 合并上游/运行时条件键值与当前活动实例已写入的变量
        /// </summary>
        private static IDictionary<string, string> MergeActivityConditions(ActivityResource activityResource, IList<ProcessVariableEntity> currentActivityRows)
        {
            var merged = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (activityResource?.ConditionKeyValuePair != null)
            {
                foreach (var kv in activityResource.ConditionKeyValuePair)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                        merged[kv.Key] = kv.Value ?? string.Empty;
                }
            }
            if (currentActivityRows != null)
            {
                foreach (var item in currentActivityRows)
                {
                    if (!string.IsNullOrEmpty(item.Name))
                        merged[item.Name] = item.Value ?? string.Empty;
                }
            }
            return merged;
        }

        /// <summary>
        /// 自动节点重算资源后，把上一拍已经明确指定的下一跳办理人覆写回去。
        /// </summary>
        private static void OverlayExplicitNextPerformers(ActivityResource target, ActivityResource source)
        {
            if (target == null || source?.NextActivityPerformers == null || source.NextActivityPerformers.Count == 0)
                return;
            target.NextActivityPerformers ??= new Dictionary<string, PerformerList>();
            foreach (var kv in source.NextActivityPerformers)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value == null || kv.Value.Count == 0)
                    continue;
                target.NextActivityPerformers[kv.Key] = kv.Value;
            }
        }

        /// <summary>
        /// 递归执行后续节点：
        /// 1) 创建常规任务节点；
        /// 2) 创建会签（多实例）节点。
        /// </summary>
        protected void ContinueForwardCurrentNodeRecurisivly(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent root,
            IDictionary<string, string> conditionKeyValuePair,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            foreach (NextActivityComponent comp in root)
            {
                if (comp.HasChildren)
                {
                    if (XPDLHelper.IsGatewayComponentNode(comp.Activity.ActivityType) == true)
                    {
                        ContinueForwardGatewayNode(fromActivity, fromActivityInstance, comp, conditionKeyValuePair, isNotParsedForward, activityResource, ref mediatorResult);
                    }
                    else if (XPDLHelper.IsCrossOverComponentNode(comp.Activity.ActivityType) == true)
                    {
                        ContinueForwardIntermediateNode(fromActivity, fromActivityInstance, comp, conditionKeyValuePair, isNotParsedForward, activityResource, ref mediatorResult);
                    }
                    else
                    {
                        mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                            WfNodeMediatedFeedback.UnknownNodeTypeToWatch));
                        ILogManager.RecordLog(Sail, "NodeMediator.UnknownType.Exception",
                            LogEventType.Exception,
                            LogPriority.Normal,
                            null,
                            new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.unknowntype.warn",
                                comp.Activity.ActivityType.ToString()))
                            );
                    }
                }
                else
                {
                    switch (comp.Activity.ActivityType)
                    {
                        case ActivityTypeEnum.TaskNode:
                            ContinueForwardTaskNode(fromActivity, fromActivityInstance, comp, isNotParsedForward, activityResource, ref mediatorResult);
                            break;
                        case ActivityTypeEnum.AIServiceNode:
                            ContinueForwardAIServiceNode(fromActivity, fromActivityInstance, comp, isNotParsedForward, activityResource, ref mediatorResult);
                            break;
                        case ActivityTypeEnum.ServiceNode:
                            ContinueForwardServiceNode(fromActivity, fromActivityInstance, comp, isNotParsedForward, activityResource, ref mediatorResult);
                            break;
                        case ActivityTypeEnum.ScriptNode:
                            ContinueForwardScriptNode(fromActivity, fromActivityInstance, comp, conditionKeyValuePair, isNotParsedForward, activityResource, ref mediatorResult);
                            break;
                        case ActivityTypeEnum.MultiSignNode:
                            ContinueForwardMultiSignNode(fromActivity, fromActivityInstance, comp, isNotParsedForward, activityResource, ref mediatorResult);
                            break;
                        case ActivityTypeEnum.SubProcessNode:
                            ContinueForwardSubProcessNode(fromActivityInstance, comp, activityResource);
                            break;
                        case ActivityTypeEnum.EndNode:
                            ContinueForwardEndNode(fromActivity, fromActivityInstance, comp, activityResource, ref mediatorResult);
                            break;
                        default:
                            ContinueForwardUnknownLeafNode(comp, ref mediatorResult);
                            break;
                    }
                }
            }
        }

        #region ContinueForward 复合节点处理
        /// <summary>
        /// 网关节点：依据来源活动实例状态判断是否可继续
        /// </summary>
        private void ContinueForwardGatewayNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            IDictionary<string, string> conditionKeyValuePair,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            if (fromActivityInstance.ActivityState == (short)ActivityStateEnum.Completed)
            {
                // 分支/合并网关：先实例化当前节点（自动完成）
                INodeMediatorGateway gatewayNodeMediator = Sail.MediatorFactory.CreateNodeMediatorGateway(comp.Activity, this.ActivityForwardContext.ProcessModel, Kit);

                if (gatewayNodeMediator is not ICompleteGatewayAutomaticlly autoGateway) throw new InvalidCastException(nameof(ICompleteGatewayAutomaticlly));
                NodeAutoExecutedResult nodeExecutedResult = autoGateway.CompleteAutomaticlly(ActivityForwardContext.ProcessInstance,
                    comp.Transition.TransitionId,
                    fromActivity,
                    fromActivityInstance,
                    activityResource.Context,
                    Kit);

                if (nodeExecutedResult.Status == NodeAutoExecutedStatus.Successed
                    || nodeExecutedResult.Status == NodeAutoExecutedStatus.WaitingForOthersJoin)
                    if (!FissionRuntime.ReachGateway(Sail, Kit, fromActivityInstance, gatewayNodeMediator.GatewayActivityInstance,
                        comp.Activity.GatewayDetail?.DirectionType is GatewayDirectionEnum.AndJoin or GatewayDirectionEnum.OrJoin or GatewayDirectionEnum.AndJoinMI,
                        nodeExecutedResult.Status == NodeAutoExecutedStatus.Successed, activityResource.Context)) return;
                if (nodeExecutedResult.Status == NodeAutoExecutedStatus.Successed)
                {
                    // 继续遍历后续子节点
                    ContinueForwardCurrentNodeRecurisivly(gatewayNodeMediator.GatewayActivity,
                        gatewayNodeMediator.GatewayActivityInstance,
                        comp,
                        conditionKeyValuePair,
                        isNotParsedForward,
                        activityResource,
                        ref mediatorResult);
                }
                else if (nodeExecutedResult.Status == NodeAutoExecutedStatus.FallBehindOfXOrJoin
                         || nodeExecutedResult.Status == NodeAutoExecutedStatus.WaitingForOthersJoin
                         || nodeExecutedResult.Status == NodeAutoExecutedStatus.NotForcedBrancheWhenEOrJoin)
                {
                    // Ignore / 等待其它支 / EOr 非强制支：干净停下，不写 Exception Feedback
                    return;
                }
                else if (nodeExecutedResult.Status == NodeAutoExecutedStatus.EOrJoinPassTypeRequired
                         || (!string.IsNullOrEmpty(nodeExecutedResult.Message)
                             && nodeExecutedResult.Message.IndexOf(
                                 WfExceptionType.EOrJoinPassTypeRequired,
                                 StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    var msg = string.IsNullOrWhiteSpace(nodeExecutedResult.Message)
                        ? "EOrJoin requires JoinPassType Count or Forced."
                        : nodeExecutedResult.Message;
                    var missing = WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.EOrJoinPassTypeRequired);
                    missing.ReasonCode = WfExceptionType.EOrJoinPassTypeRequired;
                    missing.ExceptionType = WfExceptionType.EOrJoinPassTypeRequired;
                    missing.Message = msg;
                    mediatorResult.Add(missing);
                    throw new WfRuntimeException(msg);
                }
                else if (nodeExecutedResult.Status == NodeAutoExecutedStatus.Failed)
                {
                    // P2-N21：管道 Reject / lateArrival Reject 均为 Failed，禁止映射成 OrJoin「等待他人」
                    var raw = nodeExecutedResult.Message ?? string.Empty;
                    var isAlreadyLeft = raw.IndexOf(
                        JoinLateArrivalGate.ReasonJoinAlreadyLeft,
                        StringComparison.OrdinalIgnoreCase) >= 0;
                    var reason = TryExtractReasonCode(raw)
                                 ?? (isAlreadyLeft
                                     ? WfExceptionType.JoinAlreadyLeft
                                     : WfExceptionType.JoinRejected);
                    var feedback = isAlreadyLeft
                                   || string.Equals(reason, WfExceptionType.JoinAlreadyLeft, StringComparison.OrdinalIgnoreCase)
                        ? WfNodeMediatedFeedback.JoinLateArrivalRejected
                        : WfNodeMediatedFeedback.JoinPolicyRejected;
                    var msg = isAlreadyLeft
                        ? Sail.Messages.GetEngineMessage(
                            "nodemediator.GetNodeMediatedMessage.joinLateArrivalRejected.warn")
                        : null;
                    if (string.IsNullOrWhiteSpace(msg))
                        msg = string.IsNullOrWhiteSpace(raw) ? "Join rejected." : raw;
                    var rejected = WfNodeMediatedResult.CreateNodeMediatedResultWithException(feedback);
                    rejected.ReasonCode = reason;
                    rejected.ExceptionType = reason;
                    rejected.Message = msg;
                    mediatorResult.Add(rejected);
                    throw new WfRuntimeException(msg + " ReasonCode=" + reason);
                }
                else
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.OrJoinOneBranchHasBeenFinishedWaittingOthers));
                    ILogManager.RecordLog(Sail, "ContinueForwardCurrentNodeRecurisivlyExeception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(
                            Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.warn"))
                        );
                }
            }
            else
            {
                // 下一节点尚未创建，需给出提示
                if (IsWaitingOneOfJoin(fromActivity.GatewayDetail) == true)
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.NeedOtherGatewayBranchesToJoin));
                    ILogManager.RecordLog(Sail, "NodeMediator.ContinueForwardCurrentNodeRecurisivly.IsWaintingOneOfJoin.Exception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.waitingothers.warn"))
                        );
                }
                else
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.OtherUnknownReasonToDebug));
                    ILogManager.RecordLog(Sail, "NodeMediator.ContinueForwardCurrentNodeRecurisivly.IsWaintingOneOfJoin.OtherUnknownReason.Exception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.otherreason.warn"))
                        );
                }
            }
        }

        /// <summary>
        /// 中间事件节点：调用外部业务逻辑后继续向下流转
        /// </summary>
        private void ContinueForwardIntermediateNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            IDictionary<string, string> conditionKeyValuePair,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            INodeMediator eventNodeMediator = Sail.MediatorFactory.CreateNodeMediatorEvent(ActivityForwardContext, comp.Activity, ActivityForwardContext.ProcessModel, Kit);
            eventNodeMediator.LinkContext.FromActivity = fromActivity;
            eventNodeMediator.LinkContext.CurrentActivity = comp.Activity;

            ICreatedAutomaticlly autoCreatedEvent = (ICreatedAutomaticlly)eventNodeMediator;
            var toActivityInstance = autoCreatedEvent.CreatedAutomaticlly(comp.Activity,
                ActivityForwardContext.ProcessInstance,
                activityResource.Context,
                Kit);

            eventNodeMediator.ExecuteWorkItem(toActivityInstance);

            ICompletedAutomaticlly autoCompletedEvent = (ICompletedAutomaticlly)eventNodeMediator;
            NodeAutoExecutedResult nodeExecutedResult = autoCompletedEvent.CompleteAutomaticlly(ActivityForwardContext.ProcessInstance,
                comp.Transition.TransitionId,
                fromActivity,
                fromActivityInstance,
                comp.Activity,
                toActivityInstance,
                activityResource.Context,
                Kit);

            if (nodeExecutedResult.Status == NodeAutoExecutedStatus.Successed)
            {
                // 继续遍历后续子节点
                ContinueForwardCurrentNodeRecurisivly(eventNodeMediator.LinkContext.CurrentActivity,
                    toActivityInstance,
                    comp,
                    conditionKeyValuePair,
                    isNotParsedForward,
                    activityResource,
                    ref mediatorResult);
            }
            else if (nodeExecutedResult.Status == NodeAutoExecutedStatus.WaitingForStimulus
                     || nodeExecutedResult.Status == NodeAutoExecutedStatus.FallBehindOfXOrJoin
                     || nodeExecutedResult.Status == NodeAutoExecutedStatus.WaitingForOthersJoin)
            {
                // Timer/Msg/Signal/Conditional Catch：首跳挂起，干净停下，不递归下游
                return;
            }
            else
            {
                mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                    WfNodeMediatedFeedback.IntermediateEventFailed));
                ILogManager.RecordLog(Sail, "IntermediateNodeExecuteException",
                    LogEventType.Exception,
                    LogPriority.Normal,
                    null,
                    new WfRuntimeException(nodeExecutedResult.Status.ToString()));
            }
        }
        #endregion

        #region ContinueForward 叶子节点处理
        /// <summary>
        /// 任务节点：依据来源活动实例状态判断是否可创建任务
        /// </summary>
        private void ContinueForwardTaskNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            if (fromActivityInstance.ActivityState == (short)ActivityStateEnum.Completed)
            {
                // 创建新任务节点
                NodeMediator taskNodeMediator = new NodeMediatorTask(Kit, Sail);
                taskNodeMediator.CreateActivityTaskTransitionInstance(comp.Activity,
                    ActivityForwardContext.ProcessInstance,
                    fromActivityInstance,
                    comp.Transition.TransitionId,
                    comp.Transition.DirectionType == TransitionDirectionTypeEnum.Loop ?
                        TransitionTypeEnum.Loop : TransitionTypeEnum.Forward,
                    isNotParsedForward == true ?
                        TransitionFlyingTypeEnum.ForwardFlying : TransitionFlyingTypeEnum.NotFlying,
                    activityResource,
                    Kit);
            }
            else
            {
                // 下一任务节点尚未创建，需给出提示
                if (IsWaitingOneOfJoin(fromActivity.GatewayDetail) == true)
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.NeedOtherGatewayBranchesToJoin));
                    ILogManager.RecordLog(Sail, "NodeMediator.TaskNode.NeedOtherGatewayBranchesToJoin.Exception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.waitingothers.warn"))
                        );
                }
                else
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.OtherUnknownReasonToDebug));
                    ILogManager.RecordLog(Sail, "NodeMediator.TaskNode.NeedOtherGatewayBranchesToJoin.OtherUnkownReaseon.Exception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.otherreason.warn"))
                        );
                }
            }
        }

        /// <summary>
        /// AI 服务节点：执行后按输出变量重算后续节点并继续流转
        /// </summary>
        private void ContinueForwardAIServiceNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            NodeAutoExecutedResult aiServiceExecutedResult = null;
            INodeMediator aiServiceNodeMediator = Sail.MediatorFactory.CreateNodeMediatorEvent(ActivityForwardContext, comp.Activity, ActivityForwardContext.ProcessModel, Kit);

            ICreatedAutomaticlly autoCreatedEvent = (ICreatedAutomaticlly)aiServiceNodeMediator;
            var currentActivityInstance = autoCreatedEvent.CreatedAutomaticlly(comp.Activity,
                ActivityForwardContext.ProcessInstance,
                activityResource.Context,
                Kit);

            aiServiceNodeMediator.ExecuteWorkItem(currentActivityInstance);

            ICompletedAutomaticlly autoEvent = (ICompletedAutomaticlly)aiServiceNodeMediator;
            aiServiceExecutedResult = autoEvent.CompleteAutomaticlly(ActivityForwardContext.ProcessInstance,
                comp.Transition.TransitionId,
                fromActivity,
                fromActivityInstance,
                comp.Activity,
                currentActivityInstance,
                activityResource.Context,
                Kit);

            if (aiServiceExecutedResult.Status == NodeAutoExecutedStatus.Successed)
            {
                var outputVariableNameList = ActivityForwardContext.ProcessModel.GetActivityOutputVarialbeNameList(comp.Activity);

                var pvm = Sail.ManagerFactory.ProcessVariables;
                var currentActivityVariableList = pvm.GetVariableListByActivity(Kit, ActivityForwardContext.ProcessInstance.ProcessInstanceId, currentActivityInstance.ActivityInstanceId,
                    outputVariableNameList);

                var newConditionKeyValuePair = MergeActivityConditions(activityResource, currentActivityVariableList);

                var processModelBPMNCore = new ProcessModelBPMNCore();
                var aiServiceNextMatchedResult = processModelBPMNCore.GetNextActivityTreeListCore(
                    Sail, ActivityForwardContext.ProcessModel, comp.Activity.ActivityId,
                    currentActivityInstance.ActivityInstanceId, newConditionKeyValuePair, Kit,
                    context: activityResource?.Context);

                if (aiServiceNextMatchedResult.MatchedType != NextActivityMatchedType.Successed
                    || aiServiceNextMatchedResult.Root == null
                    || aiServiceNextMatchedResult.Root.HasChildren == false)
                {
                    throw new WfRuntimeException(
                        "RuleTask/ServiceTask/AI output variables did not match any outgoing transition conditions.");
                }

                var newActivityResource = Sail.RuntimeFactory.CreateActivityResource(ActivityForwardContext.ProcessModel,
                    aiServiceNextMatchedResult.Root,
                    activityResource.Context,
                    newConditionKeyValuePair);

                OverlayExplicitNextPerformers(newActivityResource, activityResource);

                ContinueForwardCurrentNodeRecurisivly(aiServiceNodeMediator.LinkContext.CurrentActivity,
                    currentActivityInstance,
                    aiServiceNextMatchedResult.Root,
                    newConditionKeyValuePair,
                    isNotParsedForward,
                    newActivityResource,
                    ref mediatorResult);
            }
            else
            {
                mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                    WfNodeMediatedFeedback.IntermediateEventFailed));
                ILogManager.RecordLog(Sail, "AIServiceNodeExecuteException",
                    LogEventType.Exception,
                    LogPriority.Normal,
                    null,
                    new WfRuntimeException(aiServiceExecutedResult.Status.ToString()));
            }
        }

        /// <summary>
        /// 服务节点：调用外部业务逻辑后继续向下流转
        /// </summary>
        private void ContinueForwardServiceNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            NodeAutoExecutedResult serviceExecutedResult = null;
            INodeMediator serviceNodeMediator = Sail.MediatorFactory.CreateNodeMediatorEvent(ActivityForwardContext, comp.Activity, ActivityForwardContext.ProcessModel, Kit);

            ICreatedAutomaticlly autoCreatedEvent = (ICreatedAutomaticlly)serviceNodeMediator;
            var currentActivityInstance = autoCreatedEvent.CreatedAutomaticlly(comp.Activity,
                ActivityForwardContext.ProcessInstance,
                activityResource.Context,
                Kit);

            serviceNodeMediator.ExecuteWorkItem(currentActivityInstance);

            ICompletedAutomaticlly autoEvent = (ICompletedAutomaticlly)serviceNodeMediator;
            serviceExecutedResult = autoEvent.CompleteAutomaticlly(ActivityForwardContext.ProcessInstance,
                comp.Transition.TransitionId,
                fromActivity,
                fromActivityInstance,
                comp.Activity,
                currentActivityInstance,
                activityResource.Context,
                Kit);

            if (serviceExecutedResult.Status == NodeAutoExecutedStatus.Successed)
            {
                var outputVariableNameList = ActivityForwardContext.ProcessModel.GetActivityOutputVarialbeNameList(comp.Activity);

                var pvm = Sail.ManagerFactory.ProcessVariables;
                var currentActivityVariableList = pvm.GetVariableListByActivity(Kit, ActivityForwardContext.ProcessInstance.ProcessInstanceId, currentActivityInstance.ActivityInstanceId,
                    outputVariableNameList);
                var newConditionKeyValuePair = MergeActivityConditions(activityResource, currentActivityVariableList);

                var processModelBPMNCore = new ProcessModelBPMNCore();
                var serviceNextMatchedResult = processModelBPMNCore.GetNextActivityTreeListCore(
                    Sail, ActivityForwardContext.ProcessModel, comp.Activity.ActivityId,
                    currentActivityInstance.ActivityInstanceId, newConditionKeyValuePair, Kit,
                    context: activityResource?.Context);

                if (serviceNextMatchedResult.MatchedType != NextActivityMatchedType.Successed
                    || serviceNextMatchedResult.Root == null
                    || serviceNextMatchedResult.Root.HasChildren == false)
                {
                    throw new WfRuntimeException(
                        "RuleTask/ServiceTask output variables did not match any outgoing transition conditions.");
                }

                var newActivityResource = Sail.RuntimeFactory.CreateActivityResource(ActivityForwardContext.ProcessModel,
                    serviceNextMatchedResult.Root,
                    activityResource.Context,
                    newConditionKeyValuePair);

                // 发起时 Pick 的下一跳办理人须带到服务节点之后，勿回落成发起人
                OverlayExplicitNextPerformers(newActivityResource, activityResource);

                // 继续遍历后续子节点
                ContinueForwardCurrentNodeRecurisivly(serviceNodeMediator.LinkContext.CurrentActivity,
                    currentActivityInstance,
                    serviceNextMatchedResult.Root,
                    newConditionKeyValuePair,
                    isNotParsedForward,
                    newActivityResource,
                    ref mediatorResult);
            }
            else
            {
                mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                    WfNodeMediatedFeedback.IntermediateEventFailed));
                ILogManager.RecordLog(Sail, "ServiceNodeExecuteException",
                    LogEventType.Exception,
                    LogPriority.Normal,
                    null,
                    new WfRuntimeException(serviceExecutedResult.Status.ToString()));
            }
        }

        /// <summary>
        /// 脚本节点：执行脚本后继续向下流转
        /// </summary>
        private void ContinueForwardScriptNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            IDictionary<string, string> conditionKeyValuePair,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            NodeAutoExecutedResult scriptExecutedResult = null;
            INodeMediator scriptNodeMediator = Sail.MediatorFactory.CreateNodeMediatorEvent(ActivityForwardContext, comp.Activity, ActivityForwardContext.ProcessModel, Kit);

            ICreatedAutomaticlly autoCreatedEvent = (ICreatedAutomaticlly)scriptNodeMediator;
            var toActivityInstance = autoCreatedEvent.CreatedAutomaticlly(comp.Activity,
                ActivityForwardContext.ProcessInstance,
                activityResource.Context,
                Kit);

            scriptNodeMediator.ExecuteWorkItem(toActivityInstance);

            ICompletedAutomaticlly autoEvent = (ICompletedAutomaticlly)scriptNodeMediator;
            scriptExecutedResult = autoEvent.CompleteAutomaticlly(ActivityForwardContext.ProcessInstance,
                comp.Transition.TransitionId,
                fromActivity,
                fromActivityInstance,
                comp.Activity,
                toActivityInstance,
                activityResource.Context,
                Kit);
            if (scriptExecutedResult.Status == NodeAutoExecutedStatus.Successed)
            {
                var outputVariableNameList = ActivityForwardContext.ProcessModel.GetActivityOutputVarialbeNameList(comp.Activity);

                var pvm = Sail.ManagerFactory.ProcessVariables;
                var currentActivityVariableList = pvm.GetVariableListByActivity(Kit, ActivityForwardContext.ProcessInstance.ProcessInstanceId, toActivityInstance.ActivityInstanceId,
                    outputVariableNameList);
                var newConditionKeyValuePair = MergeActivityConditions(activityResource, currentActivityVariableList);

                var processModelBPMNCore = new ProcessModelBPMNCore();
                var scriptNextMatchedResult = processModelBPMNCore.GetNextActivityTreeListCore(
                    Sail, ActivityForwardContext.ProcessModel, comp.Activity.ActivityId,
                    toActivityInstance.ActivityInstanceId, newConditionKeyValuePair, Kit,
                    context: activityResource?.Context);

                if (scriptNextMatchedResult.MatchedType != NextActivityMatchedType.Successed
                    || scriptNextMatchedResult.Root == null
                    || scriptNextMatchedResult.Root.HasChildren == false)
                {
                    throw new WfRuntimeException(
                        "ScriptTask output variables did not match any outgoing transition conditions.");
                }

                var newActivityResource = Sail.RuntimeFactory.CreateActivityResource(ActivityForwardContext.ProcessModel,
                    scriptNextMatchedResult.Root,
                    activityResource.Context,
                    newConditionKeyValuePair);

                OverlayExplicitNextPerformers(newActivityResource, activityResource);

                ContinueForwardCurrentNodeRecurisivly(scriptNodeMediator.LinkContext.CurrentActivity,
                    toActivityInstance,
                    scriptNextMatchedResult.Root,
                    newConditionKeyValuePair,
                    isNotParsedForward,
                    newActivityResource,
                    ref mediatorResult);
            }
            else
            {
                mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(WfNodeMediatedFeedback.IntermediateEventFailed));
                ILogManager.RecordLog(Sail, "ScriptNodeExecuteException",
                    LogEventType.Exception,
                    LogPriority.Normal,
                    null,
                    new WfRuntimeException(scriptExecutedResult.Status.ToString()));
            }
        }

        /// <summary>
        /// 会签节点：依据来源活动实例状态创建多实例
        /// </summary>
        private void ContinueForwardMultiSignNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            Boolean isNotParsedForward,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            if (fromActivityInstance.ActivityState == (short)ActivityStateEnum.Completed)
            {
                NodeMediator mediatorMICreator = new NodeMediatorMultiSignCreator(Kit, Sail);
                mediatorMICreator.CreateActivityTaskTransitionInstance(comp.Activity,
                    ActivityForwardContext.ProcessInstance,
                    fromActivityInstance,
                    comp.Transition.TransitionId,
                    comp.Transition.DirectionType == TransitionDirectionTypeEnum.Loop ?
                        TransitionTypeEnum.Loop : TransitionTypeEnum.Forward,
                    isNotParsedForward == true ?
                        TransitionFlyingTypeEnum.ForwardFlying : TransitionFlyingTypeEnum.NotFlying,
                    activityResource,
                    Kit);
            }
            else
            {
                // 下一会签节点尚未创建，需给出提示
                if (IsWaitingOneOfJoin(fromActivity.GatewayDetail) == true)
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.NeedOtherGatewayBranchesToJoin));
                    ILogManager.RecordLog(Sail, "ContinueForwardCurrentNodeRecurisivlyExeception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.waitingothers.warn"))
                        );
                }
                else
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.OtherUnknownReasonToDebug));
                    ILogManager.RecordLog(Sail, "ContinueForwardCurrentNodeRecurisivlyExeception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.otherreason.warn"))
                        );
                }
            }
        }

        /// <summary>
        /// 子流程节点：源实例完成后创建子流程任务转移
        /// </summary>
        private void ContinueForwardSubProcessNode(ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            ActivityResource activityResource)
        {
            if (fromActivityInstance.ActivityState == (short)ActivityStateEnum.Completed)
            {
                var subNodeMediator = Sail.MediatorFactory.CreateNodeMediatorSubProcess(comp.Activity, this.Kit);
                subNodeMediator.CreateActivityTaskTransitionInstance(comp.Activity,
                    ActivityForwardContext.ProcessInstance,
                    fromActivityInstance,
                    comp.Transition.TransitionId,
                    comp.Transition.DirectionType == TransitionDirectionTypeEnum.Loop ?
                        TransitionTypeEnum.Loop : TransitionTypeEnum.Forward,
                    TransitionFlyingTypeEnum.NotFlying,
                    activityResource,
                    Kit);
            }
        }

        /// <summary>
        /// 结束节点：完结流程
        /// </summary>
        private void ContinueForwardEndNode(Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            NextActivityComponent comp,
            ActivityResource activityResource,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            if (fromActivityInstance.ActivityState == (short)ActivityStateEnum.Completed)
            {
                var endMediator = Sail.MediatorFactory.CreateNodeMediatorEnd(ActivityForwardContext, comp.Activity, Kit);
                endMediator.LinkContext.CurrentActivity = comp.Activity;

                // 创建结束节点实例与转移数据
                endMediator.CreateActivityTaskTransitionInstance(comp.Activity, ActivityForwardContext.ProcessInstance,
                    fromActivityInstance, comp.Transition.TransitionId, TransitionTypeEnum.Forward,
                    TransitionFlyingTypeEnum.NotFlying,
                    activityResource,
                    Kit);

                // 执行结束节点
                endMediator.ExecuteWorkItem(null);
            }
            else
            {
                // 结束节点尚未创建，需给出提示
                if (IsWaitingOneOfJoin(fromActivity.GatewayDetail) == true)
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.NeedOtherGatewayBranchesToJoin));
                    ILogManager.RecordLog(Sail, "NodeMediator.EndNode.NeedOtherGatewayBranchesToJoin.Exception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.waitingothers.warn"))
                        );
                }
                else
                {
                    mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                        WfNodeMediatedFeedback.OtherUnknownReasonToDebug));
                    ILogManager.RecordLog(Sail, "NodeMediator.EndNode.NeedOtherGatewayBranchesToJoin.OtherUnkownReaseon.Exception",
                        LogEventType.Exception,
                        LogPriority.Normal,
                        null,
                        new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.otherreason.warn"))
                        );
                }
            }
        }

        /// <summary>
        /// 未知叶子节点类型
        /// </summary>
        private void ContinueForwardUnknownLeafNode(NextActivityComponent comp,
            ref List<WfNodeMediatedResult> mediatorResult)
        {
            mediatorResult.Add(WfNodeMediatedResult.CreateNodeMediatedResultWithException(
                WfNodeMediatedFeedback.UnknownNodeTypeToWatch));
            ILogManager.RecordLog(Sail, "NodeMediator.UnkonwNodeType.Exception",
                LogEventType.Exception,
                LogPriority.Normal,
                null,
                new WfRuntimeException(Sail.Messages.GetEngineMessage("nodemediator.ContinueForwardCurrentNodeRecurisivly.unknowntype.warn",
                    comp.Activity.ActivityType.ToString()))
                );
        }
        #endregion

        /// <summary>
        /// 判断是否处于合并网关等待场景（OrJoin / XOrJoin / AndJoin / AndJoinMI / EOrJoin）
        /// </summary>
        private Boolean IsWaitingOneOfJoin(GatewayDetail gatewayDetail)
        {
            Boolean isWaiting = false;
            if (gatewayDetail != null)
            {
                var directionEnum = gatewayDetail.DirectionType;
                if (directionEnum == GatewayDirectionEnum.OrJoin
                    || directionEnum == GatewayDirectionEnum.XOrJoin
                    || directionEnum == GatewayDirectionEnum.AndJoin
                    || directionEnum == GatewayDirectionEnum.AndJoinMI
                    || directionEnum == GatewayDirectionEnum.EOrJoin)
                {
                    isWaiting = true;
                }
            }
            return isWaiting;
        }

        /// <summary>
        /// 创建活动、任务与转移实例（派生类按节点类型重写）
        /// </summary>
        public virtual void CreateActivityTaskTransitionInstance(Activity toActivity,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            String transitionId,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            ActivityResource activityResource,
            SQLBuilder kit)
        { }

        /// <summary>
        /// 创建任务（虚方法）：
        /// 1. 自动执行的工作项通常无需重写；
        /// 2. 人工待办需重写以写入待办任务数据。
        /// </summary>
        internal virtual void CreateNewTask(ActivityInstanceEntity toActivityInstance,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            // R10：自动审批锚点已入队 → 不插人工待办；回写 AI Id 供 Job 精确认领
            if (activityResource.AutoApprovePending)
            {
                BindAutoApproveAnchorActivityInstance(kit, toActivityInstance);
                return;
            }

            if (activityResource.NextActivityPerformers == null)
            {
                throw new WorkflowException(Sail.Messages.GetEngineMessage("nodemediator.createnewtask.warn"));
            }

            PerformerList performers = null;
            if (activityResource.NextActivityAllRolePerformers != null
                && activityResource.NextActivityAllRolePerformers.TryGetValue(
                    toActivityInstance.ActivityId, out var all)
                && all != null
                && all.Count > 0)
                performers = all;
            else if (activityResource.NextActivityPerformers.TryGetValue(
                         toActivityInstance.ActivityId, out var host)
                     && host != null)
                performers = host;

            if (performers == null || performers.Count == 0)
            {
                throw new WorkflowException(Sail.Messages.GetEngineMessage("nodemediator.createnewtask.warn"));
            }

            ITaskManager.Insert(kit, toActivityInstance, performers, activityResource.Context);
        }

        /// <summary>组装主办+可选协办/知会 Spec；无 Specs 时回落旧三字段为主办一条。</summary>
        static IList<AssigneeResolveSpec> BuildAssigneeResolveSpecs(Activity activityDef)
        {
            if (activityDef?.AssigneeResolveSpecs != null && activityDef.AssigneeResolveSpecs.Count > 0)
                return activityDef.AssigneeResolveSpecs;

            var list = new List<AssigneeResolveSpec>();
            if (activityDef == null)
                return list;

            if (!string.IsNullOrWhiteSpace(activityDef.AssigneeSelectModel)
                || !string.IsNullOrWhiteSpace(activityDef.AssigneeResolveType))
            {
                list.Add(new AssigneeResolveSpec
                {
                    Role = (int)AssigneeRoleEnum.Host,
                    Type = activityDef.AssigneeResolveType,
                    SelectModel = activityDef.AssigneeSelectModel,
                    Params = activityDef.AssigneeResolveParams
                });
            }

            return list;
        }

        /// <summary>
        /// 建待办读目标活动定义。续转创建器常无 ForwardContext；有上下文时 CurrentActivity 仍是来源节点。
        /// </summary>
        Activity ResolveTargetActivityDef(
            ActivityInstanceEntity toActivityInstance,
            ActivityResource activityResource)
        {
            var activityId = toActivityInstance?.ActivityId;
            if (string.IsNullOrEmpty(activityId))
                return null;

            var model = ActivityForwardContext?.ProcessModel;
            if (model == null && Sail != null)
            {
                var processId = toActivityInstance.ProcessId
                    ?? activityResource?.Context?.ProcessId
                    ?? BackwardContext?.ProcessInstance?.ProcessId;
                var version = activityResource?.Context?.Version
                    ?? BackwardContext?.ProcessInstance?.Version;
                if (!string.IsNullOrWhiteSpace(processId) && !string.IsNullOrWhiteSpace(version))
                {
                    model = Kit != null
                        ? Sail.ProcessModelFactory.CreateByProcess(Kit, processId, version)
                        : Sail.ProcessModelFactory.CreateByProcess(processId, version);
                }
            }

            var activityDef = model?.GetActivity(activityId);
            if (activityDef != null)
                return activityDef;

            var current = ActivityForwardContext?.CurrentActivity;
            if (current != null
                && string.Equals(current.ActivityId, activityId, StringComparison.OrdinalIgnoreCase))
                return current;

            var backwardTo = BackwardContext?.BackwardToTaskActivity;
            if (backwardTo != null
                && string.Equals(backwardTo.ActivityId, activityId, StringComparison.OrdinalIgnoreCase))
                return backwardTo;

            return null;
        }

        /// <summary>
        /// 创建活动实例对象
        /// </summary>
        protected ActivityInstanceEntity CreateActivityInstanceObject(Activity activity,
            ProcessInstanceEntity processInstance,
            FlowCommandContext context)
        {
            ActivityInstanceEntity entity = IActivityInstanceManager.CreateActivityInstanceObject(processInstance.BizChannel,
                processInstance.BizPK,
                processInstance.BizCode,
                processInstance.ProcessId,
                processInstance.ProcessInstanceId,
                activity,
                context);

            return entity;
        }

        /// <summary>
        /// 插入活动实例
        /// </summary>
        protected virtual string InsertActivityInstance(ActivityInstanceEntity activityInstance,
            SQLBuilder kit)
        {
            var context = ActivityForwardContext?.ActivityResource?.Context
                ?? FlowCommandAmbient.Current;
            return IActivityInstanceManager.Insert(kit, activityInstance, context);
        }

        /// <summary>
        /// 完成活动实例
        /// </summary>
        protected virtual void CompleteActivityInstance(string ActivityInstanceId,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            var ai = IActivityInstanceManager.GetById(kit, ActivityInstanceId);
            if (ai != null)
            {
                // 抢办/或签旁人：关剩余办理人（同链 ProxyTaken，否则 RaceTaken）
                ITaskManager.CloseOpenApproverTasksOnActivity(
                    kit, ai, context,
                    preferredEndType: TaskEndTypes.RaceTaken,
                    completedSignId: context?.UserId);
                var roleLeaveAct = ActivityForwardContext?.ProcessModel?.GetActivity(ai.ActivityId);
                var roleLeave = RoleLeavePolicy.Resolve(
                    roleLeaveAct?.RoleLeaveAssist,
                    roleLeaveAct?.RoleLeaveInform);
                ITaskManager.CancelOpenParticipantsOnActivity(kit, ai, context, roleLeave);
                // 淹没未完成加签子树（席位级 SignForward 容器及后代）
                IActivityInstanceManager.CancelSignForwardSubtreeUnder(kit, ai.ActivityInstanceId, context);
            }
            IActivityInstanceManager.Complete(kit, ActivityInstanceId, context);
        }

        /// <summary>
        /// 创建会签主节点及下属多实例子节点
        /// </summary>
        internal void CreateMultipleInstance(Activity toActivity,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            String transitionId,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            var toActivityInstance = CreateActivityInstanceObject(toActivity,
                processInstance, activityResource.Context);

            // 经 Assignee 管道定范围（补齐原先未走 Generate 的缺口）
            toActivityInstance = GenerateActivitySignInfo(toActivityInstance, activityResource);

            // R10：会签须有子办理人；零 Performer 自动过不适用 SignTogether
            if (activityResource.AutoApprovePending)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.AssigneeAutoApproveNotForMultiSign,
                    "SignTogether multi-sign cannot auto-approve with zero performers. "
                    + "Configure real assignees or NodePolicy empty=3/4. ReasonCode="
                    + AssigneeReasonCodes.AssigneeAutoApproveNotForMultiSign);
            }

            activityResource.NextActivityPerformers ??= new Dictionary<string, PerformerList>();
            if (!activityResource.NextActivityPerformers.TryGetValue(toActivity.ActivityId, out var plist)
                || plist == null
                || plist.Count == 0)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.AssigneeEmpty,
                    "SignTogether requires at least one performer for activity '"
                    + toActivity.ActivityId
                    + "'. ReasonCode="
                    + AssigneeReasonCodes.AssigneeEmpty);
            }

            toActivityInstance.FissionCohortId = fromActivityInstance?.FissionCohortId;
            toActivityInstance.ActivityState = (short)ActivityStateEnum.Suspended;
            toActivityInstance.ComplexType = (short)ComplexTypeEnum.SignTogether;

            toActivityInstance.MergeType = (short)toActivity.MultiSignDetail.MergeType;

            toActivityInstance.SignIds = PerformerBuilder.GenerateActivitySignIds(plist);
            toActivityInstance.SignNames = PerformerBuilder.GenerateActivitySignNames(plist);

            IActivityInstanceManager.Insert(kit, toActivityInstance);
            FissionRuntime.BindGatewayExit(Sail, kit, toActivityInstance);
            InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                activityResource.Context,
                kit);
            // 会签子节点：仅「根席」（无 ProxySignId）建子 AI；
            // 委托代批代理人（有 ProxySignId）只在原人子 AI 上追加 Task（扁平多 Task）。
            var roots = new List<Performer>();
            var proxies = new List<Performer>();
            foreach (var p in plist)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                if (string.IsNullOrWhiteSpace(p.ProxySignId))
                    roots.Add(p);
                else
                    proxies.Add(p);
            }
            if (roots.Count == 0)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.AssigneeEmpty,
                    "SignTogether requires at least one root performer (without ProxySignId).");
            }

            ActivityInstanceEntity entity = new ActivityInstanceEntity();
            for (short i = 0; i < roots.Count; i++)
            {
                var root = roots[i];
                entity = IActivityInstanceManager.CreateActivityInstanceObject(toActivityInstance);
                entity.SignIds = root.UserId;
                entity.SignNames = root.UserName;
                entity.GroupId = root.GroupId;
                entity.GroupName = root.GroupName;
                entity.GroupRole = root.GroupRole;
                entity.UnitId = root.UnitId;
                entity.UnitCode = root.UnitCode;
                entity.UnitName = root.UnitName;
                entity.Weight = root.Weight > 0 ? root.Weight : 1m;
                entity.ProxySignId = null;
                entity.MainActInstanceId = toActivityInstance.ActivityInstanceId;
                entity.FissionCohortId = toActivityInstance.FissionCohortId;

                if (toActivityInstance.MergeType == (short)MergeTypeEnum.Sequence)
                    entity.CompleteOrder = (short)(i + 1);
                else if (toActivityInstance.MergeType == (short)MergeTypeEnum.Parallel)
                    entity.CompleteOrder = -1;

                if ((i > 0) && (toActivity.MultiSignDetail.MergeType == MergeTypeEnum.Sequence))
                    entity.ActivityState = (short)ActivityStateEnum.Suspended;

                entity.ActivityInstanceId = IActivityInstanceManager.Insert(kit, entity);
                ITaskManager.Insert(kit, entity, root, activityResource.Context);

                foreach (var proxy in proxies)
                {
                    if (!string.Equals(proxy.ProxySignId, root.UserId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    ITaskManager.Insert(kit, entity, proxy, activityResource.Context);
                }
            }
        }

        /// <summary>
        /// 活动生命周期 Hook（创建 / Ready 等）。Host 可据此写待办激活与应完成时间。
        /// </summary>
        protected void FireActivityLifecycle(
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            EventFireTypeEnum eventType)
        {
            if (context == null || processInstance?.ProcessInstanceId == null || activityInstance == null)
                return;

            var keyed = FlowCapabilityPipeline.WithActivityInstanceKeys(context, processInstance, activityInstance);
            var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                Sail,
                kit,
                keyed,
                processInstance.ProcessInstanceId,
                activityInstance,
                null,
                eventType,
                keyed.CommandOperation ?? FlowOperation.Run);
            FlowCapabilityPipeline.AfterSuccess(Sail, kit, hookCtx, eventType);
        }

        /// <summary>串行会签：子活动 Suspended→Ready 后点火。</summary>
        protected void FireActivityReady(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context)
        {
            if (context == null || activityInstance?.ProcessInstanceId == null)
                return;

            var processInstance = IProcessInstanceManager.GetById(kit, activityInstance.ProcessInstanceId);
            FireActivityLifecycle(kit, processInstance, activityInstance, context, EventFireTypeEnum.OnActivityReady);
        }

        /// <summary>
        /// 创建退回目标活动实例对象
        /// </summary>
        protected ActivityInstanceEntity CreateBackwardToActivityInstanceObject(ProcessInstanceEntity processInstance,
            BackwardTypeEnum backwardType,
            string backSrcActivityInstanceId,
            string backOrgActivityInstanceId,
            FlowCommandContext context)
        {
            ActivityInstanceEntity entity = IActivityInstanceManager.CreateBackwardActivityInstanceObject(
                processInstance.BizChannel,
                processInstance.BizPK,
                processInstance.BizCode,
                processInstance.ProcessInstanceId,
                processInstance.ProcessId,
                this.BackwardContext.BackwardToTaskActivity,
                backwardType,
                backSrcActivityInstanceId,
                backOrgActivityInstanceId,
                context);

            return entity;
        }

        /// <summary>
        /// 插入转移实例
        /// </summary>
        internal virtual string InsertTransitionInstance(ProcessInstanceEntity processInstance,
            String transitionId,
            ActivityInstanceEntity fromActivityInstance,
            ActivityInstanceEntity toActivityInstance,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            var tim = Sail.ManagerFactory.Transitions;
            var transitionInstanceObject = tim.CreateTransitionInstanceObject(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                context,
                (byte)ConditionParseResultEnum.Passed);
            var newId = tim.Insert(kit, transitionInstanceObject);

            return newId;
        }

        /// <summary>
        /// 解析并写入目标活动的办理人信息（经 Assignee 管道）。
        /// 按 Activity.AssigneeResolveSpecs 平行解析：父=主办；可选 assist/inform 子节点。
        /// </summary>
        protected ActivityInstanceEntity GenerateActivitySignInfo(ActivityInstanceEntity toActivityInstance,
            ActivityResource activityResource)
        {
            // R2/R4：已挂管道时只走 Assignee，禁止回落 Definition/Specific/Single
            var pipeline = Sail.AssigneePipeline;
            var activityDef = ResolveTargetActivityDef(toActivityInstance, activityResource);
            var hasExplicitResolve = !string.IsNullOrWhiteSpace(activityDef?.AssigneeSelectModel)
                || !string.IsNullOrWhiteSpace(activityDef?.AssigneeResolveType)
                || (activityDef?.AssigneeResolveSpecs != null && activityDef.AssigneeResolveSpecs.Count > 0);

            if (pipeline != null)
            {
                var specs = BuildAssigneeResolveSpecs(activityDef);
                // 无显式 Spec：回落单次 Host 管道（含 Legacy 推断）
                if (specs.Count == 0)
                {
                    var invoke = new AssigneeInvokeRequest
                    {
                        ProcessId = toActivityInstance.ProcessId
                            ?? activityResource.Context?.ProcessId,
                        Version = activityResource.Context?.Version,
                        ProcessInstanceId = toActivityInstance.ProcessInstanceId,
                        ActivityId = toActivityInstance.ActivityId,
                        ActivityCode = toActivityInstance.ActivityCode,
                        Context = activityResource.Context,
                        NextActivityPerformers = activityResource.NextActivityPerformers,
                        NextActivityRolePerformers = activityResource.NextActivityRolePerformers,
                        TargetRole = (int)AssigneeRoleEnum.Host,
                        Kit = Kit,
                        AllowSameAsStarterPolicy = activityResource.AllowSameAsStarterPolicy
                    };
                    var handled = pipeline.TryResolveForTaskCreate(invoke, out var resolved);
                    activityResource.NextActivityPerformers ??= new Dictionary<string, PerformerList>();
                    activityResource.NextActivityAllRolePerformers ??= new Dictionary<string, PerformerList>();
                    if (handled && resolved != null && resolved.Count > 0)
                    {
                        foreach (var p in resolved)
                            if (p != null)
                                p.AssigneeRole = (int)AssigneeRoleEnum.Host;
                        activityResource.NextActivityPerformers[toActivityInstance.ActivityId] = resolved;
                        activityResource.NextActivityAllRolePerformers[toActivityInstance.ActivityId] = resolved;
                        toActivityInstance.SignIds = PerformerBuilder.GenerateActivitySignIds(resolved);
                        toActivityInstance.SignNames = PerformerBuilder.GenerateActivitySignNames(resolved);
                        activityResource.AutoApprovePending = false;
                        return toActivityInstance;
                    }
                    if (handled && invoke.ResultAutoApprovePending)
                    {
                        activityResource.NextActivityPerformers[toActivityInstance.ActivityId] =
                            resolved ?? new PerformerList();
                        activityResource.NextActivityAllRolePerformers[toActivityInstance.ActivityId] =
                            resolved ?? new PerformerList();
                        toActivityInstance.SignIds = null;
                        toActivityInstance.SignNames = null;
                        activityResource.AutoApprovePending = true;
                        return toActivityInstance;
                    }
                    var reason0 = hasExplicitResolve
                        ? AssigneeReasonCodes.AssigneeEmpty
                        : AssigneeReasonCodes.AssigneeConfigMissing;
                    throw new WfAssigneeException(
                        reason0,
                        "Assignee resolve failed for activity '"
                        + toActivityInstance.ActivityId
                        + "'. ReasonCode=" + reason0);
                }

                var hostList = new PerformerList();
                var allList = new PerformerList();
                var autoApprove = false;
                var hostHandled = false;

                foreach (var spec in specs)
                {
                    if (spec == null)
                        continue;

                    var isHost = AssigneeRoleHelper.IsHost(spec.Role);

                    var invoke = new AssigneeInvokeRequest
                    {
                        ProcessId = toActivityInstance.ProcessId
                            ?? activityResource.Context?.ProcessId,
                        Version = activityResource.Context?.Version,
                        ProcessInstanceId = toActivityInstance.ProcessInstanceId,
                        ActivityId = toActivityInstance.ActivityId,
                        ActivityCode = toActivityInstance.ActivityCode,
                        Context = activityResource.Context,
                        NextActivityPerformers = activityResource.NextActivityPerformers,
                        NextActivityRolePerformers = activityResource.NextActivityRolePerformers,
                        TargetRole = spec.Role,
                        Kit = Kit,
                        AllowSameAsStarterPolicy = activityResource.AllowSameAsStarterPolicy
                    };

                    // P2-N18：Spec/Resolver 异常一律上抛；仅 empty（!handled / 空列表）可跳过非主办
                    var handled = pipeline.TryResolveBySpec(
                        spec.Type,
                        spec.SelectModel,
                        spec.Params,
                        invoke,
                        out var resolved);

                    if (isHost)
                        hostHandled = handled;

                    if (handled && invoke.ResultAutoApprovePending && isHost)
                    {
                        autoApprove = true;
                        continue;
                    }

                    if (!handled || resolved == null || resolved.Count == 0)
                    {
                        if (isHost)
                            continue;
                        continue; // 非主办空 → 跳过
                    }

                    foreach (var p in resolved)
                    {
                        if (p == null)
                            continue;
                        p.AssigneeRole = spec.Role;
                        allList.Add(p);
                        if (isHost)
                            hostList.Add(p);
                    }
                }

                activityResource.NextActivityPerformers ??= new Dictionary<string, PerformerList>();
                activityResource.NextActivityAllRolePerformers ??= new Dictionary<string, PerformerList>();

                if (hostList.Count > 0)
                {
                    activityResource.NextActivityPerformers[toActivityInstance.ActivityId] = hostList;
                    activityResource.NextActivityAllRolePerformers[toActivityInstance.ActivityId] = allList;
                    toActivityInstance.SignIds = PerformerBuilder.GenerateActivitySignIds(hostList);
                    toActivityInstance.SignNames = PerformerBuilder.GenerateActivitySignNames(hostList);
                    activityResource.AutoApprovePending = false;
                    return toActivityInstance;
                }

                // R10：仅锚点、零 Performer — 建活动不建待办，Job 走 RunProcessAuto
                if (hostHandled && autoApprove)
                {
                    activityResource.NextActivityPerformers[toActivityInstance.ActivityId] =
                        new PerformerList();
                    activityResource.NextActivityAllRolePerformers[toActivityInstance.ActivityId] =
                        allList;
                    toActivityInstance.SignIds = null;
                    toActivityInstance.SignNames = null;
                    activityResource.AutoApprovePending = true;
                    return toActivityInstance;
                }

                var reason = hasExplicitResolve
                    ? AssigneeReasonCodes.AssigneeEmpty
                    : AssigneeReasonCodes.AssigneeConfigMissing;
                var typeHint = hasExplicitResolve
                    ? (activityDef?.AssigneeResolveType ?? "(host)")
                    : "(missing)";
                throw new WfAssigneeException(
                    reason,
                    "Assignee resolve failed for activity '"
                    + toActivityInstance.ActivityId
                    + "' Type='"
                    + typeHint
                    + "'. Configure Resolve ConfigPair in designer (R6) or supply performers. ReasonCode="
                    + reason);
            }

            // R2：未挂管道不再回落 Specific/Definition/Single；须 UseAssignees / UseBizAssignees
            _ = Sail.GetAssigneePipelineRequired();
            return toActivityInstance;

            // 旧双轨（已废弃，保留注释备查）：
            // {
            //     toActivityInstance.SignIds = PerformerBuilder.GenerateActivitySignIds(
            //         activityResource.NextActivityPerformers[toActivityInstance.ActivityId]);
            //     toActivityInstance.SignNames = PerformerBuilder.GenerateActivitySignNames(
            //         activityResource.NextActivityPerformers[toActivityInstance.ActivityId]);
            // }
            // else if (activityResource.Context.NextPerformerType == NextPerformerIntTypeEnum.Definition)
            // {
            //     var performers = ActivityForwardContext.ProcessModel.GetActivityPerformers(toActivityInstance.ActivityId);
            //     activityResource.NextActivityPerformers = performers;
            //     toActivityInstance.SignIds = PerformerBuilder.GenerateActivitySignIds(
            //         performers[toActivityInstance.ActivityId]);
            //     toActivityInstance.SignNames = PerformerBuilder.GenerateActivitySignNames(
            //         performers[toActivityInstance.ActivityId]);
            // }
            // else if (activityResource.Context.NextPerformerType == NextPerformerIntTypeEnum.Single)
            // {
            //     activityResource.NextActivityPerformers = ActivityResource.CreateNextActivityPerformers(
            //         toActivityInstance.ActivityId,
            //         activityResource.Context.UserId,
            //         activityResource.Context.UserName);
            //     toActivityInstance.SignIds = activityResource.Context.UserId;
            //     toActivityInstance.SignNames = activityResource.Context.UserName;
            // }
            // else
            // {
            //     throw new ApplicationException(
            //         Sail.Messages.GetEngineMessage("nodemediator.generateactivityassigneduserinfo.warn"));
            // }
            // return toActivityInstance;
        }

        /// <summary>
        /// R10：零 Performer 锚点入队时尚无 AI Id；活动插入后回写 Outbox 列供 Job 精确认领。
        /// </summary>
        protected void BindAutoApproveAnchorActivityInstance(SQLBuilder kit, ActivityInstanceEntity activityInstance)
        {
            if (string.IsNullOrWhiteSpace(activityInstance?.ActivityInstanceId)
                || string.IsNullOrWhiteSpace(activityInstance.ProcessInstanceId)
                || string.IsNullOrWhiteSpace(activityInstance.ActivityId))
                return;

            try
            {
                Sail.ManagerFactory.HookOutbox.BindAssigneeAutoApproveActivityInstance(
                    kit,
                    activityInstance.ProcessInstanceId,
                    activityInstance.ActivityId,
                    activityInstance.ActivityInstanceId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    "[Assignee] BindAutoApproveAnchorActivityInstance failed AI={0}: {1}",
                    activityInstance.ActivityInstanceId, ex.Message);
            }
        }
        #endregion

        /// <summary>
        /// 办结前按态度/seatEffect 写席位（Agreed|Refused|Abstain）；再 Leave。
        /// 任务席位按本席写入；活动 <c>ai_aprv_state</c> 仅作节点摘要，空态才写、已有不覆盖。
        /// </summary>
        protected void ApplySeatApprovalBeforeLeave(
            SQLBuilder kit,
            ActivityInstanceEntity from,
            ActivityResource activityResource)
        {
            if (from == null || string.IsNullOrEmpty(from.ActivityInstanceId))
                return;

            var activity = LinkContext?.FromActivity
                ?? ActivityForwardContext?.CurrentActivity;
            var status = SeatApprovalResolver.Resolve(activityResource, activity);
            var taskId = ActivityForwardContext?.TaskId
                ?? activityResource?.Context?.TaskId;
            if (!string.IsNullOrWhiteSpace(taskId))
                ITaskManager.SetApprovalStatus(kit, taskId, status);
            IActivityInstanceManager.SetApprovalStatus(kit, from.ActivityInstanceId, status);
            if (ApprovalStatusHelper.IsUnset(from.ApprovalStatus))
                from.ApprovalStatus = (short)status;
        }

        /// <summary>
        /// Leave NotPassed 且出线落到 ApprovalOrSplit：办结本节点并继续正向，由网关按 Refused 选边。
        /// </summary>
        protected bool TryCompleteLeaveVetoForApprovalOr(
            SQLBuilder kit,
            ActivityInstanceEntity from,
            FlowCommandContext context)
        {
            if (from == null || string.IsNullOrEmpty(from.ActivityId) || context == null)
                return false;
            if (!OutgoingLeadsToApprovalOrSplit(from.ActivityId))
                return false;

            CompleteActivityInstance(from.ActivityInstanceId, context, kit);
            from.ActivityState = (short)ActivityStateEnum.Completed;
            return true;
        }

        bool OutgoingLeadsToApprovalOrSplit(string activityId)
        {
            var processModel = ActivityForwardContext?.ProcessModel;
            if (processModel == null || string.IsNullOrWhiteSpace(activityId))
                return false;

            var transitions = processModel.GetForwardTransitionList(activityId);
            if (transitions == null)
                return false;

            foreach (var transition in transitions)
            {
                if (transition == null || string.IsNullOrWhiteSpace(transition.ToActivityId))
                    continue;
                var to = processModel.GetActivity(transition.ToActivityId);
                if (to?.GatewayDetail?.DirectionType == GatewayDirectionEnum.ApprovalOrSplit)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 节点 Leave NotPassed：取消未办子树，同事务走 RejectLane。
        /// RejectMode <b>以节点设计为准</b>（Activity.RejectMode ← sf:NodePolicy）；无设计时再认 sheet，空则 Previous。
        /// </summary>
        protected bool ApplyLeaveVetoAsReject(
            SQLBuilder kit,
            ActivityResource activityResource,
            ActivityInstanceEntity subject)
        {
            var context = activityResource?.Context;
            if (context == null)
            {
                WfNodeMediatedResult.Status = WfExecutedStatus.Exception;
                WfNodeMediatedResult.ReasonCode = RejectReasonCodes.RejectModeInvalid;
                WfNodeMediatedResult.Message = "Leave veto requires Context.";
                WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.LeaveVetoRejected;
                return false;
            }

            context.ControlParameterSheet ??= new ControlParameterSheet();
            ApplyDesignedRejectModeToSheet(context, subject);
            var mode = RejectModeCodes.Normalize(context.ControlParameterSheet.RejectMode);
            if (string.IsNullOrEmpty(mode))
            {
                WfNodeMediatedResult.Status = WfExecutedStatus.Exception;
                WfNodeMediatedResult.ReasonCode = RejectReasonCodes.RejectModeInvalid;
                WfNodeMediatedResult.Message = "RejectMode invalid. Use Terminate|Previous|Starter|Specified.";
                WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.LeaveVetoRejected;
                return false;
            }
            context.ControlParameterSheet.RejectMode = mode;

            var reason = string.Equals(
                    subject?.LeaveJudgeType,
                    "Captain",
                    StringComparison.OrdinalIgnoreCase)
                ? AssigneeReasonCodes.CaptainGateRefused
                : AssigneeReasonCodes.LeaveAnyVeto;

            if (subject != null && !string.IsNullOrEmpty(subject.ActivityInstanceId))
            {
                IActivityInstanceManager.CancelUnCompletedMultipleInstance(
                    kit, subject.ActivityInstanceId, context);
            }

            context.LeaveVetoNested = true;
            WfExecutedResult exec;
            try
            {
                var reject = new RejectLane(Sail, kit, context);
                exec = reject.Execute();
            }
            finally
            {
                context.LeaveVetoNested = false;
            }
            WfNodeMediatedResult.Status = exec.Status;
            WfNodeMediatedResult.ReasonCode = string.IsNullOrWhiteSpace(exec.ReasonCode)
                ? reason
                : exec.ReasonCode;
            WfNodeMediatedResult.Message = exec.Message;
            WfNodeMediatedResult.ExceptionType = exec.ExceptionType;
            WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.LeaveVetoRejected;
            if (exec.Status != WfExecutedStatus.Success)
            {
                throw new WfRuntimeException(
                    exec.Message ?? "Leave veto reject failed. ReasonCode=" + WfNodeMediatedResult.ReasonCode);
            }

            return false;
        }

        /// <summary>
        /// Leave 否决：用当前节点设计 RejectMode 覆盖 ControlParameterSheet（设计优先于空袋/宿主漏注）。
        /// </summary>
        void ApplyDesignedRejectModeToSheet(
            FlowCommandContext context,
            ActivityInstanceEntity subject)
        {
            var activityId = subject?.ActivityId;
            Activity designed = null;
            if (!string.IsNullOrWhiteSpace(activityId)
                && ActivityForwardContext?.ProcessModel != null)
            {
                designed = ActivityForwardContext.ProcessModel.GetActivity(activityId);
            }

            if (designed == null
                || string.IsNullOrWhiteSpace(designed.RejectMode))
                return;

            var designedMode = RejectModeCodes.Normalize(designed.RejectMode);
            if (string.IsNullOrEmpty(designedMode))
                return;

            context.ControlParameterSheet.RejectMode = designedMode;
            if (string.Equals(designedMode, RejectModeCodes.Specified, StringComparison.OrdinalIgnoreCase))
            {
                context.ControlParameterSheet.RejectReturnActivityId =
                    designed.RejectReturnActivityId?.Trim() ?? "";
            }
            else
            {
                context.ControlParameterSheet.RejectReturnActivityId = "";
            }
        }

        /// <summary>
        /// 按节点执行反馈类型生成提示消息
        /// </summary>
        public string GetNodeMediatedMessage()
        {
            var message = string.Empty;
            if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.ForwardToNextSequenceTask)
            {
                message = Sail.Messages.GetEngineMessage("nodemediator.getnodemediatedmessage.next.warn");
            }
            else if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.WaitingForCompletedMore)
            {
                message = Sail.Messages.GetEngineMessage("nodemediator.GetNodeMediatedMessage.waiting.warn");
            }
            else if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.NotEnoughApprovalBranchesCount)
            {
                message = Sail.Messages.GetEngineMessage("nodemediator.GetNodeMediatedMessage.notenoughapproval.warn");
            }
            else if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.LeaveVetoRejected)
            {
                message = WfNodeMediatedResult.Message
                    ?? Sail.Messages.GetEngineMessage("nodemediator.GetNodeMediatedMessage.notenoughapproval.warn");
            }
            else if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.JoinLateArrivalRejected)
            {
                message = WfNodeMediatedResult.Message
                    ?? Sail.Messages.GetEngineMessage(
                        "nodemediator.GetNodeMediatedMessage.joinLateArrivalRejected.warn");
            }
            else if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.JoinPolicyRejected)
            {
                message = WfNodeMediatedResult.Message
                    ?? "Join policy rejected. ReasonCode=" + WfExceptionType.JoinRejected;
            }
            else if (WfNodeMediatedResult.Feedback == WfNodeMediatedFeedback.EOrJoinPassTypeRequired)
            {
                message = WfNodeMediatedResult.Message
                    ?? "EOrJoin requires JoinPassType Count or Forced. ReasonCode=EOrJoinPassTypeRequired";
            }
            return message;
        }

        /// <summary>裂变批次未走完时推迟实例 Complete。返回 false 表示本波已收口、实例仍 Running。</summary>
        protected bool TryCompleteProcessAtEnd(out ProcessInstanceEntity processInstance)
        {
            return FissionRuntime.TryCompleteAtEnd(Sail, Kit, ActivityForwardContext, out processInstance);
        }

        /// <summary>从 Message 尾部解析 <c>ReasonCode=Xxx</c>。</summary>
        static string TryExtractReasonCode(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return null;
            const string marker = "ReasonCode=";
            var idx = message.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return null;
            var code = message.Substring(idx + marker.Length).Trim();
            if (string.IsNullOrEmpty(code))
                return null;
            var cut = code.IndexOfAny(new[] { ' ', ';', ',', '\r', '\n' });
            return cut < 0 ? code : code.Substring(0, cut);
        }
    }
}
