using System.Text.Json;
using sailflow.biz.Approval;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;

namespace SleveenAdmin.Sailflow.Biz.TimeOff;

/// <summary>请假 FormBiz：创建即启流；Finish/Aborted 回写 doc_status。折合天数只信服务端。</summary>
public sealed class TimeOffApproval(TimeOffService timeOff) : SailFormBizHandlerBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public override string BizChannel => TimeOffStatus.FormCode;

    public override void OnInit(SailApprovalBusinessContext ctx)
    {
        ctx.Data = new
        {
            leaveKind = 2,
            excuse = "",
            beginAt = (DateTime?)null,
            finishAt = (DateTime?)null,
            spanDays = 1m
        };
    }

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = timeOff.Get(ctx.BizPK);
        if (ctx.Data == null)
            ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = ParsePayload(ctx.PayloadJson);
        if (req.BeginAt == null || req.FinishAt == null)
        {
            ctx.Error = "beginAt / finishAt required";
            return;
        }

        if (req.FinishAt < req.BeginAt)
        {
            ctx.Error = "finishAt must be >= beginAt";
            return;
        }

        if (string.IsNullOrWhiteSpace(req.Excuse))
        {
            ctx.Error = "excuse required";
            return;
        }

        var span = TimeOffService.ComputeSpanDays(req.BeginAt, req.FinishAt);
        if (span <= 0)
        {
            ctx.Error = "spanDays must be > 0";
            return;
        }

        Guid? procDef = null;
        if (Guid.TryParse(ctx.ProcessId, out var pid))
            procDef = pid;

        var row = new TimeOffEntity
        {
            ApplicantId = ctx.UserId,
            ApplicantName = ctx.UserName,
            LeaveKind = req.LeaveKind is >= 1 and <= 3 ? req.LeaveKind : 2,
            Excuse = req.Excuse!.Trim(),
            BeginAt = req.BeginAt,
            FinishAt = req.FinishAt,
            SpanDays = span,
            DocStatus = TimeOffStatus.Running,
            ProcDefId = procDef,
            ProcVer = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version,
            AppliedAt = DateTime.Now
        };
        row = timeOff.Insert(row);

        ctx.BizChannel = FormCode;
        ctx.BizPK = row.ToffId?.ToString("D") ?? "";
        ctx.BizType = TimeOffStatus.BusinessType;
        ctx.BizName = "请假申请";
        ctx.Conditions["span_days"] = row.SpanDays.ToString("0.##");
        ctx.Data = row;
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (ctx.Data is not TimeOffEntity row) return;
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId)) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        row.ProcInstId = iid;
        row.FlowStarted = 1;
        row.FlowProgress = BizFlowFields.FormatProgress(2, null);
        timeOff.Update(row);
        ctx.Data = row;
    }

    public override void OnFinish(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        var status = ResolveFinishStatus(ctx);
        if (status <= 0) return;
        timeOff.ApplyStatusByBizPK(ctx.BizPK, status, ctx.Kit);
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        timeOff.ApplyStatusByBizPK(ctx.BizPK, TimeOffStatus.Aborted, ctx.Kit);
    }

    public override void OnBackToModify(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        timeOff.ApplyStatusByBizPK(ctx.BizPK, TimeOffStatus.Running, ctx.Kit);
    }

    static int ResolveFinishStatus(SailApprovalBusinessContext ctx)
    {
        if (string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Approved, StringComparison.OrdinalIgnoreCase))
            return TimeOffStatus.Approved;
        if (string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Rejected, StringComparison.OrdinalIgnoreCase))
            return TimeOffStatus.Rejected;
        return 0;
    }

    static TimeOffSubmitPayload ParsePayload(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new TimeOffSubmitPayload();
        try
        {
            return JsonSerializer.Deserialize<TimeOffSubmitPayload>(json, JsonOpts) ?? new TimeOffSubmitPayload();
        }
        catch
        {
            return new TimeOffSubmitPayload();
        }
    }

    sealed class TimeOffSubmitPayload
    {
        public int LeaveKind { get; set; } = 2;
        public string? Excuse { get; set; }
        public DateTime? BeginAt { get; set; }
        public DateTime? FinishAt { get; set; }
    }
}
