using System.Linq;
using mooSQL.data;
using sailflow.demo.oa.Crm;
using sailflow.hosting;

namespace sailflow.demo.oa.Erp;

public sealed class DemoErpBillService(SailClient sail)
{
    public DemoErpBillEntity Insert(DemoErpBillEntity row)
    {
        row.CreatedAt ??= DateTime.Now;
        row.UpdatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(row.BillNo))
            row.BillNo = row.BillKind.ToUpperInvariant() + DateTime.Now.ToString("yyyyMMddHHmmss");
        if (string.IsNullOrWhiteSpace(row.Title))
            row.Title = DemoErpBillKinds.TitleOf(row.BillKind);
        sail.UseRunSQL().useRepo<DemoErpBillEntity>().Insert(row);
        return row;
    }

    public void Update(DemoErpBillEntity row, SQLBuilder? kit = null)
    {
        row.UpdatedAt = DateTime.Now;
        Sql(kit).useRepo<DemoErpBillEntity>().Update(row);
    }

    public DemoErpBillEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<DemoErpBillEntity>().GetById(gid);
    }

    public List<DemoErpBillEntity> List(string kind, string? ownerId = null, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoErpBillEntity>(out var t)
            .where(() => t.BillKind, kind);
        if (!string.IsNullOrWhiteSpace(ownerId))
            clip.where(() => t.OwnerId, ownerId.Trim());
        clip.orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new();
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
