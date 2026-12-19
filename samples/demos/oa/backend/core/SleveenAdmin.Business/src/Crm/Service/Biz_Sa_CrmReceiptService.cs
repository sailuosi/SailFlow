using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmReceiptService : BizServiceBase<BizSaCrmReceiptRow>
{
    public override string BizName => "Biz_Sa_CrmReceipt";
    protected override string TableName => "Sa_CrmReceipt";
    protected override string OidColumn => "Sa_CrmReceiptOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.ReceiptNo", "mtb.DealName", "mtb.AccountName"], input.Keyword.Trim());
    }
    public override BizAffectedResult SaveList(IReadOnlyList<BizSaCrmReceiptRow> rows)
    {
        foreach (var r in rows)
        {
            if (r == null) continue;
            PreserveApprovalFields(r);
            r.DocStatus ??= 0;
            if (string.IsNullOrWhiteSpace(r.ReceiptNo))
                r.ReceiptNo = "R" + DateTime.Now.ToString("yyyyMMddHHmmss");
            if (r.ReturnType == null && r.PayWay != null) r.ReturnType = r.PayWay;
            if (r.PayWay == null && r.ReturnType != null) r.PayWay = r.ReturnType;
        }
        var result = base.SaveList(rows);
        foreach (var r in rows)
        {
            if (r?.PlanOID is Guid planOid && planOid != Guid.Empty && r.Sa_CrmReceiptOID is Guid rid)
            {
                Db.useSQL().setTable("Sa_CrmReceiptPlan")
                    .set("ReceiptOID", rid)
                    .where("Sa_CrmReceiptPlanOID", planOid)
                    .doUpdate();
            }
        }
        return result;
    }

    /// <summary>更新时保留审批/流程字段，避免保存把已发起回款打回草稿。</summary>
    void PreserveApprovalFields(BizSaCrmReceiptRow header)
    {
        var oid = header.Sa_CrmReceiptOID ?? Guid.Empty;
        if (oid == Guid.Empty) return;
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmReceipt as mtb")
            .whereGuid("mtb.Sa_CrmReceiptOID", oid).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        if (dt.Rows.Count == 0) return;
        var existing = Db.toEntity<BizSaCrmReceiptRow>(dt.Rows[0]);
        header.DocStatus = existing.DocStatus ?? 0;
        header.ProcDefId = existing.ProcDefId;
        header.ProcInstId = existing.ProcInstId;
        header.ProcVer = existing.ProcVer;
        header.FlowNo = existing.FlowNo;
        header.FlowProgress = existing.FlowProgress;
        header.FlowBizState = existing.FlowBizState;
        header.FlowStarted = existing.FlowStarted;
    }
}
