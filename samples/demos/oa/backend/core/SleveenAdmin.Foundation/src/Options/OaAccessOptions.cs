namespace SleveenAdmin.Foundation.Options;

/// <summary>OA Access 五能力开关（访问策略 / 约束 / 字段安全 / 授权申请）。</summary>
public sealed class OaAccessOptions
{
    public const string SectionName = "OaAccess";

    public bool AccessPolicyEnabled { get; set; } = true;

    public bool ConstraintEnabled { get; set; } = true;

    public bool FieldSecurityEnabled { get; set; } = true;

    public bool PermissionRequestEnabled { get; set; } = true;

    /// <summary>条件求值时区（IANA 名或 Windows 名均可尝试）。</summary>
    public string ConditionTimeZone { get; set; } = "Asia/Shanghai";
}
