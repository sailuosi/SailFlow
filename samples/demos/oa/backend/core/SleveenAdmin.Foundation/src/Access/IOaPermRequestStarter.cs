namespace SleveenAdmin.Foundation.Access;

/// <summary>约束 RequireApproval 时启授权申请（由 sailflow FormBiz 实现）。</summary>
public interface IOaPermRequestStarter
{
    /// <returns>申请单 Id；审批未启用时抛错。</returns>
    Guid StartForConstraint(
        string applicantId,
        string applicantName,
        string initiatorId,
        string targetKind,
        string? targetCode,
        Guid? targetId,
        string ruleCode,
        string reason);
}
