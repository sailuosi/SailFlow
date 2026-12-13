using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmPermissionService : BizServiceBase<BizSaCrmPermissionRow>
{
    public override string BizName => "Biz_Sa_CrmPermission";
    protected override string TableName => "Sa_CrmPermission";
    protected override string OidColumn => "Sa_CrmPermissionOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.UserName", "mtb.UserId"], input.Keyword.Trim());
    }

    public List<BizSaCrmPermissionRow> ListByBiz(int bizType, Guid bizOid)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmPermission as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .where("mtb.BizType", bizType).where("mtb.BizOID", bizOid)
            .orderBy("mtb.Level").query();
        return Db.toList<BizSaCrmPermissionRow>(dt);
    }

    public void EnsureOwner(int bizType, Guid bizOid, string userId, string? userName)
    {
        var existing = ListByBiz(bizType, bizOid)
            .FirstOrDefault(p => string.Equals(p.UserId, userId, StringComparison.OrdinalIgnoreCase)
                                 && (p.Level ?? 0) == CrmBizTypes.PermissionOwner);
        if (existing != null) return;
        SaveList([new BizSaCrmPermissionRow
        {
            BizType = bizType,
            BizOID = bizOid,
            UserId = userId,
            UserName = userName,
            Level = CrmBizTypes.PermissionOwner
        }]);
    }

    public void TransferOwner(int bizType, Guid bizOid, string? oldOwnerId, string newOwnerId, string? newOwnerName)
    {
        var list = ListByBiz(bizType, bizOid);
        foreach (var p in list.Where(x => (x.Level ?? 0) == CrmBizTypes.PermissionOwner
                                          && string.Equals(x.UserId, oldOwnerId, StringComparison.OrdinalIgnoreCase)))
        {
            p.SYS_Deleted = 1;
        }
        if (list.Count > 0) SaveList(list);
        EnsureOwner(bizType, bizOid, newOwnerId, newOwnerName);
    }

    public bool HasAccess(int bizType, Guid bizOid, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return false;
        return ListByBiz(bizType, bizOid)
            .Any(p => string.Equals(p.UserId, userId, StringComparison.OrdinalIgnoreCase));
    }
}
