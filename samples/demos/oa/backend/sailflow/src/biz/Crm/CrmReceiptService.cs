using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Biz.Crm;

[Scoped]
public sealed class CrmReceiptService(SailClient sail)
{
    public CrmReceiptEntity Insert(CrmReceiptEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        if (string.IsNullOrWhiteSpace(row.ReceiptNo))
            row.ReceiptNo = "R" + DateTime.Now.ToString("yyyyMMddHHmmss");
        sail.UseRunSQL().useRepo<CrmReceiptEntity>().Insert(row);
        return row;
    }

    public void Update(CrmReceiptEntity row, SQLBuilder? kit = null)
        => Sql(kit).useRepo<CrmReceiptEntity>().Update(row);

    public CrmReceiptEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<CrmReceiptEntity>().GetById(gid);
    }

    public List<CrmReceiptEntity> List(string? ownerId = null, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmReceiptEntity>(out var t);
        if (!string.IsNullOrWhiteSpace(ownerId))
            clip.where(() => t.OwnerId, ownerId.Trim());
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new List<CrmReceiptEntity>();
    }

    public bool DeleteDraft(string id)
    {
        var row = Get(id);
        if (row == null || row.DocStatus != BizDocStatus.Draft) return false;
        sail.UseRunSQL().useRepo<CrmReceiptEntity>().Delete(row);
        return true;
    }

    public List<CrmReceiptPlanEntity> ListPlans(string? dealId, int limit = 200)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<CrmReceiptPlanEntity>(out var t);
        if (Guid.TryParse(dealId, out var gid))
            clip.where(() => t.DealId, gid);
        clip.orderByDesc(() => t.CreatedAt);
        var rows = clip.select(t).top(limit).queryList()?.ToList() ?? new List<CrmReceiptPlanEntity>();
        rows.Sort((a, b) => a.PeriodNo.CompareTo(b.PeriodNo));
        return rows;
    }

    public CrmReceiptPlanEntity SavePlan(CrmReceiptPlanEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        var repo = sail.UseRunSQL().useRepo<CrmReceiptPlanEntity>();
        if (row.PlanId == null || row.PlanId == Guid.Empty)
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
