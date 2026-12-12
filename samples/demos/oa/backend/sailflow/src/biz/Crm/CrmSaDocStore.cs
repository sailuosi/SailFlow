using System.Data;
using mooSQL.data;
using sailflow.hosting;

namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>FormBiz 读写 Sa_CrmDeal / Sa_CrmReceipt（Kit 同事务）。</summary>
public sealed class CrmSaDocStore(SailClient sail)
{
    public const string DealTable = "Sa_CrmDeal";
    public const string DealOid = "Sa_CrmDealOID";
    public const string DealLineTable = "Sa_CrmDealLine";
    public const string ReceiptTable = "Sa_CrmReceipt";
    public const string ReceiptOid = "Sa_CrmReceiptOID";

    public Dictionary<string, object?>? GetDeal(string bizPk, SQLBuilder? kit = null)
        => GetHeader(DealTable, DealOid, bizPk, kit);

    public Dictionary<string, object?>? GetReceipt(string bizPk, SQLBuilder? kit = null)
        => GetHeader(ReceiptTable, ReceiptOid, bizPk, kit);

    public List<Dictionary<string, object?>> GetDealLines(Guid dealId, SQLBuilder? kit = null)
    {
        var sql = kit ?? sail.UseRunSQL();
        var dt = sql.clear().select("mtb.*").from($"{DealLineTable} as mtb")
            .where("mtb.HeaderOID", dealId).whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.LineNo").query();
        return dt.Rows.Cast<DataRow>().Select(RowToDict).ToList();
    }

    public object? GetDealBundle(string bizPk, SQLBuilder? kit = null)
    {
        var header = GetDeal(bizPk, kit);
        if (header == null) return null;
        var oid = AsGuid(header[DealOid]) ?? Guid.Empty;
        return new { header, lines = GetDealLines(oid, kit) };
    }

    public void SetDealRunning(Guid id, Guid? procDefId, string? procVer, SQLBuilder? kit = null)
        => SetRunning(DealTable, DealOid, id, procDefId, procVer, kit);

    public void SetReceiptRunning(Guid id, Guid? procDefId, string? procVer, SQLBuilder? kit = null)
        => SetRunning(ReceiptTable, ReceiptOid, id, procDefId, procVer, kit);

    public void SetDealProcInst(Guid id, Guid procInstId, SQLBuilder? kit = null)
        => SetProcInst(DealTable, DealOid, id, procInstId, kit);

    public void SetReceiptProcInst(Guid id, Guid procInstId, SQLBuilder? kit = null)
        => SetProcInst(ReceiptTable, ReceiptOid, id, procInstId, kit);

    public void ApplyDealStatus(string bizPk, int status, SQLBuilder kit)
        => ApplyStatus(DealTable, DealOid, bizPk, status, kit);

    public void ApplyReceiptStatus(string bizPk, int status, SQLBuilder kit)
        => ApplyStatus(ReceiptTable, ReceiptOid, bizPk, status, kit);

    Dictionary<string, object?>? GetHeader(string table, string oidCol, string bizPk, SQLBuilder? kit)
    {
        if (!Guid.TryParse(bizPk, out var id)) return null;
        var sql = kit ?? sail.UseRunSQL();
        var dt = sql.clear().select("mtb.*").from($"{table} as mtb")
            .where($"mtb.{oidCol}", id).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        return dt.Rows.Count == 0 ? null : RowToDict(dt.Rows[0]);
    }

    void SetRunning(string table, string oidCol, Guid id, Guid? procDefId, string? procVer, SQLBuilder? kit)
    {
        var sql = kit ?? sail.UseRunSQL();
        sql.clear()
            .set("DocStatus", BizDocStatus.Running)
            .set("ProcDefId", procDefId)
            .set("ProcVer", string.IsNullOrWhiteSpace(procVer) ? "1" : procVer)
            .set("SYS_LAST_UPD", DateTime.Now)
            .from(table).where(oidCol, id).doUpdate();
    }

    void SetProcInst(string table, string oidCol, Guid id, Guid procInstId, SQLBuilder? kit)
    {
        var sql = kit ?? sail.UseRunSQL();
        sql.clear().set("ProcInstId", procInstId).set("SYS_LAST_UPD", DateTime.Now)
            .from(table).where(oidCol, id).doUpdate();
    }

    void ApplyStatus(string table, string oidCol, string bizPk, int status, SQLBuilder kit)
    {
        var header = GetHeader(table, oidCol, bizPk, kit);
        if (header == null) return;
        var cur = AsInt(header.GetValueOrDefault("DocStatus"));
        if (cur != BizDocStatus.Running && status is BizDocStatus.Approved or BizDocStatus.Rejected)
            return;
        var id = AsGuid(header[oidCol]) ?? Guid.Empty;
        kit.clear().set("DocStatus", status).set("SYS_LAST_UPD", DateTime.Now)
            .from(table).where(oidCol, id).doUpdate();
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
