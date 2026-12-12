using System.Linq;
using mooSQL.data;
using sailflow.hosting;

namespace sailflow.demo.oa.Crm;

public sealed class DemoCrmDealService(SailClient sail)
{
    public DemoCrmDealEntity Insert(DemoCrmDealEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        row.UpdatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(row.DealNo))
            row.DealNo = "D" + DateTime.Now.ToString("yyyyMMddHHmmss");
        sail.UseRunSQL().useRepo<DemoCrmDealEntity>().Insert(row);
        return row;
    }

    public void Update(DemoCrmDealEntity row, SQLBuilder? kit = null)
    {
        row.UpdatedAt = DateTime.Now;
        Sql(kit).useRepo<DemoCrmDealEntity>().Update(row);
    }

    public DemoCrmDealEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<DemoCrmDealEntity>().GetById(gid);
    }

    public List<DemoCrmDealEntity> List(string? ownerId = null, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoCrmDealEntity>(out var t);
        if (!string.IsNullOrWhiteSpace(ownerId))
            clip.where(() => t.OwnerId, ownerId.Trim());
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new List<DemoCrmDealEntity>();
    }

    public void ApplyStatusByBizPK(string bizPk, int status, SQLBuilder? kit = null)
    {
        var row = Get(bizPk, kit);
        if (row == null) return;
        if (row.DocStatus != DemoDocStatus.Running && status is DemoDocStatus.Approved or DemoDocStatus.Rejected)
            return;
        row.DocStatus = status;
        Update(row, kit);
    }

    SQLBuilder Sql(SQLBuilder? kit) => kit ?? sail.UseRunSQL();
}
