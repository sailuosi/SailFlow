using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Biz.TimeOff;

[Scoped]
public sealed class TimeOffService(SailClient sail)
{
    public TimeOffEntity Insert(TimeOffEntity row)
    {
        row.AppliedAt ??= DateTime.Now;
        if (row.DocStatus <= 0) row.DocStatus = TimeOffStatus.Running;
        if (row.SpanDays <= 0)
            row.SpanDays = ComputeSpanDays(row.BeginAt, row.FinishAt);
        sail.UseRunSQL().useRepo<TimeOffEntity>().Insert(row);
        return row;
    }

    public void Update(TimeOffEntity row)
        => sail.UseRunSQL().useRepo<TimeOffEntity>().Update(row);

    public TimeOffEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<TimeOffEntity>().GetById(gid);
    }

    public List<TimeOffEntity> ListByApplicant(string? applicantId, int limit = 100)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<TimeOffEntity>(out var t);
        if (!string.IsNullOrWhiteSpace(applicantId))
            clip.where(() => t.ApplicantId, applicantId.Trim());
        clip.orderByDesc(() => t.AppliedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? new List<TimeOffEntity>();
    }

    public void ApplyStatusByBizPK(string bizPk, int status, SQLBuilder? kit = null)
    {
        var row = Get(bizPk, kit);
        if (row == null) return;
        row.DocStatus = status;
        Sql(kit).useRepo<TimeOffEntity>().Update(row);
    }

    /// <summary>服务端折合天数：含首尾的整日，至少 1 天；日期缺失或结束早于开始则为 0。</summary>
    public static decimal ComputeSpanDays(DateTime? begin, DateTime? finish)
    {
        if (begin == null || finish == null) return 0;
        if (finish.Value < begin.Value) return 0;
        var days = (finish.Value.Date - begin.Value.Date).TotalDays;
        return (decimal)Math.Max(1, Math.Floor(days) + 1);
    }

    SQLBuilder Sql(SQLBuilder? kit) => kit ?? sail.UseRunSQL();
}
