using System.Linq;
using mooSQL.data;
using sailflow.hosting;

namespace sailflow.demo.oa.TimeOff;

public sealed class DemoTimeOffService(SailClient sail)
{
    public DemoTimeOffEntity Insert(DemoTimeOffEntity row)
    {
        row.AppliedAt ??= DateTime.Now;
        if (row.DocStatus <= 0) row.DocStatus = DemoTimeOffStatus.Running;
        sail.UseRunSQL().useRepo<DemoTimeOffEntity>().Insert(row);
        return row;
    }

    public void Update(DemoTimeOffEntity row)
        => sail.UseRunSQL().useRepo<DemoTimeOffEntity>().Update(row);

    public DemoTimeOffEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<DemoTimeOffEntity>().GetById(gid);
    }

    public List<DemoTimeOffEntity> ListByApplicant(string? applicantId, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoTimeOffEntity>(out var t);
        if (!string.IsNullOrWhiteSpace(applicantId))
            clip.where(() => t.ApplicantId, applicantId.Trim());
        clip.orderByDesc(() => t.AppliedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new List<DemoTimeOffEntity>();
    }

    public void ApplyStatusByBizPK(string bizPk, int status, SQLBuilder? kit = null)
    {
        var row = Get(bizPk, kit);
        if (row == null) return;
        row.DocStatus = status;
        Sql(kit).useRepo<DemoTimeOffEntity>().Update(row);
    }

    public static decimal ComputeSpanDays(DateTime? begin, DateTime? finish)
    {
        if (begin == null || finish == null) return 0;
        if (finish.Value < begin.Value) return 0;
        var days = (finish.Value.Date - begin.Value.Date).TotalDays;
        return (decimal)Math.Max(1, Math.Floor(days) + 1);
    }

    SQLBuilder Sql(SQLBuilder? kit) => kit ?? sail.UseRunSQL();
}
