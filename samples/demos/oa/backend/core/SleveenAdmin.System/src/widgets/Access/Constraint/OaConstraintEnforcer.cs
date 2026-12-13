using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.System.Access.Constraint;

[Scoped]
public sealed class OaConstraintEnforcer(
    MooRepository<OaConstraintRuleEntity> rules,
    MooRepository<OaConstraintRuleItemEntity> items,
    IOptions<OaAccessOptions> options,
    ILogger<OaConstraintEnforcer> logger)
{
    public OaConstraintCheckResult Check(OaConstraintCheckRequest req)
    {
        if (!options.Value.ConstraintEnabled)
            return new OaConstraintCheckResult { Allowed = true };

        var active = rules.Repo.GetList(r => r.Status == "Active")
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Code)
            .ToList();

        OaConstraintCheckResult? soft = null;
        foreach (var rule in active)
        {
            var ruleItems = items.Repo.GetList(i => i.RuleId == rule.Id).ToList();
            if (ruleItems.Count == 0) continue;

            var violated = rule.RuleType switch
            {
                OaConstraintRuleTypes.Ssd => CheckSsd(rule, ruleItems, req),
                OaConstraintRuleTypes.Cardinality => CheckCardinality(rule, ruleItems, req),
                _ => false
            };
            if (!violated) continue;

            var msg = $"约束违规 [{rule.Code}] {rule.Name ?? rule.RuleType}";
            if (rule.ViolationMode == OaConstraintViolationModes.Deny)
                return new OaConstraintCheckResult { Allowed = false, Mode = rule.ViolationMode, RuleCode = rule.Code, Message = msg };

            if (rule.ViolationMode == OaConstraintViolationModes.RequireApproval)
                return new OaConstraintCheckResult { Allowed = false, Mode = rule.ViolationMode, RuleCode = rule.Code, Message = msg };

            logger.LogWarning("Constraint {Mode}: {Msg}", rule.ViolationMode, msg);
            soft ??= new OaConstraintCheckResult { Allowed = true, Mode = rule.ViolationMode, RuleCode = rule.Code, Message = msg };
        }

        return soft ?? new OaConstraintCheckResult { Allowed = true };
    }

    public void EnsureAllowed(OaConstraintCheckRequest req)
    {
        var r = Check(req);
        if (!r.Allowed && r.Mode == OaConstraintViolationModes.Deny)
            throw new InvalidOperationException(r.Message ?? "约束拒绝");
        if (!r.Allowed && r.Mode == OaConstraintViolationModes.RequireApproval)
            throw new OaConstraintRequireApprovalException(r.RuleCode ?? "", r.Message ?? "需要审批");
    }

    static bool CheckSsd(OaConstraintRuleEntity rule, List<OaConstraintRuleItemEntity> ruleItems, OaConstraintCheckRequest req)
    {
        // 同组内命中的持有数 > MaxCount 则违规；仅当本次新增目标属于规则项时判定（新引入）
        if (!IsNewTargetInRule(ruleItems, req)) return false;

        foreach (var g in ruleItems.GroupBy(i => i.GroupNo))
        {
            var set = g.Select(TargetKey).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var held = req.HeldTargets.Count(t => set.Contains(t));
            if (held > rule.MaxCount) return true;
        }
        return false;
    }

    static bool CheckCardinality(OaConstraintRuleEntity rule, List<OaConstraintRuleItemEntity> ruleItems, OaConstraintCheckRequest req)
    {
        if (!IsNewTargetInRule(ruleItems, req)) return false;
        if (req.MemberCountAfter is int n && n > rule.MaxCount) return true;
        // 用户持有数：HeldTargets 中属于规则任一项的数量
        var all = ruleItems.Select(TargetKey).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var held = req.HeldTargets.Count(t => all.Contains(t));
        return held > rule.MaxCount;
    }

    static bool IsNewTargetInRule(List<OaConstraintRuleItemEntity> ruleItems, OaConstraintCheckRequest req)
    {
        var key = req.TargetId?.ToString("D") ?? req.TargetCode ?? "";
        if (string.IsNullOrWhiteSpace(key)) return false;
        return ruleItems.Any(i =>
            string.Equals(i.TargetKind, req.TargetKind, StringComparison.OrdinalIgnoreCase) &&
            (i.TargetId == req.TargetId ||
             (!string.IsNullOrWhiteSpace(i.TargetCode) &&
              string.Equals(i.TargetCode, req.TargetCode, StringComparison.OrdinalIgnoreCase)) ||
             (i.TargetId != null && string.Equals(i.TargetId.Value.ToString("D"), key, StringComparison.OrdinalIgnoreCase))));
    }

    static string TargetKey(OaConstraintRuleItemEntity i) =>
        i.TargetId?.ToString("D") ?? i.TargetCode?.Trim() ?? "";
}

public sealed class OaConstraintRequireApprovalException(string ruleCode, string message) : Exception(message)
{
    public string RuleCode { get; } = ruleCode;
}
