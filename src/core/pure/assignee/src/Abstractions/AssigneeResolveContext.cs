using sailflow.assignee;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.assignee;

/// <summary>
/// 时刻 A 解析上下文：引擎组装的请求 + 当前节点配置对。
/// </summary>
public class AssigneeResolveContext
{
    /// <summary>引擎组装的解析请求。</summary>
    public AssigneeInvokeRequest Request { get; set; } = null!;
    /// <summary>当前生效的配置对（Type/Params）。</summary>
    public ConfigPair Config { get; set; } = null!;
    /// <summary>当前 <see cref="SailClient"/>；表达式取人走 <c>Expressions</c>。</summary>
    public SailClient? Sail { get; set; }

    /// <summary>目标活动 Id。</summary>
    public string ActivityId => Request.ActivityId;
    /// <summary>命令上下文（可空）。</summary>
    public FlowCommandContext? Context => Request.Context;
    /// <summary>下一步办理人映射（可空）。</summary>
    public IDictionary<string, PerformerList>? NextActivityPerformers => Request.NextActivityPerformers;
}
