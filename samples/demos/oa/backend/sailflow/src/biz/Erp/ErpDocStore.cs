using System.Data;
using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Sailflow.Biz.Crm;
using SleveenAdmin.Sailflow.Biz.Hosting;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>分表单据读写（FormBiz / 过账共用 Kit）。</summary>
public sealed class ErpDocStore(SailClient sail)
{
    public Dictionary<string, object?>? GetHeader(ErpDocCatalog.DocMeta meta, string bizPk, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(bizPk, out var id)) return null;
        var sql = kit ?? sail.UseRunSQL();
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
        var sql = kit ?? sail.UseRunSQL();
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

    public void ApplyStatus(ErpDocCatalog.DocMeta meta, string bizPk, int status, SQLBuilder kit)
    {
        var header = GetHeader(meta, bizPk, kit);
        if (header == null) return;
        var cur = AsInt(header.GetValueOrDefault("DocStatus"));
        if (cur != BizDocStatus.Running && status is BizDocStatus.Approved or BizDocStatus.Rejected)
            return;
        var id = AsGuid(header[meta.HeaderOid]) ?? Guid.Empty;
        kit.clear()
            .set("DocStatus", status)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void MarkPosted(ErpDocCatalog.DocMeta meta, Guid id, SQLBuilder kit)
    {
        kit.clear()
            .set("Posted", 1)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void SetRunning(ErpDocCatalog.DocMeta meta, Guid id, Guid? procDefId, string? procVer, SQLBuilder? kit = null)
    {
        var sql = kit ?? sail.UseRunSQL();
        sql.clear()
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
        var sql = kit ?? sail.UseRunSQL();
        sql.clear()
            .set("ProcInstId", procInstId)
            .set("SYS_LAST_UPD", DateTime.Now)
            .setTable(meta.HeaderTable)
            .where(meta.HeaderOid, id)
            .doUpdate();
    }

    public void ApplyFlowFields(ErpDocCatalog.DocMeta meta, Guid id, BizFlowFields.Patch patch, SQLBuilder? kit = null)
        => BizFlowFields.ApplySaColumns(kit ?? sail.UseRunSQL(), meta.HeaderTable, meta.HeaderOid, id, patch);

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
