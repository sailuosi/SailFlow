namespace sailflow.biz.Assignee;

/// <summary>OrgRelative 规则算法结果（用户列表 + 落到的单位/部门键）。</summary>
public sealed class OrgRelativeHit
{
    public IReadOnlyList<string> UserIds { get; init; } = Array.Empty<string>();

    /// <summary>单位系落到的单位键；部门系可为 UnitOfDept；岗位系可选主单位。</summary>
    public string? UnitId { get; init; }

    /// <summary>部门系落到的部门键（仅算人图；写入 Group 须 dualWrite）。</summary>
    public string? DeptId { get; init; }
}

/// <summary>
/// 相对锚点人 U 的规则算法（无 SQL）。无主单位/主部门 → 空列表，不互串。
/// </summary>
public static class OrgRelativeCatalog
{
    public static OrgRelativeHit Apply(
        IOrgDutyGraph graph,
        string anchorUserId,
        string rule,
        string? jobId = null,
        int up = 1)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (string.IsNullOrWhiteSpace(anchorUserId))
            return Empty();

        var normalized = OrgRelativeRules.Normalize(rule);
        if (normalized == null)
            return Empty();

        var u = anchorUserId.Trim();
        up = up < 1 ? 1 : up;

        return normalized switch
        {
            OrgRelativeRules.Self => new OrgRelativeHit
            {
                UserIds = new[] { u },
                UnitId = graph.PrimaryUnit(u)
            },

            OrgRelativeRules.UnitLeader => UnitLeadersAt(graph, graph.PrimaryUnit(u)),
            OrgRelativeRules.UnitChargeLeader => UnitChargeAt(graph, graph.PrimaryUnit(u)),
            OrgRelativeRules.ParentUnitLeader => UnitLeadersAt(graph, ClimbUnit(graph, graph.PrimaryUnit(u), up)),
            OrgRelativeRules.ParentUnitChargeLeader => UnitChargeAt(graph, ClimbUnit(graph, graph.PrimaryUnit(u), up)),
            OrgRelativeRules.ChildUnitLeaders => ChildUnitLeaders(graph, graph.PrimaryUnit(u)),
            OrgRelativeRules.UnitJob => UnitJobHolders(graph, graph.PrimaryUnit(u), jobId),
            OrgRelativeRules.ParentUnitJob => UnitJobHolders(graph, ClimbUnit(graph, graph.PrimaryUnit(u), up), jobId),

            OrgRelativeRules.DeptLeader => DeptLeadersAt(graph, graph.PrimaryDept(u)),
            OrgRelativeRules.DeptChargeLeader => DeptChargeAt(graph, graph.PrimaryDept(u)),
            OrgRelativeRules.ParentDeptLeader => DeptLeadersAt(graph, ClimbDept(graph, graph.PrimaryDept(u), up)),
            OrgRelativeRules.ParentDeptChargeLeader => DeptChargeAt(graph, ClimbDept(graph, graph.PrimaryDept(u), up)),
            OrgRelativeRules.ChildDeptLeaders => ChildDeptLeaders(graph, graph.PrimaryDept(u)),
            OrgRelativeRules.DeptJob => DeptJobHolders(graph, graph.PrimaryDept(u), jobId),
            OrgRelativeRules.ParentDeptJob => DeptJobHolders(graph, ClimbDept(graph, graph.PrimaryDept(u), up), jobId),

            OrgRelativeRules.PositionPeers => PositionPeers(graph, u),
            OrgRelativeRules.SuperiorPosition => SuperiorHolders(graph, u),

            _ => Empty()
        };
    }

    static OrgRelativeHit Empty() => new();

    static string? ClimbUnit(IOrgDutyGraph graph, string? unitId, int up)
    {
        var cur = unitId;
        for (var i = 0; i < up && !string.IsNullOrEmpty(cur); i++)
            cur = graph.ParentUnit(cur!);
        return cur;
    }

    static string? ClimbDept(IOrgDutyGraph graph, string? deptId, int up)
    {
        var cur = deptId;
        for (var i = 0; i < up && !string.IsNullOrEmpty(cur); i++)
            cur = graph.ParentDept(cur!);
        return cur;
    }

    static OrgRelativeHit UnitLeadersAt(IOrgDutyGraph graph, string? unitId)
    {
        if (string.IsNullOrEmpty(unitId))
            return Empty();
        return new OrgRelativeHit
        {
            UserIds = Distinct(graph.UnitLeaders(unitId)),
            UnitId = unitId
        };
    }

    static OrgRelativeHit UnitChargeAt(IOrgDutyGraph graph, string? unitId)
    {
        if (string.IsNullOrEmpty(unitId))
            return Empty();
        return new OrgRelativeHit
        {
            UserIds = Distinct(graph.UnitChargeLeaders(unitId)),
            UnitId = unitId
        };
    }

    static OrgRelativeHit ChildUnitLeaders(IOrgDutyGraph graph, string? unitId)
    {
        if (string.IsNullOrEmpty(unitId))
            return Empty();
        var users = new List<string>();
        foreach (var child in graph.ChildUnits(unitId) ?? Array.Empty<string>())
        {
            if (string.IsNullOrEmpty(child)) continue;
            users.AddRange(graph.UnitLeaders(child) ?? Array.Empty<string>());
        }
        return new OrgRelativeHit { UserIds = Distinct(users), UnitId = unitId };
    }

    static OrgRelativeHit UnitJobHolders(IOrgDutyGraph graph, string? unitId, string? jobId)
    {
        if (string.IsNullOrEmpty(unitId) || string.IsNullOrWhiteSpace(jobId))
            return Empty();
        var holders = graph.Holders(jobId.Trim()) ?? Array.Empty<string>();
        var matched = holders
            .Where(h => !string.IsNullOrWhiteSpace(h)
                        && string.Equals(graph.PrimaryUnit(h.Trim()), unitId, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return new OrgRelativeHit { UserIds = Distinct(matched), UnitId = unitId };
    }

    static OrgRelativeHit DeptLeadersAt(IOrgDutyGraph graph, string? deptId)
    {
        if (string.IsNullOrEmpty(deptId))
            return Empty();
        return new OrgRelativeHit
        {
            UserIds = Distinct(graph.DeptLeaders(deptId)),
            DeptId = deptId,
            UnitId = graph.UnitOfDept(deptId)
        };
    }

    static OrgRelativeHit DeptChargeAt(IOrgDutyGraph graph, string? deptId)
    {
        if (string.IsNullOrEmpty(deptId))
            return Empty();
        return new OrgRelativeHit
        {
            UserIds = Distinct(graph.DeptChargeLeaders(deptId)),
            DeptId = deptId,
            UnitId = graph.UnitOfDept(deptId)
        };
    }

    static OrgRelativeHit ChildDeptLeaders(IOrgDutyGraph graph, string? deptId)
    {
        if (string.IsNullOrEmpty(deptId))
            return Empty();
        var users = new List<string>();
        foreach (var child in graph.ChildDepts(deptId) ?? Array.Empty<string>())
        {
            if (string.IsNullOrEmpty(child)) continue;
            users.AddRange(graph.DeptLeaders(child) ?? Array.Empty<string>());
        }
        return new OrgRelativeHit
        {
            UserIds = Distinct(users),
            DeptId = deptId,
            UnitId = graph.UnitOfDept(deptId)
        };
    }

    static OrgRelativeHit DeptJobHolders(IOrgDutyGraph graph, string? deptId, string? jobId)
    {
        if (string.IsNullOrEmpty(deptId) || string.IsNullOrWhiteSpace(jobId))
            return Empty();
        var holders = graph.Holders(jobId.Trim()) ?? Array.Empty<string>();
        var matched = holders
            .Where(h => !string.IsNullOrWhiteSpace(h)
                        && string.Equals(graph.PrimaryDept(h.Trim()), deptId, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return new OrgRelativeHit
        {
            UserIds = Distinct(matched),
            DeptId = deptId,
            UnitId = graph.UnitOfDept(deptId)
        };
    }

    static OrgRelativeHit PositionPeers(IOrgDutyGraph graph, string userId)
    {
        var users = new List<string>();
        foreach (var pos in graph.Positions(userId) ?? Array.Empty<string>())
        {
            if (string.IsNullOrEmpty(pos)) continue;
            users.AddRange(graph.Holders(pos) ?? Array.Empty<string>());
        }
        return new OrgRelativeHit
        {
            UserIds = Distinct(users),
            UnitId = graph.PrimaryUnit(userId)
        };
    }

    static OrgRelativeHit SuperiorHolders(IOrgDutyGraph graph, string userId)
    {
        var users = new List<string>();
        foreach (var pos in graph.Positions(userId) ?? Array.Empty<string>())
        {
            if (string.IsNullOrEmpty(pos)) continue;
            foreach (var sup in graph.SuperiorPositions(pos) ?? Array.Empty<string>())
            {
                if (string.IsNullOrEmpty(sup)) continue;
                users.AddRange(graph.Holders(sup) ?? Array.Empty<string>());
            }
        }
        return new OrgRelativeHit
        {
            UserIds = Distinct(users),
            UnitId = graph.PrimaryUnit(userId)
        };
    }

    static IReadOnlyList<string> Distinct(IEnumerable<string>? ids)
    {
        if (ids == null)
            return Array.Empty<string>();
        return ids
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
