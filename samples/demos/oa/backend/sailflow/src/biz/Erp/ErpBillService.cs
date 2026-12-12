using mooSQL.data;
using SleveenAdmin.Sailflow.Biz.Crm;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Biz.Erp;

[Scoped]
[Obsolete("Use Biz_Sa_Erp* savefull and ErpDocStore. erp_bill is no longer the bill store.")]
public sealed class ErpBillService(SailClient sail)
{
    public ErpBillEntity Insert(ErpBillEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        row.UpdatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(row.BillNo))
            row.BillNo = row.BillKind.ToUpperInvariant() + DateTime.Now.ToString("yyyyMMddHHmmss");
        if (string.IsNullOrWhiteSpace(row.Title))
            row.Title = ErpBillKinds.TitleOf(row.BillKind);
        sail.UseRunSQL().useRepo<ErpBillEntity>().Insert(row);
        return row;
    }

    public void Update(ErpBillEntity row, SQLBuilder? kit = null)
    {
        row.UpdatedAt = DateTime.Now;
        Sql(kit).useRepo<ErpBillEntity>().Update(row);
    }

    public ErpBillEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<ErpBillEntity>().GetById(gid);
    }

    public List<ErpBillEntity> List(string kind, string? ownerId = null, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpBillEntity>(out var t)
            .where(() => t.BillKind, kind);
        if (!string.IsNullOrWhiteSpace(ownerId))
            clip.where(() => t.OwnerId, ownerId.Trim());
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
    }

    public bool DeleteDraft(string id)
    {
        var row = Get(id);
        if (row == null || row.DocStatus != BizDocStatus.Draft) return false;
        sail.UseRunSQL().useRepo<ErpBillEntity>().Delete(row);
        return true;
    }

    public List<ErpBillLineEntity> ListLines(string? billId, int limit = 200)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpBillLineEntity>(out var t);
        if (Guid.TryParse(billId, out var gid))
            clip.where(() => t.BillId, gid);
        clip.orderByDesc(() => t.SortNo);
        var rows = clip.select(t).top(limit).queryList()?.ToList() ?? new List<ErpBillLineEntity>();
        rows.Sort((a, b) => a.SortNo.CompareTo(b.SortNo));
        return rows;
    }

    public ErpBillLineEntity SaveLine(ErpBillLineEntity row)
    {
        if (row.Amount == 0)
            row.Amount = row.Qty * row.Price;
        var repo = sail.UseRunSQL().useRepo<ErpBillLineEntity>();
        if (row.LineId == null || row.LineId == Guid.Empty)
            repo.Insert(row);
        else
            repo.Update(row);
        return row;
    }

    public void ApplyStatusByBizPK(string bizPk, int status, SQLBuilder? kit = null)
    {
        var row = Get(bizPk, kit);
        if (row == null) return;
        if (row.DocStatus != BizDocStatus.Running && status is BizDocStatus.Approved or BizDocStatus.Rejected)
            return;
        row.DocStatus = status;
        Update(row, kit);
    }

    SQLBuilder Sql(SQLBuilder? kit) => kit ?? sail.UseRunSQL();
}
