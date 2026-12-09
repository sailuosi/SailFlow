using sailflow.xml;

namespace sailflow.nextStep;
/// <summary>结构演算后的候选节点（可标注）。</summary>
public sealed class NextStepCandidate
{
    /// <summary>
    /// 获取或设置 ActivityId。
    /// </summary>
    public string ActivityId { get; set; }
    /// <summary>
    /// 获取或设置 Activity。
    /// </summary>
    public Activity Activity { get; set; }
    /// <summary>
    /// 获取或设置 Disabled。
    /// </summary>
    public bool Disabled { get; set; }
    /// <summary>
    /// 获取或设置 Required。
    /// </summary>
    public bool Required { get; set; }
    /// <summary>
    /// 获取或设置 ReasonCode。
    /// </summary>
    public string ReasonCode { get; set; }
}
