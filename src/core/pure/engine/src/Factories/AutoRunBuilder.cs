using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using sailflow.run;
using sailflow.result;
using sailflow.xml;

namespace sailflow.factory;
/// <summary>
/// B · 自动编排建造会话（每次 <c>CreateAutoRunBuilder</c> new）。建成后交给无状态 <see cref="WorkflowExecutor"/>。
/// </summary>
public class AutoRunBuilder
{
    private readonly SailClient _sail;
    private readonly FlowCommandContext _cmdContext;
    private readonly AutoExecutionContext _auto = new AutoExecutionContext();
    private IProcessModel _processModel;
    private string _notifySessionId;
    private Action<string, object> _notifyCallback;

    internal AutoRunBuilder(SailClient sail, FlowCommandContext context)
    {
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));
        _cmdContext = context ?? throw new ArgumentNullException(nameof(context));
        if (_cmdContext.NextPerformerType == default)
            _cmdContext.NextPerformerType = NextPerformerIntTypeEnum.Unattented;
    }

    /// <summary>写入业务主键/渠道等业务袋。</summary>
    public AutoRunBuilder UseBiz(BizDataDto biz)
    {
        _cmdContext.ApplyBizData(biz);
        return this;
    }

    /// <summary>按字段写入业务袋。</summary>
    public AutoRunBuilder UseBiz(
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

    /// <summary>指定流程设计键与版本（可传 GUID ProcessId 或业务编码）。</summary>
    public AutoRunBuilder UseProcess(string processId, string version = null)
    {
        if (string.IsNullOrEmpty(version)) version = "1";

        if (Guid.TryParse(processId, out _))
        {
            _cmdContext.ProcessId = processId;
            _cmdContext.Version = version;
        }
        else
        {
            var entity = _sail.ManagerFactory.Processes.GetByVersion(processId, version);
            _cmdContext.ProcessId = entity.ProcessId;
            _cmdContext.Version = entity.Version;
        }

        _processModel = _sail.ProcessModelFactory.CreateByProcess(_cmdContext.ProcessId, _cmdContext.Version);
        return this;
    }

    /// <summary>按流程定义实体指定模型。</summary>
    public AutoRunBuilder UseProcess(ProcessEntity processEntity)
    {
        ArgumentNullException.ThrowIfNull(processEntity);
        _cmdContext.ProcessId = processEntity.ProcessId;
        _cmdContext.Version = processEntity.Version;
        _processModel = _sail.ProcessModelFactory.CreateByProcess(processEntity);
        return this;
    }

    /// <summary>向自动执行上下文追加变量。</summary>
    public AutoRunBuilder AddVariable(string name, string value)
    {
        _auto.Variables ??= new Dictionary<string, string>();
        _auto.Variables.Add(name, value);
        return this;
    }

    /// <summary>设置客户端会话推送回调（进度通知）。</summary>
    public AutoRunBuilder SetNotifyClient(string sessionId, Action<string, object> callback)
    {
        _notifySessionId = sessionId;
        _notifyCallback = callback;
        return this;
    }

    /// <summary>指定 ServiceTask 本地委托注册表。</summary>
    public AutoRunBuilder WithDelegateRegistry(IServiceTaskDelegateRegistry registry)
    {
        _auto.DelegateRegistry = registry;
        return this;
    }

    /// <summary>取出已装配的命令上下文（不执行）。</summary>
    public FlowCommandContext BuildRunner() => _cmdContext;

    /// <summary>执行自动编排；须先 <see cref="UseProcess(string, string)"/>。</summary>
    public Task<WfExecutedResult> Run()
    {
        if (_processModel == null)
            throw new InvalidOperationException("Call UseProcess(...) before Run().");
        return new WorkflowExecutor(_sail).Run(
            _cmdContext,
            _processModel,
            _auto,
            _notifySessionId,
            _notifyCallback);
    }
}
