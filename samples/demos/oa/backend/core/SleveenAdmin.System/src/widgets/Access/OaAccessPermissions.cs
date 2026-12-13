using SleveenAdmin.Foundation.Access;

namespace SleveenAdmin.System.Access;

/// <summary>兼容别名 → <see cref="OaAccessPermissionCodes"/>。</summary>
public static class OaAccessPermissions
{
    public const string PermissionsView = OaAccessPermissionCodes.PermissionsView;

    public const string PoliciesView = OaAccessPermissionCodes.PoliciesView;
    public const string PoliciesEdit = OaAccessPermissionCodes.PoliciesEdit;
    public const string PoliciesDelete = OaAccessPermissionCodes.PoliciesDelete;
    public const string PoliciesTrial = OaAccessPermissionCodes.PoliciesTrial;

    public const string ConstraintsView = OaAccessPermissionCodes.ConstraintsView;
    public const string ConstraintsEdit = OaAccessPermissionCodes.ConstraintsEdit;
    public const string ConstraintsDelete = OaAccessPermissionCodes.ConstraintsDelete;

    public const string FieldsView = OaAccessPermissionCodes.FieldsView;
    public const string FieldsEdit = OaAccessPermissionCodes.FieldsEdit;
    public const string FieldsDelete = OaAccessPermissionCodes.FieldsDelete;

    public const string PermRequestsView = OaAccessPermissionCodes.PermRequestsView;
    public const string PermRequestsEdit = OaAccessPermissionCodes.PermRequestsEdit;
}
