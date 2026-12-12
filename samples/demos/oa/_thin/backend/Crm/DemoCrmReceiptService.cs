using System.Linq;
using mooSQL.data;
using sailflow.hosting;

namespace sailflow.demo.oa.Crm;

public sealed class DemoCrmReceiptService(SailClient sail)
{
    public DemoCrmReceiptEntity Insert(DemoCrmReceiptEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        if (string.IsNullOrWhiteSpace(row.ReceiptNo))
            row.ReceiptNo = "R" + DateTime.Now.ToString("yyyyMMddHHmmss");
        sail.UseRunSQL().useRepo<DemoCrmReceiptEntity>().Insert(row);
        return row;
    }

    public void Update(DemoCrmReceiptEntity row, SQLBuilder? kit = null)
        => Sql(kit).useRepo<DemoCrmReceiptEntity>().Update(row);

    public DemoCrmReceiptEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<DemoCrmReceiptEntity>().GetById(gid);
    }

    public List<DemoCrmReceiptEntity> List(string? ownerId = null, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoCrmReceiptEntity>(out var t);
        if (!string.IsNullOrWhiteSpace(ownerId))
            clip.where(() => t.OwnerId, ownerId.Trim());
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new List<DemoCrmReceiptEntity>();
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
