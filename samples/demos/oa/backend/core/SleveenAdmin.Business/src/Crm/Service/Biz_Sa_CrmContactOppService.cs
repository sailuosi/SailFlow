using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmContactOppService : BizServiceBase<BizSaCrmContactOppRow>
{
    public override string BizName => "Biz_Sa_CrmContactOpp";
    protected override string TableName => "Sa_CrmContactOpp";
    protected override string OidColumn => "Sa_CrmContactOppOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input) { }

    public List<BizSaCrmContactOppRow> ListByContact(Guid contactOid)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmContactOpp as mtb")
            .where("mtb.ContactOID", contactOid).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        return Db.toList<BizSaCrmContactOppRow>(dt);
    }

    public List<BizSaCrmContactOppRow> ListByOpp(Guid oppOid)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmContactOpp as mtb")
            .where("mtb.OppOID", oppOid).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        return Db.toList<BizSaCrmContactOppRow>(dt);
    }

    public BizSaCrmContactOppRow? Link(Guid contactOid, Guid oppOid)
    {
        var exists = ListByContact(contactOid).Any(x => x.OppOID == oppOid);
        if (exists) return null;
        var row = new BizSaCrmContactOppRow { ContactOID = contactOid, OppOID = oppOid };
        SaveList([row]);
        return row;
    }

    public bool Unlink(Guid contactOid, Guid oppOid)
    {
        var rows = ListByContact(contactOid).Where(x => x.OppOID == oppOid).ToList();
        if (rows.Count == 0) return false;
        foreach (var r in rows) r.SYS_Deleted = 1;
        SaveList(rows);
        return true;
    }
}
