using sailflow.assignee;

namespace sailflow.assignee;

/// <summary>
/// 时刻 B 离开判定上下文：引擎组装的请求 + Leave 配置对。
/// </summary>
public class LeaveJudgeContext
{
    /// <summary>引擎组装的离开判定请求。</summary>
    public LeaveInvokeRequest Request { get; set; } = null!;
    /// <summary>当前 Leave 配置对。</summary>
    public ConfigPair Config { get; set; } = null!;
}
