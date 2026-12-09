using sailflow.data;
using sailflow.run;

namespace sailflow.factory;
/// <summary>
/// A · Manager 工厂槽：每 <see cref="sailflow.hosting.SailClient"/> 一套；懒持有 Manager；唯一 <c>new Manager</c> 入口在默认实现（sailflow.runtime）。
/// </summary>
public interface IManagerFactory
{
    /// <summary>活动/节点实例业务门面。</summary>
    IActivityInstanceManager Activities { get; }

    /// <summary>人工待办业务门面。</summary>
    ITaskManager Tasks { get; }

    /// <summary>流程定义元数据业务门面。</summary>
    IProcessManager Processes { get; }

    /// <summary>流程实例业务门面。</summary>
    IProcessInstanceManager ProcessInstances { get; }

    /// <summary>流程实例变量业务门面。</summary>
    IProcessVariableManager ProcessVariables { get; }

    /// <summary>节点进出变量必填校验。</summary>
    IProcessVariableResolver ProcessVariableResolver { get; }

    /// <summary>转移轨迹业务门面。</summary>
    ITransitionInstanceManager Transitions { get; }

    /// <summary>流程变量定义业务门面。</summary>
    IVariableManager Variables { get; }

    /// <summary>Hook/Notifier Outbox 业务门面。</summary>
    IHookOutboxManager HookOutbox { get; }

    /// <summary>规则集定义业务门面。</summary>
    IRuleSetManager RuleSets { get; }

    /// <summary>规则集执行门面。</summary>
    IRuleSetExecutionManager RuleSetExecutions { get; }

    /// <summary>作业订阅信息业务门面。</summary>
    IJobInfoManager JobInfos { get; }

    /// <summary>引擎诊断日志业务门面。</summary>
    ILogManager Logs { get; }

    /// <summary>上一跳/退回可达性检查。</summary>
    IPreviousStepChecker PreviousSteps { get; }

    /// <summary>下一跳业务解析（含 Route 管道）。</summary>
    INextStepParser NextSteps { get; }

    /// <summary>加签步骤构造。</summary>
    ISignForwardStepMaker SignForwardSteps { get; }
}
