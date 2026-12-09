using System;
using mooSQL.data;
using sailflow.data;
using sailflow.result;
using sailflow.xml;

namespace sailflow.run;
/// <summary>
/// B · Runtime 命令执行表面（工厂 Create 产物）：在同一事务 kit 内跑完一次流转命令。
/// 具体实现仍为引擎内部 <c>WfRuntimeManager</c>；编排袋不缓存 Manager 字段。
/// </summary>
public interface IWfRuntime
{
    /// <summary>在给定事务 kit 上执行本命令；成功返回 true。</summary>
    bool Execute(SQLBuilder kit);

    /// <summary>本次执行结果（状态、消息、异常类型等）。</summary>
    WfExecutedResult WfExecutedResult { get; }

    /// <summary>当前流程实例 Id。</summary>
    string ProcessInstanceId { get; }

    /// <summary>当前运行中的活动实例（若有）。</summary>
    ActivityInstanceEntity RunningActivityInstance { get; }

    /// <summary>当前待办视图（办理权判定以 Task.SignId 为准）。</summary>
    TaskViewEntity TaskView { get; }

    /// <summary>本请求使用的流程模型快照。</summary>
    IProcessModel ProcessModel { get; }

    /// <summary>流程命令执行完毕事件。</summary>
    event EventHandler<WfEventArgs> OnWfProcessExecuted;
}
