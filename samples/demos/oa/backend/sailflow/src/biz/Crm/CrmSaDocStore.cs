using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Biz.Hosting;

namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>FormBiz 读写 Sa_CrmDeal / Sa_CrmReceipt；业务表固定主库（<see cref="DBCash.useCRM"/>）。</summary>
public sealed class CrmSaDocStore
{
    public const string DealTable = "Sa_CrmDeal";
    public const string DealOid = "Sa_CrmDealOID";
    public const string DealLineTable = "Sa_CrmDealLine";
    public const string ReceiptTable = "Sa_CrmReceipt";
    public const string ReceiptOid = "Sa_CrmReceiptOID";

    static SQLBuilder BizSql() => DBCash.useCRM();

    public Dictionary<string, object?>? GetDeal(string bizPk)
        => GetHeader(DealTable, DealOid, bizPk);

    /// <summary>草稿或已驳回且无启流痕迹才可发起；否则返回原因。</summary>
    public string? CheckDealCanStart(string? bizPk)
    {
        if (string.IsNullOrWhiteSpace(bizPk))
            return "业务主键 required";
        var header = GetDeal(bizPk);
        if (header == null)
            return "deal not found";
        return CrmDealStartGate.DenyReason(
            AsInt(header.GetValueOrDefault("DocStatus")),
            header.GetValueOrDefault("FlowStarted") is null or DBNull
                ? null
                : AsInt(header.GetValueOrDefault("FlowStarted")),
            AsGuid(header.GetValueOrDefault("ProcInstId")));
    }

    /// <summary>
    /// StartBind 启流后的回写闸门：允许草稿/驳回落「审批中」；同一实例幂等；已通过/在途其它实例拒绝。
    /// </summary>
    public string? CheckDealCanBindStart(string? bizPk, Guid processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(bizPk))
            return "业务主键 required";
        var header = GetDeal(bizPk);
        if (header == null)
            return "deal not found";

        var status = AsInt(header.GetValueOrDefault("DocStatus"));
        var currentInst = AsGuid(header.GetValueOrDefault("ProcInstId"));
        if (currentInst == processInstanceId)
            return null;
        if (status == BizDocStatus.Draft || status == BizDocStatus.Rejected)
            return null;
        if (status == BizDocStatus.Running && (currentInst == null || currentInst == Guid.Empty))
            return null;
        return "合同已进入审批，不能再次发起";
    }

    public Dictionary<string, object?>? GetReceipt(string bizPk)
        => GetHeader(ReceiptTable, ReceiptOid, bizPk);

    /// <summary>草稿或已驳回且无启流痕迹才可发起；否则返回原因。</summary>
    public string? CheckReceiptCanStart(string? bizPk)
    {
        if (string.IsNullOrWhiteSpace(bizPk))
            return "业务主键 required";
        var header = GetReceipt(bizPk);
        if (header == null)
            return "receipt not found";
        var deny = CrmReceiptStartGate.DenyReason(
            AsInt(header.GetValueOrDefault("DocStatus")),
            header.GetValueOrDefault("FlowStarted") is null or DBNull
                ? null
                : AsInt(header.GetValueOrDefault("FlowStarted")),
            AsGuid(header.GetValueOrDefault("ProcInstId")));
        if (deny != null)
            return deny;
        return CheckReceiptLinkedDealApproved(header);
    }

    /// <summary>回款发起须关联已通过合同；StartBind 不走 FormBiz OnSubmit，因此在闸门一并校验。</summary>
    public string? CheckReceiptLinkedDealApproved(Dictionary<string, object?> header)
    {
        var dealOid = AsGuid(header.GetValueOrDefault("DealOID"));
        if (dealOid == null)
            return "dealOID required on receipt";
        var deal = GetDeal(dealOid.Value.ToString("D"));
        if (deal == null)
            return "linked deal not found";
        if (AsInt(deal.GetValueOrDefault("DocStatus")) != BizDocStatus.Approved)
            return "linked deal must be approved";
        return null;
    }

    /// <summary>
    /// StartBind 启流后的回写闸门：允许草稿/驳回落「审批中」；同一实例幂等；已通过/在途其它实例拒绝。
    /// </summary>
    public string? CheckReceiptCanBindStart(string? bizPk, Guid processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(bizPk))
            return "业务主键 required";
        var header = GetReceipt(bizPk);
        if (header == null)
            return "receipt not found";

        var status = AsInt(header.GetValueOrDefault("DocStatus"));
        var currentInst = AsGuid(header.GetValueOrDefault("ProcInstId"));
        if (currentInst == processInstanceId)
            return null;
        if (status == BizDocStatus.Draft || status == BizDocStatus.Rejected)
            return null;
        if (status == BizDocStatus.Running && (currentInst == null || currentInst == Guid.Empty))
            return null;
        return "回款已进入审批，不能再次发起";
    }

    public List<Dictionary<string, object?>> GetDealLines(Guid dealId)
    {
        var sql = BizSql();
        var dt = sql.clear().select("mtb.*").from($"{DealLineTable} as mtb")
            .where("mtb.HeaderOID", dealId).whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.LineNo").query();
        return dt.Rows.Cast<DataRow>().Select(RowToDict).ToList();
    }

    public object? GetDealBundle(string bizPk)
    {
        var header = GetDeal(bizPk);
        if (header == null) return null;
        var oid = AsGuid(header[DealOid]) ?? Guid.Empty;
        return new { header, lines = GetDealLines(oid) };
    }

    public void SetDealRunning(Guid id, Guid? procDefId, string? procVer)
        => SetRunning(DealTable, DealOid, id, procDefId, procVer);

    public void SetReceiptRunning(Guid id, Guid? procDefId, string? procVer)
        => SetRunning(ReceiptTable, ReceiptOid, id, procDefId, procVer);

    public void SetDealProcInst(Guid id, Guid procInstId)
        => SetProcInst(DealTable, DealOid, id, procInstId);

    public void SetReceiptProcInst(Guid id, Guid procInstId)
        => SetProcInst(ReceiptTable, ReceiptOid, id, procInstId);

    /// <summary>启流回写流程套件（Flow* + ProcInstId）。</summary>
    public void ApplyDealFlowFields(Guid id, BizFlowFields.Patch patch)
        => BizFlowFields.ApplySaColumns(BizSql(), DealTable, DealOid, id, patch);

    public void ApplyReceiptFlowFields(Guid id, BizFlowFields.Patch patch)
        => BizFlowFields.ApplySaColumns(BizSql(), ReceiptTable, ReceiptOid, id, patch);

    public void ApplyDealStatus(string bizPk, int status)
        => ApplyStatus(DealTable, DealOid, bizPk, status);

    public void ApplyReceiptStatus(string bizPk, int status)
        => ApplyStatus(ReceiptTable, ReceiptOid, bizPk, status);

    Dictionary<string, object?>? GetHeader(string table, string oidCol, string bizPk)
    {
        if (!Guid.TryParse(bizPk, out var id)) return null;
        var sql = BizSql();
        var dt = sql.clear().select("mtb.*").from($"{table} as mtb")
            .where($"mtb.{oidCol}", id).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        return dt.Rows.Count == 0 ? null : RowToDict(dt.Rows[0]);
    }

    void SetRunning(string table, string oidCol, Guid id, Guid? procDefId, string? procVer)
    {
        var sql = BizSql();
        sql.clear()
            .set("DocStatus", BizDocStatus.Running)
            .set("ProcDefId", procDefId)
            .set("ProcVer", string.IsNullOrWhiteSpace(procVer) ? "1" : procVer)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(table).where(oidCol, id).doUpdate();
    }

    void SetProcInst(string table, string oidCol, Guid id, Guid procInstId)
    {
        var sql = BizSql();
        sql.clear().set("ProcInstId", procInstId).set("SYS_LAST_UPD", DateTime.Now)
            .setTable(table).where(oidCol, id).doUpdate();
    }

    void ApplyStatus(string table, string oidCol, string bizPk, int status)
    {
        var header = GetHeader(table, oidCol, bizPk);
        if (header == null) return;
        var cur = AsInt(header.GetValueOrDefault("DocStatus"));
        // StartBind 启流后若回写失败，DocStatus 仍可能停在草稿；终态仍应落通过/驳回。
        if (cur != BizDocStatus.Running && cur != BizDocStatus.Draft
            && status is BizDocStatus.Approved or BizDocStatus.Rejected)
            return;
        var id = AsGuid(header[oidCol]) ?? Guid.Empty;
        BizSql().clear().set("DocStatus", status).set("SYS_LAST_UPD", DateTime.Now)
            .setTable(table).where(oidCol, id).doUpdate();
    }

    public static Guid? AsGuid(object? v)
    {
        if (v is Guid g) return g;
        if (v is null or DBNull) return null;
        return Guid.TryParse(v.ToString(), out var x) ? x : null;
    }

    public static int AsInt(object? v)
    {
        if (v is null or DBNull) return 0;
        return int.TryParse(v.ToString(), out var n) ? n : Convert.ToInt32(v);
    }

    public static decimal AsDec(object? v)
    {
        if (v is null or DBNull) return 0m;
        return decimal.TryParse(v.ToString(), out var n) ? n : Convert.ToDecimal(v);
    }

    public static string AsStr(object? v) => v is null or DBNull ? "" : v.ToString() ?? "";

    static Dictionary<string, object?> RowToDict(DataRow row)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (DataColumn c in row.Table.Columns)
            d[c.ColumnName] = row[c] is DBNull ? null : row[c];
        return d;
    }
}
