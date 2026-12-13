using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.System.Access.Constraint;

[Scoped]
public sealed class OaConstraintRuleService(
    MooRepository<OaConstraintRuleEntity> rules,
    MooRepository<OaConstraintRuleItemEntity> items)
{
    public IReadOnlyList<object> List()
    {
        var all = rules.Repo.GetList(_ => true).OrderByDescending(x => x.Priority).ThenBy(x => x.Code).ToList();
        return all.Select(r => ToDto(r, items.Repo.GetList(i => i.RuleId == r.Id).ToList())).ToList();
    }

    public object? Get(Guid id)
    {
        var r = rules.Repo.GetById(id);
        if (r is null) return null;
        return ToDto(r, items.Repo.GetList(i => i.RuleId == id).ToList());
    }

    public Guid Create(OaConstraintRuleEntity rule, List<OaConstraintRuleItemEntity>? ruleItems)
    {
        Validate(rule);
        if (rules.Repo.GetList(x => x.Code == rule.Code).Count > 0)
            throw new InvalidOperationException("规则编码已存在");
        rule.Id = Guid.CreateVersion7();
        rule.CreateTime = DateTime.Now;
        rule.Status = string.IsNullOrWhiteSpace(rule.Status) ? "Active" : rule.Status;
        rules.Repo.Insert(rule);
        SaveItems(rule.Id, ruleItems);
        return rule.Id;
    }

    public void Update(Guid id, OaConstraintRuleEntity rule, List<OaConstraintRuleItemEntity>? ruleItems)
    {
        var row = rules.Repo.GetById(id) ?? throw new InvalidOperationException("规则不存在");
        if (!string.Equals(row.Code, rule.Code, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("编码不可改");
        Validate(rule);
        row.Name = rule.Name;
        row.RuleType = rule.RuleType;
        row.ViolationMode = rule.ViolationMode;
        row.Priority = rule.Priority;
        row.MaxCount = rule.MaxCount;
        row.Remark = rule.Remark;
        row.UpdateTime = DateTime.Now;
        rules.Repo.Update(row);
        foreach (var old in items.Repo.GetList(i => i.RuleId == id))
            items.Repo.Delete(old);
        SaveItems(id, ruleItems);
    }

    public void SetStatus(Guid id, string status)
    {
        if (status is not ("Active" or "Disabled"))
            throw new InvalidOperationException("非法状态");
        var row = rules.Repo.GetById(id) ?? throw new InvalidOperationException("规则不存在");
        row.Status = status;
        row.UpdateTime = DateTime.Now;
        rules.Repo.Update(row);
    }

    public void Delete(Guid id)
    {
        var row = rules.Repo.GetById(id) ?? throw new InvalidOperationException("规则不存在");
        foreach (var old in items.Repo.GetList(i => i.RuleId == id))
            items.Repo.Delete(old);
        rules.Repo.Delete(row);
    }

    void SaveItems(Guid ruleId, List<OaConstraintRuleItemEntity>? ruleItems)
    {
        if (ruleItems == null) return;
        if (ruleItems.Count > 200) throw new InvalidOperationException("规则项至多 200");
        foreach (var it in ruleItems)
        {
            it.Id = Guid.CreateVersion7();
            it.RuleId = ruleId;
            items.Repo.Insert(it);
        }
    }

    static void Validate(OaConstraintRuleEntity rule)
    {
        if (string.IsNullOrWhiteSpace(rule.Code) || rule.Code.Any(char.IsWhiteSpace))
            throw new InvalidOperationException("编码非法");
        if (rule.MaxCount < 0) throw new InvalidOperationException("MaxCount 无效");
        if (rule.RuleType == OaConstraintRuleTypes.Dsd &&
            rule.ViolationMode == OaConstraintViolationModes.RequireApproval)
            throw new InvalidOperationException("DSD 不能 RequireApproval");
    }

    static object ToDto(OaConstraintRuleEntity r, List<OaConstraintRuleItemEntity> its) => new
    {
        r.Id,
        r.Code,
        r.Name,
        r.RuleType,
        r.ViolationMode,
        r.Priority,
        r.Status,
        r.MaxCount,
        r.Remark,
        r.CreateTime,
        r.UpdateTime,
        Items = its
    };
}
