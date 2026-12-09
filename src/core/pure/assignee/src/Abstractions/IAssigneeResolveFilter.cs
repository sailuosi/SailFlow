namespace sailflow.assignee;

/// <summary>R10：时刻 A′ 有人后置过滤器（改人 / 打锚点）。禁止内嵌套 RunProcess。</summary>
public interface IAssigneeResolveFilter
{
    /// <summary>对已解析办理人集合做过滤/改写/打锚点。</summary>
    void Apply(AssigneeFilterContext ctx);
}
