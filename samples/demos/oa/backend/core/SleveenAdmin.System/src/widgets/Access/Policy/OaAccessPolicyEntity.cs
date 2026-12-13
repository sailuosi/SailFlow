using mooSQL.data;

namespace SleveenAdmin.System.Access.Policy;

/// <summary>访问策略（与持权无关的入口控制）。</summary>
[SooTable(Name = "Oa_AccessPolicy", Caption = "访问策略", Type = DBTableType.Table)]
public class OaAccessPolicyEntity
{
    [SooColumn(Name = "Ap_Id", IsPrimaryKey = true, Caption = "主键")]
    public Guid Id { get; set; }

    [SooColumn(Name = "Ap_Code", Length = 64, CanBeNull = false, Caption = "策略编码")]
    public string Code { get; set; } = "";

    [SooColumn(Name = "Ap_Name", Length = 128, CanBeNull = true, Caption = "显示名")]
    public string? Name { get; set; }

    [SooColumn(Name = "Ap_Priority", Caption = "优先级(越小越先)")]
    public int Priority { get; set; }

    /// <summary>Deny / Allow / LogOnly</summary>
    [SooColumn(Name = "Ap_Action", Length = 16, CanBeNull = false, Caption = "动作")]
    public string Action { get; set; } = OaAccessPolicyActions.LogOnly;

    /// <summary>Active / Disabled</summary>
    [SooColumn(Name = "Ap_Status", Length = 16, CanBeNull = false, Caption = "状态")]
    public string Status { get; set; } = OaAccessPolicyStatuses.Active;

    [SooColumn(Name = "Ap_EffectiveFrom", CanBeNull = true, Caption = "生效时间")]
    public DateTime? EffectiveFrom { get; set; }

    [SooColumn(Name = "Ap_EffectiveTo", CanBeNull = true, Caption = "失效时间")]
    public DateTime? EffectiveTo { get; set; }

    /// <summary>条件组 JSON：[{ "conditions":[{ "attr","op","value" }] }] 组内 AND、组间 OR。</summary>
    [SooColumn(Name = "Ap_ConditionGroupsJson", Length = 4000, CanBeNull = true, Caption = "条件组JSON")]
    public string? ConditionGroupsJson { get; set; }

    [SooColumn(Name = "Ap_Remark", Length = 256, CanBeNull = true, Caption = "备注")]
    public string? Remark { get; set; }

    [SooColumn(Name = "Ap_CreateTime", Caption = "创建时间")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "Ap_UpdateTime", CanBeNull = true, Caption = "更新时间")]
    public DateTime? UpdateTime { get; set; }
}

public static class OaAccessPolicyActions
{
    public const string Deny = "Deny";
    public const string Allow = "Allow";
    public const string LogOnly = "LogOnly";
}

public static class OaAccessPolicyStatuses
{
    public const string Active = "Active";
    public const string Disabled = "Disabled";
}
