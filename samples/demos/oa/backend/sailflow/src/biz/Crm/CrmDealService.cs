using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Biz.Crm;

[Scoped]
public sealed class CrmDealService(SailClient sail)
{
    public CrmDealEntity Insert(CrmDealEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        row.UpdatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(row.DealNo))
            row.DealNo = "D" + DateTime.Now.ToString("yyyyMMddHHmmss");
        sail.UseRunSQL().useRepo<CrmDealEntity>().Insert(row);
        return row;
    }

    public void Update(CrmDealEntity row, SQLBuilder? kit = null)
    {
        row.UpdatedAt = DateTime.Now;
        Sql(kit).useRepo<CrmDealEntity>().Update(row);
    }

    public CrmDealEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<CrmDealEntity>().GetById(gid);
    }

    public List<CrmDealEntity> List(string? ownerId = null, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmDealEntity>(out var t);
        if (!string.IsNullOrWhiteSpace(ownerId))
            clip.where(() => t.OwnerId, ownerId.Trim());
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new List<CrmDealEntity>();
    }

    public bool DeleteDraft(string id)
    {
        var row = Get(id);
        if (row == null || row.DocStatus != BizDocStatus.Draft) return false;
        sail.UseRunSQL().useRepo<CrmDealEntity>().Delete(row);
        return true;
    }

    public List<CrmDealLineEntity> ListLines(string? dealId, int limit = 200)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmDealLineEntity>(out var t);
        if (Guid.TryParse(dealId, out var gid))
            clip.where(() => t.DealId, gid);
        clip.orderByDesc(() => t.SortNo);
        var rows = clip.select(t).top(limit).queryList()?.ToList() ?? new List<CrmDealLineEntity>();
        rows.Sort((a, b) => a.SortNo.CompareTo(b.SortNo));
        return rows;
    }

    public CrmDealLineEntity SaveLine(CrmDealLineEntity row)
    {
        if (row.Amount == 0)
            row.Amount = row.Qty * row.Price * (1m - row.DiscountPct / 100m);
        var repo = sail.UseRunSQL().useRepo<CrmDealLineEntity>();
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
