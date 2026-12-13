using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmAccountService : BizServiceBase<BizSaCrmAccountRow>
{
    readonly BizSaCrmLimitConfigService _limits;
    readonly BizSaCrmPermissionService _perms;
    public BizSaCrmAccountService(BizSaCrmLimitConfigService limits, BizSaCrmPermissionService perms)
    {
        _limits = limits;
        _perms = perms;
    }
    public override string BizName => "Biz_Sa_CrmAccount";
    protected override string TableName => "Sa_CrmAccount";
    protected override string OidColumn => "Sa_CrmAccountOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.AccountName", "mtb.Industry", "mtb.OwnerName", "mtb.Mobile"], input.Keyword.Trim());
    }
    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmAccountOID as id, mtb.AccountName as code, mtb.AccountName as name")
            .from("Sa_CrmAccount as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).where("mtb.InPool", 0)
            .orderBy("mtb.AccountName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

    public List<BizSaCrmAccountRow> LoadSelector(string? keyword, int top = 50)
    {
        if (top <= 0 || top > 50) top = 50;
        var kit = Db.useSQL();
        kit.select("mtb.Sa_CrmAccountOID, mtb.AccountName, mtb.Industry, mtb.OwnerName, mtb.InPool, mtb.Mobile, mtb.Level")
            .from("Sa_CrmAccount as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0);
        if (!string.IsNullOrWhiteSpace(keyword))
            kit.whereLikes(["mtb.AccountName", "mtb.Industry", "mtb.OwnerName", "mtb.Mobile"], keyword.Trim());
        var dt = kit.orderBy("mtb.AccountName").top(top).query();
        return Db.toList<BizSaCrmAccountRow>(dt);
    }

    public (BizSaCrmAccountRow? row, string? error) Claim(Guid id, string ownerId, string ownerName)
    {
        var row = LoadRowById(id);
        if (row == null || (row.InPool ?? 0) != 1) return (null, "account not in pool");
        var err = _limits.CheckOwnerLimit(ownerId, excludeDeal: true);
        if (err != null) return (null, err);
        row.InPool = 0;
        row.OwnerId = ownerId;
        row.OwnerName = ownerName;
        row.OwnerTime = DateTime.Now;
        SaveList([row]);
        _perms.EnsureOwner(CrmBizTypes.Customer, row.Sa_CrmAccountOID!.Value, ownerId, ownerName);
        return (row, null);
    }

    public BizSaCrmAccountRow? Release(Guid id)
    {
        var row = LoadRowById(id);
        if (row == null) return null;
        if ((row.LockStatus ?? 0) == 1) return null;
        row.InPool = 1;
        row.OwnerId = "";
        row.OwnerName = "";
        SaveList([row]);
        return row;
    }

    public (BizSaCrmAccountRow? row, string? error) Lock(Guid id, bool locked, string ownerId)
    {
        var row = LoadRowById(id);
        if (row == null) return (null, "not found");
        if (locked)
        {
            var err = _limits.CheckLockLimit(ownerId);
            if (err != null) return (null, err);
            row.LockStatus = 1;
        }
        else row.LockStatus = 0;
        SaveList([row]);
        return (row, null);
    }

    public BizSaCrmAccountRow? Transfer(Guid id, string ownerId, string ownerName)
    {
        var row = LoadRowById(id);
        if (row == null || (row.InPool ?? 0) == 1) return null;
        var oldOwner = row.OwnerId;
        row.OwnerId = ownerId;
        row.OwnerName = ownerName;
        row.OwnerTime = DateTime.Now;
        SaveList([row]);
        if (row.Sa_CrmAccountOID is Guid oid)
            _perms.TransferOwner(CrmBizTypes.Customer, oid, oldOwner, ownerId, ownerName);
        return row;
    }

    public BizSaCrmAccountRow? SetDealStatus(Guid id, int dealStatus)
    {
        var row = LoadRowById(id);
        if (row == null) return null;
        row.DealStatus = dealStatus;
        SaveList([row]);
        return row;
    }
}
