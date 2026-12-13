using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmFollowService : BizServiceBase<BizSaCrmFollowRow>
{
    public override string BizName => "Biz_Sa_CrmFollow";
    protected override string TableName => "Sa_CrmFollow";
    protected override string OidColumn => "Sa_CrmFollowOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.Content", "mtb.BizKind", "mtb.OwnerName"], input.Keyword.Trim());
    }

    public override BizAffectedResult SaveList(IReadOnlyList<BizSaCrmFollowRow> rows)
    {
        foreach (var row in rows)
        {
            if (row.BizType == null && !string.IsNullOrWhiteSpace(row.BizKind))
                row.BizType = MapBizKind(row.BizKind);
        }
        var result = base.SaveList(rows);
        foreach (var row in rows)
            WriteBackTarget(row);
        return result;
    }

    static int? MapBizKind(string? kind) => kind?.Trim().ToLowerInvariant() switch
    {
        "lead" or "clue" => CrmBizTypes.Clue,
        "account" or "customer" => CrmBizTypes.Customer,
        "contact" => CrmBizTypes.Contact,
        "opp" or "business" => CrmBizTypes.Business,
        "deal" or "contract" => CrmBizTypes.Contract,
        "receipt" or "receivable" => CrmBizTypes.Receivable,
        "plan" or "receivableplan" => CrmBizTypes.ReceivablePlan,
        _ => null
    };

    void WriteBackTarget(BizSaCrmFollowRow row)
    {
        if (row.BizOID is not Guid oid || oid == Guid.Empty) return;
        var now = DateTime.Now;
        var content = row.Content ?? "";
        var next = row.NextAt;
        var bizType = row.BizType ?? MapBizKind(row.BizKind);
        switch (bizType)
        {
            case CrmBizTypes.Clue:
                Db.useSQL().setTable("Sa_CrmLead")
                    .set("FollowUpStatus", 1).set("ContactLastTime", now)
                    .set("ContactLastContent", content).set("ContactNextTime", next)
                    .where("Sa_CrmLeadOID", oid).doUpdate();
                break;
            case CrmBizTypes.Customer:
                Db.useSQL().setTable("Sa_CrmAccount")
                    .set("FollowUpStatus", 1).set("ContactLastTime", now)
                    .set("ContactLastContent", content).set("ContactNextTime", next)
                    .where("Sa_CrmAccountOID", oid).doUpdate();
                break;
            case CrmBizTypes.Contact:
                Db.useSQL().setTable("Sa_CrmContact")
                    .set("ContactLastTime", now).set("ContactLastContent", content)
                    .set("ContactNextTime", next).where("Sa_CrmContactOID", oid).doUpdate();
                break;
            case CrmBizTypes.Business:
                Db.useSQL().setTable("Sa_CrmOpp")
                    .set("FollowUpStatus", 1).set("ContactLastTime", now)
                    .set("ContactNextTime", next).where("Sa_CrmOppOID", oid).doUpdate();
                break;
            case CrmBizTypes.Contract:
                Db.useSQL().setTable("Sa_CrmDeal")
                    .set("ContactLastTime", now).where("Sa_CrmDealOID", oid).doUpdate();
                break;
        }
    }
}
