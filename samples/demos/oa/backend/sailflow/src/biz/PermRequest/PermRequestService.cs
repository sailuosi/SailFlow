using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Biz.Hosting;

namespace SleveenAdmin.Sailflow.Biz.PermRequest;

[Scoped]
public sealed class PermRequestService(SailClient sail)
{
    public PermRequestEntity Insert(PermRequestEntity row)
    {
        row.AppliedAt ??= DateTime.Now;
        if (row.DocStatus < 0) row.DocStatus = PermRequestStatus.Draft;
        sail.UseRunSQL().useRepo<PermRequestEntity>().Insert(row);
        return row;
    }

    public void Update(PermRequestEntity row)
        => sail.UseRunSQL().useRepo<PermRequestEntity>().Update(row);

    public PermRequestEntity? Get(string id, SQLBuilder? kit = null)
    {
        if (!Guid.TryParse(id, out var gid)) return null;
        return Sql(kit).useRepo<PermRequestEntity>().GetById(gid);
    }

    public List<PermRequestEntity> List(int limit = 200)
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<PermRequestEntity>(out var t);
        clip.orderByDesc(() => t.AppliedAt);
        return clip.select(t).top(limit).queryList()?.ToList() ?? [];
    }

    public bool HasPending(string applicantId, string targetKind, string? targetCode, Guid? targetId)
    {
        var all = List(500);
        return all.Any(r =>
            (r.DocStatus == PermRequestStatus.Draft || r.DocStatus == PermRequestStatus.Running) &&
            string.Equals(r.ApplicantId, applicantId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(r.TargetKind, targetKind, StringComparison.OrdinalIgnoreCase) &&
            ((targetId != null && r.TargetId == targetId) ||
             (!string.IsNullOrWhiteSpace(targetCode) &&
              string.Equals(r.TargetCode, targetCode, StringComparison.OrdinalIgnoreCase))));
    }

    public string? CheckCanStart(string? bizPk)
    {
        if (string.IsNullOrWhiteSpace(bizPk)) return "业务主键 required";
        var row = Get(bizPk);
        if (row == null) return "授权申请不存在";
        return BizStartGate.DenyReason("授权申请", row.DocStatus, row.FlowStarted, row.ProcInstId);
    }

    public string? CheckCanBindStart(string? bizPk, Guid processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(bizPk)) return "业务主键 required";
        var row = Get(bizPk);
        if (row == null) return "授权申请不存在";
        return BizStartGate.DenyBind("授权申请", row.DocStatus, row.ProcInstId, processInstanceId);
    }

    public void BindStart(PermRequestEntity row, Guid processInstanceId, Guid? procDefId, string? version, string? processCode)
    {
        row.DocStatus = PermRequestStatus.Running;
        row.ProcInstId = processInstanceId;
        row.ProcDefId = procDefId;
        row.ProcVer = string.IsNullOrWhiteSpace(version) ? "1" : version;
        row.FlowStarted = 1;
        row.FlowNo = string.IsNullOrWhiteSpace(processCode) ? row.FlowNo : processCode.Trim();
        row.FlowProgress = BizFlowFields.FormatProgress(2, null);
        row.AppliedAt ??= DateTime.Now;
        Update(row);
    }

    public void ApplyStatusByBizPK(string bizPk, int status, SQLBuilder? kit = null)
    {
        var row = Get(bizPk, kit);
        if (row == null) return;
        row.DocStatus = status;
        Sql(kit).useRepo<PermRequestEntity>().Update(row);
    }

    SQLBuilder Sql(SQLBuilder? kit) => kit ?? sail.UseRunSQL();
}
