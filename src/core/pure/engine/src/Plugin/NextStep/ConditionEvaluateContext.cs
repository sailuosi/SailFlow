using System.Collections.Generic;
using sailflow.hosting;

namespace sailflow.nextStep;
/// <summary>条件表达式求值上下文。</summary>
public sealed class ConditionEvaluateContext
{
    /// <summary>
    /// 获取或设置 Sail。
    /// </summary>
    public SailClient Sail { get; set; }

    /// <summary>conditionExpression / Trigger 表达式原文。</summary>
    public string Expression { get; set; }

    /// <summary>已合并的条件袋。</summary>
    public IDictionary<string, string> Variables { get; set; }

    /// <summary>
    /// 获取或设置 ProcessId。
    /// </summary>
    public string ProcessId { get; set; }
    /// <summary>
    /// 获取或设置 ProcessCode。
    /// </summary>
    public string ProcessCode { get; set; }

    /// <summary>流程定义版本；定义面 Match 缓存键用。</summary>
    public string Version { get; set; }

    /// <summary>业务通道（FormCode ≡ BizChannel）；供 Options.BizChannels 匹配。</summary>
    public string BizChannel { get; set; }

    /// <summary>业务类型；供 Options.BizTypes 匹配。</summary>
    public string BizType { get; set; }

    /// <summary>定义级分组（BPMN sf:groupCode）；Match 前 Ensure 填充。</summary>
    public string GroupCode { get; set; }

    /// <summary>定义级分类（ProcessEntity.AppType）；Match 前 Ensure 填充。</summary>
    public string AppType { get; set; }

    /// <summary>
    /// 获取或设置 CurrentActivityId。
    /// </summary>
    public string CurrentActivityId { get; set; }
    /// <summary>
    /// 获取或设置 CurrentActivityCode。
    /// </summary>
    public string CurrentActivityCode { get; set; }
    /// <summary>
    /// 获取或设置 TransitionId。
    /// </summary>
    public string TransitionId { get; set; }
    /// <summary>
    /// 获取或设置 Phase。
    /// </summary>
    public NextStepRoutePhase Phase { get; set; }
}
