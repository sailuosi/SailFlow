using SleveenAdmin.Sailflow.Entity;

namespace SleveenAdmin.Sailflow.Dto;

/// <summary>业务侧 List/Resolve/Start 入参。</summary>
public sealed class SailStartBindBizQuery
{
    public string? BizKey { get; set; }
    public string? OrgId { get; set; }
    /// <summary>匹配上下文：query 串 a=1&amp;b=2。</summary>
    public string? ContextQuery { get; set; }
    /// <summary>匹配上下文：对象形态（与 ContextQuery 合并，对象覆盖同名键）。</summary>
    public Dictionary<string, string>? Context { get; set; }

    public string? ProcessKey { get; set; }
    public Guid? BindId { get; set; }

    /// <summary>业务主键（CUSTOM 必填）。</summary>
    public string? BizPk { get; set; }
    /// <summary>同 BizPk / AppInstanceCode。</summary>
    public string? AppInstanceCode { get; set; }

    public Dictionary<string, string>? Conditions { get; set; }

    public string? StartUnitId { get; set; }
    public string? StartUnitCode { get; set; }
    public string? StartUnitName { get; set; }
    public int? Hurry { get; set; }
    public string? Tips { get; set; }
    public string? RowPara { get; set; }

    /// <summary>下一节点办理人（与 StartProcess 同形）。</summary>
    public Dictionary<string, List<SailStartBindPerformerDto>>? NextActivityPerformers { get; set; }
    public int? NextPerformerType { get; set; }
}

public sealed class SailStartBindPerformerDto
{
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public int? Weight { get; set; }
    public string? GroupId { get; set; }
    public string? GroupRole { get; set; }
    public string? UnitId { get; set; }
    public string? UnitCode { get; set; }
    public string? UnitName { get; set; }
}

/// <summary>ListForBiz 出参：边 + 解析结果。</summary>
public sealed class SailStartBindCandidate
{
    public Guid? Id { get; set; }
    public string BizKey { get; set; } = "";
    public string ProcessKey { get; set; } = "";
    public int SortNo { get; set; }
    public string OrgId { get; set; } = "";
    public string MatchQuery { get; set; } = "";
    public string Alias { get; set; } = "";
    public int Enabled { get; set; }
    public string DefaultStartParams { get; set; } = "";
    public string Tip { get; set; } = "";
    public string Description { get; set; } = "";
    public string Remark { get; set; } = "";

    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? ProcessName { get; set; }
    public bool Resolvable { get; set; }

    public static SailStartBindCandidate From(SailStartBindEntity e) => new()
    {
        Id = e.Id,
        BizKey = e.BizKey ?? "",
        ProcessKey = e.ProcessKey ?? "",
        SortNo = e.SortNo,
        OrgId = e.OrgId ?? "",
        MatchQuery = e.MatchQuery ?? "",
        Alias = e.Alias ?? "",
        Enabled = e.Enabled,
        DefaultStartParams = e.DefaultStartParams ?? "",
        Tip = e.Tip ?? "",
        Description = e.Description ?? "",
        Remark = e.Remark ?? ""
    };
}
