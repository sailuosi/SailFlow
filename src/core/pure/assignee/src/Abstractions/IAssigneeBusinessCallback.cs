using sailflow.utils;

namespace sailflow.assignee;

/// <summary>
/// 业务动态取人回调（场景 9）。按 name 注册到 <see cref="AssigneeBusinessCallbackRegistry"/>。
/// </summary>
public interface IAssigneeBusinessCallback
{
    /// <summary>回调名，与 ConfigPair.Params.callback 相等（OrdinalIgnoreCase）。</summary>
    string Name { get; }

    /// <summary>按上下文解析办理人列表。</summary>
    PerformerList Resolve(AssigneeResolveContext ctx);
}
