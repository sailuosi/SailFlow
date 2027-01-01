namespace sailflow.nextStep;
/// <summary>
/// Prepare / Filter / Evaluator 注册 Options（Match 正典，字段同源）。
/// </summary>
public sealed class NextStepRouteOptions
{
    /// <summary>
    /// 获取或设置 Match。
    /// </summary>
    public NextStepMatch Match { get; set; } = NextStepMatch.Whitelist;

    /// <summary>流程定义编码（精确，忽略大小写）。</summary>
    public string[] ProcessCodes { get; set; }

    /// <summary>流程定义 Id。</summary>
    public string[] ProcessIds { get; set; }

    /// <summary>流程编码正则；与 ProcessCodes 为或关系。</summary>
    public string[] ProcessCodePatterns { get; set; }

    /// <summary>当前节点 ActivityCode；空则不限节点。</summary>
    public string[] ActivityCodes { get; set; }

    /// <summary>
    /// 业务通道（FormCode ≡ BizChannel）；空=不限。
    /// 与流程维为 AND：Match 过流程后仍须命中本名单。
    /// </summary>
    public string[] BizChannels { get; set; }

    /// <summary>业务类型；空=不限。与 <see cref="BizChannels"/> 同为 AND。</summary>
    public string[] BizTypes { get; set; }

    /// <summary>定义级分组（BPMN <c>sf:groupCode</c>）；空=不限。不落实例表。</summary>
    public string[] GroupCodes { get; set; }

    /// <summary>定义级分类（<c>ProcessEntity.AppType</c>）；空=不限。不落实例表。</summary>
    public string[] AppTypes { get; set; }

    /// <summary>执行序；未设时由注册序填充。</summary>
    public int? Order { get; set; }
}
