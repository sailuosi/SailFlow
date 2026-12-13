namespace SleveenAdmin.Foundation.Access;

/// <summary>Access 管理面权限码（菜单种子须同源）。</summary>
public static class OaAccessPermissionCodes
{
    public const string PermissionsView = "oa.access.permissions.view";

    public const string PoliciesView = "oa.access.policies.view";
    public const string PoliciesEdit = "oa.access.policies.edit";
    public const string PoliciesDelete = "oa.access.policies.delete";
    public const string PoliciesTrial = "oa.access.policies.trial";

    public const string ConstraintsView = "oa.access.constraints.view";
    public const string ConstraintsEdit = "oa.access.constraints.edit";
    public const string ConstraintsDelete = "oa.access.constraints.delete";

    public const string FieldsView = "oa.access.fields.view";
    public const string FieldsEdit = "oa.access.fields.edit";
    public const string FieldsDelete = "oa.access.fields.delete";

    public const string PermRequestsView = "oa.access.permRequests.view";
    public const string PermRequestsEdit = "oa.access.permRequests.edit";
}
