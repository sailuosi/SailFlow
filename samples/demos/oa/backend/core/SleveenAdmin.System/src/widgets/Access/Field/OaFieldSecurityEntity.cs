using mooSQL.data;

namespace SleveenAdmin.System.Access.Field;

[SooTable(Name = "Oa_FieldSecurityRule", Caption = "字段安全规则", Type = DBTableType.Table)]
public class OaFieldSecurityRuleEntity
{
    [SooColumn(Name = "Fs_Id", IsPrimaryKey = true, Caption = "主键")]
    public Guid Id { get; set; }

    /// <summary>User / Duty / PostType</summary>
    [SooColumn(Name = "Fs_TargetKind", Length = 32, CanBeNull = false, Caption = "目标类型")]
    public string TargetKind { get; set; } = "User";

    [SooColumn(Name = "Fs_TargetId", CanBeNull = true, Caption = "目标Id")]
    public Guid? TargetId { get; set; }

    [SooColumn(Name = "Fs_TargetCode", Length = 128, CanBeNull = true, Caption = "目标编码")]
    public string? TargetCode { get; set; }

    [SooColumn(Name = "Fs_EntityCode", Length = 64, CanBeNull = false, Caption = "实体码")]
    public string EntityCode { get; set; } = "";

    [SooColumn(Name = "Fs_FieldName", Length = 64, CanBeNull = false, Caption = "字段名")]
    public string FieldName { get; set; } = "";

    /// <summary>None / Hidden / FullMask / PartialMask / Hash / Redact</summary>
    [SooColumn(Name = "Fs_ReadStrategy", Length = 32, CanBeNull = false, Caption = "读取策略")]
    public string ReadStrategy { get; set; } = "FullMask";

    [SooColumn(Name = "Fs_Writable", Caption = "可否改写")]
    public bool Writable { get; set; }

    [SooColumn(Name = "Fs_PartialKeepLeft", Caption = "部分脱敏保留左")]
    public int PartialKeepLeft { get; set; }

    [SooColumn(Name = "Fs_PartialKeepRight", Caption = "部分脱敏保留右")]
    public int PartialKeepRight { get; set; }

    [SooColumn(Name = "Fs_RedactText", Length = 100, CanBeNull = true, Caption = "固定替换文本")]
    public string? RedactText { get; set; }

    [SooColumn(Name = "Fs_Status", Length = 16, CanBeNull = false, Caption = "状态")]
    public string Status { get; set; } = "Active";

    [SooColumn(Name = "Fs_CreateTime", Caption = "创建时间")]
    public DateTime CreateTime { get; set; }
}

public static class OaFieldEntityCatalog
{
    public static IReadOnlyList<(string Code, string[] Fields)> All { get; } =
    [
        ("identity.user", ["Account", "RealName", "Phone", "Email", "Password"]),
        ("crm.account", ["Name", "Phone", "Mobile", "Email", "Address", "OwnerName"])
    ];

    public static bool IsKnown(string entity, string field) =>
        All.Any(e => string.Equals(e.Code, entity, StringComparison.OrdinalIgnoreCase) &&
                     e.Fields.Any(f => string.Equals(f, field, StringComparison.OrdinalIgnoreCase)));
}
