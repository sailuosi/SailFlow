using System.Diagnostics;
using sailflow.utils;

namespace sailflow.assignee;

/// <summary>按 Type:string 注册；后写覆盖前者（业务可覆写内置）。R9：同码覆盖强制可观测。</summary>
public class AssigneeCapabilityRegistry
{
    private readonly Dictionary<string, IAssigneeResolver> _resolvers =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, IActivityLeaveJudge> _judges =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _overriddenResolvers =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _overriddenJudges =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, string> _resolverImplNames =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, string> _judgeImplNames =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>注册时旁路覆盖的 ApplicableRoles；缺省则读 Resolver 属性。</summary>
    private readonly Dictionary<string, int[]?> _resolverRoleLimits =
        new(StringComparer.OrdinalIgnoreCase);

    public void Register(IAssigneeResolver resolver)
        => Register(resolver, applicableRoles: null, useExplicitRoles: false);

    /// <summary>注册并显式指定适用办理角色；null/空 = 全角色。</summary>
    public void Register(IAssigneeResolver resolver, params int[]? applicableRoles)
        => Register(resolver, applicableRoles, useExplicitRoles: true);

    void Register(IAssigneeResolver resolver, int[]? applicableRoles, bool useExplicitRoles)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        if (string.IsNullOrWhiteSpace(resolver.Type))
            throw new ArgumentException("IAssigneeResolver.Type is required.", nameof(resolver));

        var type = resolver.Type.Trim();
        var impl = resolver.GetType().FullName ?? resolver.GetType().Name;
        if (_resolvers.TryGetValue(type, out var prev) && prev != null)
        {
            _overriddenResolvers.Add(type);
            var prevName = prev.GetType().FullName ?? prev.GetType().Name;
            Trace.TraceWarning(
                "[Assignee] Resolve Type '{0}' overridden: {1} -> {2}",
                type, prevName, impl);
            Debug.WriteLine($"[Assignee] Resolve Type '{type}' overridden: {prevName} -> {impl}");
        }

        _resolvers[type] = resolver;
        _resolverImplNames[type] = impl;
        if (useExplicitRoles)
            _resolverRoleLimits[type] = NormalizeRoleLimit(applicableRoles);
        else
            _resolverRoleLimits.Remove(type);
    }

    public void Register(IActivityLeaveJudge judge)
    {
        ArgumentNullException.ThrowIfNull(judge);
        if (string.IsNullOrWhiteSpace(judge.Type))
            throw new ArgumentException("IActivityLeaveJudge.Type is required.", nameof(judge));

        var type = judge.Type.Trim();
        var impl = judge.GetType().FullName ?? judge.GetType().Name;
        if (_judges.TryGetValue(type, out var prev) && prev != null)
        {
            _overriddenJudges.Add(type);
            var prevName = prev.GetType().FullName ?? prev.GetType().Name;
            Trace.TraceWarning(
                "[Assignee] Leave Type '{0}' overridden: {1} -> {2}",
                type, prevName, impl);
            Debug.WriteLine($"[Assignee] Leave Type '{type}' overridden: {prevName} -> {impl}");
        }

        _judges[type] = judge;
        _judgeImplNames[type] = impl;
    }

    public bool IsResolverOverridden(string type) =>
        !string.IsNullOrWhiteSpace(type) && _overriddenResolvers.Contains(type);

    public bool IsLeaveJudgeOverridden(string type) =>
        !string.IsNullOrWhiteSpace(type) && _overriddenJudges.Contains(type);

    public string? GetResolverImplementationName(string type) =>
        _resolverImplNames.TryGetValue(type ?? "", out var n) ? n : null;

    public string? GetLeaveJudgeImplementationName(string type) =>
        _judgeImplNames.TryGetValue(type ?? "", out var n) ? n : null;

    public bool TryGetResolver(string type, out IAssigneeResolver? resolver)
        => TryGetResolver(type, targetRole: null, out resolver);

    /// <summary>
    /// 按 Type + 目标办理角色取 Resolver；不适用该席则视为未注册。
    /// <paramref name="targetRole"/> null 按主办(0)。
    /// </summary>
    public bool TryGetResolver(string type, int? targetRole, out IAssigneeResolver? resolver)
    {
        resolver = null;
        if (string.IsNullOrWhiteSpace(type))
            return false;

        if (!_resolvers.TryGetValue(type, out resolver) || resolver == null)
            return false;

        if (!AppliesToRole(type, resolver, targetRole))
        {
            resolver = null;
            return false;
        }

        return true;
    }

    public bool AppliesToRole(string type, IAssigneeResolver resolver, int? targetRole)
    {
        var role = targetRole ?? (int)AssigneeRoleEnum.Host;
        IReadOnlyList<int>? limit = null;
        if (!string.IsNullOrWhiteSpace(type)
            && _resolverRoleLimits.TryGetValue(type.Trim(), out var stored))
            limit = stored;
        limit ??= resolver?.ApplicableRoles;
        if (limit == null || limit.Count == 0)
            return true;
        for (var i = 0; i < limit.Count; i++)
        {
            if (limit[i] == role)
                return true;
        }
        return false;
    }

    static int[]? NormalizeRoleLimit(int[]? roles)
    {
        if (roles == null || roles.Length == 0)
            return Array.Empty<int>(); // 显式空 = 全角色（与属性 null 同语义：Register(r, roles: null) 传 useExplicit 时）
        // 显式 params 空数组：Register(r) with useExplicitRoles true and null → Empty means all
        // Actually plan: null/empty = all roles. So empty array = all.
        return roles.Distinct().ToArray();
    }

    public bool TryGetLeaveJudge(string type, out IActivityLeaveJudge? judge)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            judge = null;
            return false;
        }

        return _judges.TryGetValue(type, out judge);
    }

    public IAssigneeResolver GetResolver(string type)
    {
        if (TryGetResolver(type, out var resolver) && resolver != null)
            return resolver;
        throw new InvalidOperationException($"No IAssigneeResolver registered for type '{type}'.");
    }

    public IActivityLeaveJudge GetLeaveJudge(string type)
    {
        if (TryGetLeaveJudge(type, out var judge) && judge != null)
            return judge;
        throw new InvalidOperationException($"No IActivityLeaveJudge registered for type '{type}'.");
    }

    public IReadOnlyCollection<string> ResolverTypes => _resolvers.Keys.ToList();
    public IReadOnlyCollection<string> LeaveJudgeTypes => _judges.Keys.ToList();
}
