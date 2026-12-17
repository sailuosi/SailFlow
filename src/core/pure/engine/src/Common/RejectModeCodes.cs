#nullable enable
using System;

namespace sailflow.utils;
/// <summary>
/// 驳回落点模式（string 码）。
/// Leave NotPassed / 驳回：优先节点设计（BPMN <c>sf:NodePolicy.rejectHandlerType</c> → Activity.RejectMode）；
/// Host 亦可写入 <see cref="ControlParameterSheet.RejectMode"/>，Leave 否决时以设计为准覆盖空袋。
/// </summary>
public static class RejectModeCodes
{
    /// <summary>终止流程实例（Lifecycle Terminate；≠ Discard 作废）。</summary>
    public const string Terminate = "Terminate";

    /// <summary>按执行链路回上一办理节点（默认）。</summary>
    public const string Previous = "Previous";

    /// <summary>回发起/首办节点。</summary>
    public const string Starter = "Starter";

    /// <summary>回指定历史节点（须配 <see cref="ControlParameterSheet.RejectReturnActivityId"/>）。</summary>
    public const string Specified = "Specified";

    /// <summary>Host/设计器 int：1=Terminate 2=Specified 3=Previous（默认）4=Starter。</summary>
    public const int HandlerTerminate = 1;
    /// <summary>见 <see cref="HandlerTerminate"/>。</summary>
    public const int HandlerSpecified = 2;
    /// <summary>见 <see cref="HandlerTerminate"/>。</summary>
    public const int HandlerPrevious = 3;
    /// <summary>见 <see cref="HandlerTerminate"/>。</summary>
    public const int HandlerStarter = 4;

    /// <summary>缺省 / 空白 → Previous；已知码返回规范大小写；未知 → 空串。</summary>
    public static string Normalize(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
            return Previous;
        var m = mode.Trim();
        if (Equals(m, Terminate)) return Terminate;
        if (Equals(m, Previous)) return Previous;
        if (Equals(m, Starter)) return Starter;
        if (Equals(m, Specified)) return Specified;
        return string.Empty; // 非法：由调用方报 RejectModeInvalid
    }

    /// <summary>NodePolicy.rejectHandlerType → 规范 RejectMode；未知/0 → Previous。</summary>
    public static string FromNodePolicyHandlerType(int rejectHandlerType) =>
        rejectHandlerType switch
        {
            HandlerTerminate => Terminate,
            HandlerSpecified => Specified,
            HandlerStarter => Starter,
            HandlerPrevious => Previous,
            0 => Previous,
            _ => Previous
        };

    static bool Equals(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
