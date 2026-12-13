using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmLimitConfigService : BizServiceBase<BizSaCrmLimitConfigRow>
{
    public override string BizName => "Biz_Sa_CrmLimitConfig";
    protected override string TableName => "Sa_CrmLimitConfig";
    protected override string OidColumn => "Sa_CrmLimitConfigOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input) { }

    public string? CheckOwnerLimit(string ownerId, bool excludeDeal)
    {
        if (string.IsNullOrWhiteSpace(ownerId)) return null;
        var cfg = FindForUser(CrmBizTypes.LimitOwner, ownerId);
        if (cfg?.MaxCount is not int max || max <= 0) return null;
        var kit = Db.useSQL();
        kit.select("mtb.Sa_CrmAccountOID").from("Sa_CrmAccount as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0).where("mtb.InPool", 0).where("mtb.OwnerId", ownerId);
        if (excludeDeal && (cfg.DealCountEnabled ?? 0) == 1)
            kit.whereIsOrNull("mtb.DealStatus", 0);
        var count = kit.count();
        return count >= max ? $"拥有客户数已达上限 {max}" : null;
    }

    public string? CheckLockLimit(string ownerId)
    {
        if (string.IsNullOrWhiteSpace(ownerId)) return null;
        var cfg = FindForUser(CrmBizTypes.LimitLock, ownerId);
        if (cfg?.MaxCount is not int max || max <= 0) return null;
        var kit = Db.useSQL();
        var count = kit.select("mtb.Sa_CrmAccountOID").from("Sa_CrmAccount as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0).where("mtb.OwnerId", ownerId).where("mtb.LockStatus", 1).count();
        return count >= max ? $"锁定客户数已达上限 {max}" : null;
    }

    BizSaCrmLimitConfigRow? FindForUser(int type, string userId)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmLimitConfig as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0).where("mtb.Type", type).query();
        var rows = Db.toList<BizSaCrmLimitConfigRow>(dt);
        return rows.FirstOrDefault(r =>
            string.IsNullOrWhiteSpace(r.UserIds) ||
            r.UserIds!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Contains(userId, StringComparer.OrdinalIgnoreCase));
    }
}
