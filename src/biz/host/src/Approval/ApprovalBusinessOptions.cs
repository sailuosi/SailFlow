using System.Collections.Generic;
using sailflow.events;
using sailflow.hooks;

namespace sailflow.biz.Approval;

/// <summary>
/// <see cref="Hosting.ApprovalBusinessSailExtensions.UseApprovalBusiness"/> 挂载选项。
/// 默认与历史行为一致：Match=All、固定终态 Events、挂 Completing Gate。
/// </summary>
public sealed class ApprovalBusinessOptions
{
    /// <summary>默认终态事件（Finish / Aborted / Reversed 映射源）。</summary>
    public static readonly EventFireTypeEnum[] DefaultLifecycleEvents =
    [
        EventFireTypeEnum.OnItemConsent,
        EventFireTypeEnum.OnItemBackToModify,
        EventFireTypeEnum.OnItemRejected,
        EventFireTypeEnum.OnItemReleased,
        EventFireTypeEnum.OnProcessCompleted,
        EventFireTypeEnum.OnProcessRejected,
        EventFireTypeEnum.OnProcessClosed,
        EventFireTypeEnum.OnProcessCanceled,
        EventFireTypeEnum.OnProcessDiscarded,
        EventFireTypeEnum.OnProcessTerminated,
        EventFireTypeEnum.OnProcessWithdrawn,
        EventFireTypeEnum.OnProcessReversed
    ];

    /// <summary>流程匹配；默认 <see cref="HookMatch.All"/>。</summary>
    public HookMatch Match { get; set; } = HookMatch.All;

    /// <summary>流程定义 Code 白名单（与 Match=Whitelist 配合）。</summary>
    public string[]? ProcessCodes { get; set; }

    /// <summary>流程定义 Id 白名单（与 Match=Whitelist 配合）。</summary>
    public string[]? ProcessIds { get; set; }

    /// <summary>
    /// 活动 Code 白名单；空=不限。
    /// 注意：进程终态事件常无 ActivityCode，非空名单可能导致终态 Hook 永不命中。
    /// </summary>
    public string[]? ActivityCodes { get; set; }

    /// <summary>
    /// Hook 事件表；null 使用 <see cref="DefaultLifecycleEvents"/>；非空则整表替换。
    /// </summary>
    public EventFireTypeEnum[]? Events { get; set; }

    /// <summary>是否注册 Completing Gate；默认 true。</summary>
    public bool RegisterCompletingGate { get; set; } = true;

    /// <summary>Completing 操作白名单；null 使用 <see cref="SailApprovalCompletingGate.DefaultOperations"/>。</summary>
    public IEnumerable<FlowOperation>? CompletingOperations { get; set; }

    /// <summary>解析实际订阅的事件表。</summary>
    public EventFireTypeEnum[] ResolveEvents()
        => Events is { Length: > 0 } ? Events : DefaultLifecycleEvents;
}
