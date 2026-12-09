namespace sailflow.assignee;

/// <summary>
/// R10：空集处置（选型，非 Filter 长链）。
/// Key 由节点策略码选择（如 reject / skip / admin / users）；默认 reject 对齐 R4。
/// </summary>
public interface IAssigneeEmptyAction
{
    /// <summary>处置键（如 reject / skip / admin / users）。</summary>
    string Key { get; }

    /// <summary>空集时执行处置，返回结果/诊断。</summary>
    EmptyActionResult Handle(AssigneeFilterContext ctx);
}
