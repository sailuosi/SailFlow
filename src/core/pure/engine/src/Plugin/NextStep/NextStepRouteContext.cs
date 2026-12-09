using System.Collections.Generic;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.nextStep;
/// <summary>下一跳管道运行时上下文（Prepare / Filter）。</summary>
public sealed class NextStepRouteContext
{
    /// <summary>
    /// 获取或设置 Sail。
    /// </summary>
    public SailClient Sail { get; set; }

    /// <summary>可空：纯 processId 预览。</summary>
    public FlowCommandContext Context { get; set; }

    /// <summary>
    /// 获取或设置 ProcessId。
    /// </summary>
    public string ProcessId { get; set; }
    /// <summary>
    /// 获取或设置 ProcessCode。
    /// </summary>
    public string ProcessCode { get; set; }
    /// <summary>
    /// 获取或设置 Version。
    /// </summary>
    public string Version { get; set; }
    /// <summary>
    /// 获取或设置 CurrentActivityId。
    /// </summary>
    public string CurrentActivityId { get; set; }
    /// <summary>
    /// 获取或设置 CurrentActivityCode。
    /// </summary>
    public string CurrentActivityCode { get; set; }
    /// <summary>
    /// 获取或设置 ActivityInstanceId。
    /// </summary>
    public string ActivityInstanceId { get; set; }
    /// <summary>
    /// 获取或设置 ProcessInstanceId。
    /// </summary>
    public string ProcessInstanceId { get; set; }
    /// <summary>
    /// 获取或设置 BizPK。
    /// </summary>
    public string BizPK { get; set; }
    /// <summary>
    /// 获取或设置 UserId。
    /// </summary>
    public string UserId { get; set; }

    /// <summary>可写条件袋（Prepare）；Filter 建议只读。</summary>
    public IDictionary<string, string> Conditions { get; set; }

    /// <summary>
    /// 获取或设置 Phase。
    /// </summary>
    public NextStepRoutePhase Phase { get; set; }
}
