using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using sailflow.result;
using sailflow.service;

namespace sailflow.factory;
/// <summary>
/// B · 办理链式建造会话。由 <see cref="SailClient.CreateRunBuilder(string, string)"/> 每次 <c>new</c>；
/// <see cref="Build"/> 产出入参袋 <see cref="FlowCommandContext"/>；执行编排袋由 Runtime/Mediator 工厂另建。
/// </summary>
public sealed class RunBuilder
{
    private readonly SailClient _sail;
    private readonly FlowCommandContext _context;

    internal RunBuilder(SailClient sail, FlowCommandContext context)
    {
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    WorkflowService Service() => new WorkflowService(_sail);

    /// <summary>
    /// UseBiz。
    /// </summary>
    public RunBuilder UseBiz(BizDataDto biz)
    {
        _context.ApplyBizData(biz);
        return this;
    }

    /// <summary>
    /// UseBiz。
    /// </summary>
    public RunBuilder UseBiz(
        string bizPK,
        string bizChannel,
        string bizCode = null,
        string bizType = null,
        string bizName = null)
    {
        return UseBiz(new BizDataDto
        {
            BizPK = bizPK,
            BizChannel = bizChannel,
            BizCode = bizCode,
            BizType = bizType,
            BizName = bizName
        });
    }

    /// <summary>
    /// UseProcess。
    /// </summary>
    public RunBuilder UseProcess(string processId, string version = null)
    {
        if (string.IsNullOrEmpty(version)) version = "1";

        if (Guid.TryParse(processId, out _))
        {
            _context.ProcessId = processId;
            _context.Version = version;
        }
        else
        {
            var entity = _sail.ManagerFactory.Processes.GetByVersion(processId, version);
            _context.ProcessId = entity.ProcessId;
            _context.Version = entity.Version;
        }

        return this;
    }

    /// <summary>
    /// OnTask。
    /// </summary>
    public RunBuilder OnTask(string taskId)
    {
        _context.TaskId = taskId;
        return this;
    }

    /// <summary>
    /// NextStep。
    /// </summary>
    public RunBuilder NextStep(IDictionary<string, PerformerList> nextActivityPerformers)
    {
        if (nextActivityPerformers == null || nextActivityPerformers.Count == 0)
            throw new ApplicationException(_sail.Messages.GetEngineMessage("workflowservice.nextstep.error"));
        _context.NextActivityPerformers = nextActivityPerformers;
        return this;
    }

    /// <summary>
    /// NextStep。
    /// </summary>
    public RunBuilder NextStep(string activityId, PerformerList performerList)
    {
        if (performerList == null || performerList.Count == 0)
            throw new ApplicationException(_sail.Messages.GetEngineMessage("workflowservice.nextstep.error"));
        _context.NextActivityPerformers ??= new Dictionary<string, PerformerList>();
        _context.NextActivityPerformers.Add(activityId, performerList);
        return this;
    }

    /// <summary>
    /// PrevStepInt。
    /// </summary>
    public RunBuilder PrevStepInt()
    {
        _context.NextPerformerType = NextPerformerIntTypeEnum.Traced;
        return this;
    }

    /// <summary>
    /// IfCondition。
    /// </summary>
    public RunBuilder IfCondition(IDictionary<string, string> variables)
    {
        _context.Conditions = variables;
        return this;
    }

    /// <summary>
    /// IfCondition。
    /// </summary>
    public RunBuilder IfCondition(string name, string value)
    {
        _context.Conditions.Add(name, value);
        return this;
    }

    /// <summary>
    /// SetVariable。
    /// </summary>
    public RunBuilder SetVariable(string name, string value)
    {
        if (_context.DynamicVariables == null)
            _context.DynamicVariables = new Dictionary<string, string>();
        _context.DynamicVariables[name] = value;
        return this;
    }

    /// <summary>
    /// SetVariable。
    /// </summary>
    public RunBuilder SetVariable(IDictionary<string, string> variables)
    {
        _context.DynamicVariables = variables;
        return this;
    }

    /// <summary>
    /// UseMessageTopic。
    /// </summary>
    public RunBuilder UseMessageTopic(string topic)
    {
        _context.MessageTopic = topic;
        return this;
    }

    /// <summary>建成命令入参袋 <see cref="FlowCommandContext"/>。</summary>
    public FlowCommandContext Build() => _context;

    /// <summary>
    /// Start。
    /// </summary>
    public WfExecutedResult Start() => Service().StartProcess(Build());

    /// <summary>
    /// StartAsync。
    /// </summary>
    public Task<WfExecutedResult> StartAsync(CancellationToken cancellationToken = default)
        => Service().StartProcessAsync(Build(), cancellationToken);

    /// <summary>
    /// StartByMessage。
    /// </summary>
    public WfExecutedResult StartByMessage() => Service().StartProcessByMessage(Build());

    /// <summary>
    /// Run。
    /// </summary>
    public WfExecutedResult Run() => Service().RunProcess(Build());

    /// <summary>
    /// RunAsync。
    /// </summary>
    public Task<WfExecutedResult> RunAsync(CancellationToken cancellationToken = default)
        => Service().RunProcessAsync(Build(), cancellationToken);

    /// <summary>宿主触发自动节点续跑。跳过办理 Gate，宿主负责验证触发来源和目标活动。</summary>
    public WfExecutedResult RunAuto() => Service().RunProcessAuto(Build());

    /// <summary>
    /// Withdraw。
    /// </summary>
    public WfExecutedResult Withdraw() => Service().WithdrawProcess(Build());

    /// <summary>
    /// SendBack。
    /// </summary>
    public WfExecutedResult SendBack() => Service().SendBackProcess(Build());

    /// <summary>
    /// Resend。
    /// </summary>
    public WfExecutedResult Resend() => Service().ResendProcess(Build());

    /// <summary>
    /// Revise。
    /// </summary>
    public WfExecutedResult Revise() => Service().ReviseProcess(Build());

    /// <summary>
    /// Reverse。
    /// </summary>
    public WfExecutedResult Reverse() => Service().ReverseProcess(Build());

    /// <summary>
    /// Reject。
    /// </summary>
    public WfExecutedResult Reject() => Service().RejectProcess(Build());

    /// <summary>
    /// Close。
    /// </summary>
    public WfExecutedResult Close() => Service().CloseProcess(Build());

    /// <summary>
    /// Jump。
    /// </summary>
    public WfExecutedResult Jump(JumpOptionEnum jumpOption = JumpOptionEnum.Default)
        => Service().JumpProcess(Build(), jumpOption);

    /// <summary>
    /// SignForward。
    /// </summary>
    public WfExecutedResult SignForward() => Service().SignForwardProcess(Build());

    /// <summary>
    /// Transfer。
    /// </summary>
    public WfExecutedResult Transfer() => Service().TransferProcess(Build());

    /// <summary>认领/承办：Race/GroupRace 下独占待办，旁关他人，不推进。</summary>
    public WfExecutedResult TakeOn() => Service().TakeOnProcess(Build());

    /// <summary>减签：需 TaskId + NextActivityPerformers（待移除办理人）。</summary>
    public WfExecutedResult RemoveAssignee() => Service().RemoveAssigneeProcess(Build());

    /// <summary>改派：需 TaskId + NextActivityPerformers（新办理人全集）。</summary>
    public WfExecutedResult ChangeAssignee() => Service().ChangeAssigneeProcess(Build());

    /// <summary>加人：需 TaskId + NextActivityPerformers（待追加办理人，增量）。</summary>
    public WfExecutedResult AddAssignee() => Service().AddAssigneeProcess(Build());

    /// <summary>协办：需 TaskId + NextActivityPerformers（待追加协办席，增量）。</summary>
    public WfExecutedResult AddAssist() => Service().AddAssistProcess(Build());

    /// <summary>知会：需 TaskId + NextActivityPerformers（待追加知会席，增量）。</summary>
    public WfExecutedResult AddInform() => Service().AddInformProcess(Build());

    /// <summary>催办：需 TaskId；可选 NextActivityPerformers 限定对象。</summary>
    public WfExecutedResult Urge() => Service().UrgeProcess(Build());

    /// <summary>委派：需 TaskId + NextActivityPerformers（受托人）；办结自动回转。</summary>
    public WfExecutedResult Delegate() => Service().DelegateProcess(Build());

    /// <summary>沟通：需 TaskId + NextActivityPerformers（参与者）。</summary>
    public WfExecutedResult Consult() => Service().ConsultProcess(Build());

    /// <summary>阅办：需参与者 TaskId。</summary>
    public WfExecutedResult Acknowledge() => Service().AcknowledgeProcess(Build());

    /// <summary>收回沟通：需发起人审批 TaskId。</summary>
    public WfExecutedResult RecallConsult() => Service().RecallConsultProcess(Build());

    /// <summary>挂起：需已设 <c>TaskId</c>。</summary>
    public WfExecutedResult Suspend() => Service().SuspendProcess(Build());

    /// <summary>恢复：需已设 <c>ProcessInstanceId</c>。</summary>
    public WfExecutedResult Resume() => Service().ResumeProcess(Build());

    /// <summary>取消：需 BizPK+ProcessId。</summary>
    public WfExecutedResult Cancel() => Service().CancelProcess(Build());

    /// <summary>作废：需 BizPK+ProcessId。</summary>
    public WfExecutedResult Discard() => Service().DiscardProcess(Build());

    /// <summary>终止：需 ProcessInstanceId 或 BizPK+ProcessId。</summary>
    public WfExecutedResult Terminate() => Service().TerminateProcess(Build());
}
