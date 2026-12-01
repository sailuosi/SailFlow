using sailflow.biz.Assignee;

namespace sailflow.engine.tests;

/// <summary>内存假图：单位键与部门键分空间，供 OrgRelative O1–O11。</summary>
public sealed class FakeOrgDutyGraph : IOrgDutyGraph
{
    public Dictionary<string, string> UserPrimaryUnit { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> UserPrimaryDept { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> UnitParent { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> DeptParent { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> UnitChildren { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> DeptChildren { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> UnitLeaderMap { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> UnitChargeMap { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> DeptLeaderMap { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> DeptChargeMap { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> DeptToUnit { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> UserPositions { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> PositionSuperiors { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> PositionHolders { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>探测：记录调用的原语名。</summary>
    public List<string> Calls { get; } = new();

    public string? PrimaryUnit(string userId)
    {
        Calls.Add(nameof(PrimaryUnit));
        return UserPrimaryUnit.TryGetValue(userId, out var v) ? v : null;
    }

    public string? ParentUnit(string unitId)
    {
        Calls.Add(nameof(ParentUnit));
        return UnitParent.TryGetValue(unitId, out var v) ? v : null;
    }

    public IReadOnlyList<string> ChildUnits(string unitId)
    {
        Calls.Add(nameof(ChildUnits));
        return UnitChildren.TryGetValue(unitId, out var list) ? list : Array.Empty<string>();
    }

    public IReadOnlyList<string> UnitLeaders(string unitId)
    {
        Calls.Add(nameof(UnitLeaders));
        return UnitLeaderMap.TryGetValue(unitId, out var list) ? list : Array.Empty<string>();
    }

    public IReadOnlyList<string> UnitChargeLeaders(string unitId)
    {
        Calls.Add(nameof(UnitChargeLeaders));
        return UnitChargeMap.TryGetValue(unitId, out var list) ? list : Array.Empty<string>();
    }

    public string? PrimaryDept(string userId)
    {
        Calls.Add(nameof(PrimaryDept));
        return UserPrimaryDept.TryGetValue(userId, out var v) ? v : null;
    }

    public string? ParentDept(string deptId)
    {
        Calls.Add(nameof(ParentDept));
        return DeptParent.TryGetValue(deptId, out var v) ? v : null;
    }

    public IReadOnlyList<string> ChildDepts(string deptId)
    {
        Calls.Add(nameof(ChildDepts));
        return DeptChildren.TryGetValue(deptId, out var list) ? list : Array.Empty<string>();
    }

    public IReadOnlyList<string> DeptLeaders(string deptId)
    {
        Calls.Add(nameof(DeptLeaders));
        return DeptLeaderMap.TryGetValue(deptId, out var list) ? list : Array.Empty<string>();
    }

    public IReadOnlyList<string> DeptChargeLeaders(string deptId)
    {
        Calls.Add(nameof(DeptChargeLeaders));
        return DeptChargeMap.TryGetValue(deptId, out var list) ? list : Array.Empty<string>();
    }

    public string? UnitOfDept(string deptId)
    {
        Calls.Add(nameof(UnitOfDept));
        return DeptToUnit.TryGetValue(deptId, out var v) ? v : null;
    }

    public IReadOnlyList<string> Positions(string userId)
    {
        Calls.Add(nameof(Positions));
        return UserPositions.TryGetValue(userId, out var list) ? list : Array.Empty<string>();
    }

    public IReadOnlyList<string> SuperiorPositions(string positionId)
    {
        Calls.Add(nameof(SuperiorPositions));
        return PositionSuperiors.TryGetValue(positionId, out var list) ? list : Array.Empty<string>();
    }

    public IReadOnlyList<string> Holders(string positionId)
    {
        Calls.Add(nameof(Holders));
        return PositionHolders.TryGetValue(positionId, out var list) ? list : Array.Empty<string>();
    }

    /// <summary>标准样例图：U1 下有 D1；锚点 starter 有单位 U1+部门 D1。</summary>
    public static FakeOrgDutyGraph Standard()
    {
        var g = new FakeOrgDutyGraph();
        g.UserPrimaryUnit["starter"] = "U1";
        g.UserPrimaryDept["starter"] = "D1";
        g.UserPrimaryUnit["actor"] = "U1";
        g.UserPrimaryDept["actor"] = "D1";
        g.UserPrimaryUnit["formUser"] = "U1";
        g.UserPrimaryDept["formUser"] = "D1";
        g.UserPrimaryUnit["unitOnly"] = "U1";
        // unitOnly 无部门

        g.UnitParent["U1"] = "U0";
        g.DeptParent["D1"] = "D0";
        g.DeptToUnit["D1"] = "U1";
        g.DeptToUnit["D0"] = "U1";
        g.UnitChildren["U1"] = new List<string> { "U1a" };
        g.DeptChildren["D1"] = new List<string> { "D1a" };

        g.UnitLeaderMap["U1"] = new List<string> { "ul1" };
        g.UnitChargeMap["U1"] = new List<string> { "uc1" };
        g.UnitLeaderMap["U0"] = new List<string> { "ul0" };
        g.UnitChargeMap["U0"] = new List<string> { "uc0" };
        g.UnitLeaderMap["U1a"] = new List<string> { "ul1a" };

        g.DeptLeaderMap["D1"] = new List<string> { "dl1" };
        g.DeptChargeMap["D1"] = new List<string> { "dc1" };
        g.DeptLeaderMap["D0"] = new List<string> { "dl0" };
        g.DeptChargeMap["D0"] = new List<string> { "dc0" };
        g.DeptLeaderMap["D1a"] = new List<string> { "dl1a" };

        g.UserPositions["starter"] = new List<string> { "P1" };
        g.PositionSuperiors["P1"] = new List<string> { "P0" };
        g.PositionHolders["P1"] = new List<string> { "starter", "peer1" };
        g.PositionHolders["P0"] = new List<string> { "boss1" };
        g.PositionHolders["JOB_FINANCE"] = new List<string> { "fin1", "finOther" };
        g.UserPrimaryUnit["fin1"] = "U1";
        g.UserPrimaryDept["fin1"] = "D1";
        g.UserPrimaryUnit["finOther"] = "U9";
        g.UserPrimaryDept["finOther"] = "D9";

        return g;
    }
}
