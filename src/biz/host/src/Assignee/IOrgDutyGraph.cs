namespace sailflow.biz.Assignee;

/// <summary>
/// 单位 / 部门 / 岗位取数原语（biz 抽象；宿主实现）。
/// 用户键 = R3 用户编码；单位/部门/岗位键为宿主业务 Id（不透明字符串）。
/// </summary>
public interface IOrgDutyGraph
{
    // ---- 单位 ----
    /// <summary>人的主单位（0～1）。</summary>
    string? PrimaryUnit(string userId);

    /// <summary>上级单位（0～1）。</summary>
    string? ParentUnit(string unitId);

    /// <summary>下级单位（0～N）。</summary>
    IReadOnlyList<string> ChildUnits(string unitId);

    /// <summary>单位领导。</summary>
    IReadOnlyList<string> UnitLeaders(string unitId);

    /// <summary>单位分管领导。</summary>
    IReadOnlyList<string> UnitChargeLeaders(string unitId);

    // ---- 部门 ----
    /// <summary>人的主部门（0～1）。</summary>
    string? PrimaryDept(string userId);

    /// <summary>上级部门（0～1）。</summary>
    string? ParentDept(string deptId);

    /// <summary>下级部门（0～N）。</summary>
    IReadOnlyList<string> ChildDepts(string deptId);

    /// <summary>部门领导。</summary>
    IReadOnlyList<string> DeptLeaders(string deptId);

    /// <summary>部门分管领导。</summary>
    IReadOnlyList<string> DeptChargeLeaders(string deptId);

    /// <summary>部门所属单位（展示用，0～1）。</summary>
    string? UnitOfDept(string deptId);

    // ---- 岗位 ----
    /// <summary>人的岗位键列表。</summary>
    IReadOnlyList<string> Positions(string userId);

    /// <summary>上级岗位键列表。</summary>
    IReadOnlyList<string> SuperiorPositions(string positionId);

    /// <summary>岗位任职人。</summary>
    IReadOnlyList<string> Holders(string positionId);
}
