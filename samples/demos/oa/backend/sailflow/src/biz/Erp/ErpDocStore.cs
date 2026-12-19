using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Biz.Crm;
using SleveenAdmin.Sailflow.Biz.Hosting;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>分表单据读写；业务表固定主库，勿用 Sail 引擎库。</summary>
public sealed class ErpDocStore
{
    internal static SQLBuilder BizSql() => DBCash.useSQL(MooSqlSetup.DefaultPosition);

    public Dictionary<string, object?>? GetHeader(ErpDocCatalog.DocMeta meta, string bizPk, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(bizPk, out var id)) return null;
        var sql = BizSql();
        var dt = sql.clear().select("mtb.*")
            .from($"{meta.HeaderTable} as mtb")
            .where($"mtb.{meta.HeaderOid}", id)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .query();
        if (dt.Rows.Count == 0) return null;
        return RowToDict(dt.Rows[0]);
    }

    public List<Dictionary<string, object?>> GetLines(ErpDocCatalog.DocMeta meta, Guid headerId, SQLBuilder? kit = null)
    {
        var sql = BizSql();
        var dt = sql.clear().select("mtb.*")
            .from($"{meta.LineTable} as mtb")
            .where("mtb.HeaderOID", headerId)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.LineNo")
            .query();
        return dt.Rows.Cast<DataRow>().Select(RowToDict).ToList();
    }

    public object? GetBundle(ErpDocCatalog.DocMeta meta, string bizPk, SQLBuilder? kit = null)
    {
        var header = GetHeader(meta, bizPk, kit);
        if (header == null) return null;
        var oid = AsGuid(header[meta.HeaderOid]) ?? Guid.Empty;
        return new { header, lines = GetLines(meta, oid, kit) };
    }

    public string? CheckCanStart(ErpDocCatalog.DocMeta meta, string? bizPk)
    {
        if (string.IsNullOrWhiteSpace(bizPk)) return "业务主键 required";
        var header = GetHeader(meta, bizPk);
        if (header == null) return "bill not found";
        return BizStartGate.DenyReason(
            meta.Title,
            AsInt(header.GetValueOrDefault("DocStatus")),
            header.GetValueOrDefault("FlowStarted") is null or DBNull ? null : AsInt(header.GetValueOrDefault("FlowStarted")),
            AsGuid(header.GetValueOrDefault("ProcInstId")));
    }

    public string? CheckCanBindStart(ErpDocCatalog.DocMeta meta, string? bizPk, Guid processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(bizPk)) return "业务主键 required";
        var header = GetHeader(meta, bizPk);
        if (header == null) return "bill not found";
        return BizStartGate.DenyBind(
            meta.Title,
            AsInt(header.GetValueOrDefault("DocStatus")),
            AsGuid(header.GetValueOrDefault("ProcInstId")),
            processInstanceId);
    }

    public void ApplyStatus(ErpDocCatalog.DocMeta meta, string bizPk, int status, SQLBuilder? kit = null)
    {
        var header = GetHeader(meta, bizPk, kit);
        if (header == null) return;
        var cur = AsInt(header.GetValueOrDefault("DocStatus"));
        if (cur != BizDocStatus.Running && status is BizDocStatus.Approved or BizDocStatus.Rejected)
            return;
        var id = AsGuid(header[meta.HeaderOid]) ?? Guid.Empty;
        BizSql().clear()
            .set("DocStatus", status)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void MarkPosted(ErpDocCatalog.DocMeta meta, Guid id, SQLBuilder? kit = null)
    {
        BizSql().clear()
            .set("Posted", 1)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void SetRunning(ErpDocCatalog.DocMeta meta, Guid id, Guid? procDefId, string? procVer, SQLBuilder? kit = null)
    {
        BizSql().clear()
            .set("DocStatus", BizDocStatus.Running)
            .set("ProcDefId", procDefId)
            .set("ProcVer", string.IsNullOrWhiteSpace(procVer) ? "1" : procVer)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void SetProcInst(ErpDocCatalog.DocMeta meta, Guid id, Guid procInstId, SQLBuilder? kit = null)
    {
        BizSql().clear()
            .set("ProcInstId", procInstId)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void ApplyFlowFields(ErpDocCatalog.DocMeta meta, Guid id, BizFlowFields.Patch patch, SQLBuilder? kit = null)
        => BizFlowFields.ApplySaColumns(BizSql(), meta.HeaderTable, meta.HeaderOid, id, patch);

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
