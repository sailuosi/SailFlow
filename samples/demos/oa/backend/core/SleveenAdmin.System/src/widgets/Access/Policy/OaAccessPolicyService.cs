using System.Text.Json;
using Microsoft.Extensions.Logging;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.System.Access.Policy;

[Scoped]
public sealed class OaAccessPolicyService(
    MooRepository<OaAccessPolicyEntity> repo,
    ILogger<OaAccessPolicyService> logger)
{
    static readonly object CacheLock = new();
    static List<OaAccessPolicyEntity>? _cache;
    static DateTime _cacheAt = DateTime.MinValue;
    static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    public IReadOnlyList<OaAccessPolicyEntity> List()
    {
        try
        {
            return repo.Repo.GetList(_ => true).OrderBy(x => x.Priority).ThenBy(x => x.Code).ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Access policy list failed");
            return [];
        }
    }

    public OaAccessPolicyEntity? Get(Guid id) => repo.Repo.GetById(id);

    public IReadOnlyList<OaAccessPolicyEntity> GetActiveCached()
    {
        lock (CacheLock)
        {
            if (_cache != null && DateTime.UtcNow - _cacheAt < CacheTtl)
                return _cache;
        }

        List<OaAccessPolicyEntity> list;
        try
        {
            var now = DateTime.Now;
            list = repo.Repo.GetList(x => x.Status == OaAccessPolicyStatuses.Active)
                .Where(x => (x.EffectiveFrom == null || x.EffectiveFrom <= now) &&
                            (x.EffectiveTo == null || x.EffectiveTo >= now))
                .OrderBy(x => x.Priority).ThenBy(x => x.Code)
                .ToList();
        }
        catch (Exception ex)
        {
            // 表未建或查询失败时放行，避免拖死请求线程
            logger.LogWarning(ex, "Access policy load failed; treating as empty");
            list = [];
        }

        lock (CacheLock)
        {
            _cache = list;
            _cacheAt = DateTime.UtcNow;
        }
        return list;
    }

    public void InvalidateCache()
    {
        lock (CacheLock)
        {
            _cache = null;
            _cacheAt = DateTime.MinValue;
        }
    }

    public Guid Create(OaAccessPolicyEntity input, IReadOnlyDictionary<string, string>? actorAttrs)
    {
        ValidateCode(input.Code);
        if (repo.Repo.GetList(x => x.Code == input.Code).Count > 0)
            throw new InvalidOperationException("策略编码已存在");

        input.Id = Guid.CreateVersion7();
        input.Action = OaAccessPolicyActions.LogOnly;
        input.Status = OaAccessPolicyStatuses.Active;
        input.Priority = input.Priority;
        input.CreateTime = DateTime.Now;
        input.ConditionGroupsJson = NormalizeGroups(input.ConditionGroupsJson);
        EnsureNotSelfLock(input, actorAttrs);
        repo.Repo.Insert(input);
        InvalidateCache();
        return input.Id;
    }

    public void Update(Guid id, OaAccessPolicyEntity input, IReadOnlyDictionary<string, string>? actorAttrs)
    {
        var row = repo.Repo.GetById(id) ?? throw new InvalidOperationException("策略不存在");
        if (!string.Equals(row.Code, input.Code, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("编码创建后不可改");
        row.Name = input.Name;
        row.Priority = input.Priority;
        row.EffectiveFrom = input.EffectiveFrom;
        row.EffectiveTo = input.EffectiveTo;
        row.ConditionGroupsJson = NormalizeGroups(input.ConditionGroupsJson);
        row.Remark = input.Remark;
        row.UpdateTime = DateTime.Now;
        EnsureNotSelfLock(row, actorAttrs);
        repo.Repo.Update(row);
        InvalidateCache();
    }

    public void SetAction(Guid id, string action, IReadOnlyDictionary<string, string>? actorAttrs)
    {
        if (action is not (OaAccessPolicyActions.Deny or OaAccessPolicyActions.Allow or OaAccessPolicyActions.LogOnly))
            throw new InvalidOperationException("非法动作");
        var row = repo.Repo.GetById(id) ?? throw new InvalidOperationException("策略不存在");
        row.Action = action;
        row.UpdateTime = DateTime.Now;
        EnsureNotSelfLock(row, actorAttrs);
        repo.Repo.Update(row);
        InvalidateCache();
    }

    public void SetStatus(Guid id, string status, IReadOnlyDictionary<string, string>? actorAttrs)
    {
        if (status is not (OaAccessPolicyStatuses.Active or OaAccessPolicyStatuses.Disabled))
            throw new InvalidOperationException("非法状态");
        var row = repo.Repo.GetById(id) ?? throw new InvalidOperationException("策略不存在");
        row.Status = status;
        row.UpdateTime = DateTime.Now;
        EnsureNotSelfLock(row, actorAttrs);
        repo.Repo.Update(row);
        InvalidateCache();
    }

    public void Delete(Guid id)
    {
        var row = repo.Repo.GetById(id) ?? throw new InvalidOperationException("策略不存在");
        repo.Repo.Delete(row);
        InvalidateCache();
    }

    public object Trial(OaAccessPolicyEntity? draft, Guid? policyId, IReadOnlyDictionary<string, string> attrs)
    {
        OaAccessPolicyEntity policy;
        if (policyId is Guid pid)
            policy = repo.Repo.GetById(pid) ?? throw new InvalidOperationException("策略不存在");
        else if (draft != null)
            policy = draft;
        else
            throw new InvalidOperationException("缺少策略");

        var groups = OaAccessConditionEngine.ParseGroups(policy.ConditionGroupsJson);
        var hit = OaAccessConditionEngine.Evaluate(groups, attrs);
        return new
        {
            hit,
            action = hit ? policy.Action : null,
            groups = groups.Select((g, i) => new
            {
                index = i,
                groupHit = g.Conditions.Count > 0 && g.Conditions.All(c => OaAccessConditionEngine.Match(c, attrs)),
                conditions = g.Conditions.Select(c => new
                {
                    c.Attr,
                    c.Op,
                    c.Value,
                    match = OaAccessConditionEngine.Match(c, attrs)
                })
            })
        };
    }

    public string? EvaluateRequest(IReadOnlyDictionary<string, string> attrs, out string? hitCode)
    {
        hitCode = null;
        try
        {
            string? denyCode = null;
            foreach (var p in GetActiveCached())
            {
                var groups = OaAccessConditionEngine.ParseGroups(p.ConditionGroupsJson);
                if (!OaAccessConditionEngine.Evaluate(groups, attrs)) continue;
                hitCode = p.Code;
                if (p.Action == OaAccessPolicyActions.Allow)
                    return null;
                if (p.Action == OaAccessPolicyActions.LogOnly)
                {
                    logger.LogInformation("Access policy LogOnly hit: {Code} path={Path}", p.Code, attrs.GetValueOrDefault("resource.path"));
                    continue;
                }
                if (p.Action == OaAccessPolicyActions.Deny)
                {
                    denyCode ??= p.Code;
                }
            }
            return denyCode;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Access policy evaluation failed; allowing request");
            return null;
        }
    }

    void EnsureNotSelfLock(OaAccessPolicyEntity row, IReadOnlyDictionary<string, string>? actorAttrs)
    {
        if (actorAttrs == null) return;
        if (row.Status != OaAccessPolicyStatuses.Active) return;
        if (row.Action != OaAccessPolicyActions.Deny) return;
        var now = DateTime.Now;
        if (row.EffectiveFrom != null && row.EffectiveFrom > now) return;
        if (row.EffectiveTo != null && row.EffectiveTo < now) return;

        var groups = OaAccessConditionEngine.ParseGroups(row.ConditionGroupsJson);
        if (!OaAccessConditionEngine.Evaluate(groups, actorAttrs)) return;

        var path = actorAttrs.GetValueOrDefault("resource.path") ?? "";
        if (path.Contains("/api/oa-access/policies", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("防自锁：该拒绝策略会拦截当前操作者的策略管理请求");
    }

    static void ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Any(char.IsWhiteSpace))
            throw new InvalidOperationException("编码不能为空或含空白");
    }

    static string? NormalizeGroups(string? json)
    {
        var groups = OaAccessConditionEngine.ParseGroups(json);
        if (groups.Count > 20) throw new InvalidOperationException("条件组至多 20 个");
        var total = groups.Sum(g => g.Conditions.Count);
        if (total > 100) throw new InvalidOperationException("条件至多 100 条");
        return JsonSerializer.Serialize(groups);
    }
}
