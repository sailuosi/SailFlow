using System.Text.Json;
using sailflow.biz.Approval;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;

namespace SleveenAdmin.Sailflow.Biz.PermRequest;

/// <summary>授权申请 FormBiz：创建即启流；通过后标记 Approved（授予由业务侧按 TargetKind 落地）。</summary>
public sealed class PermRequestApproval(PermRequestService store) : SailFormBizHandlerBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public override string BizChannel => PermRequestStatus.FormCode;

    public override void OnInit(SailApprovalBusinessContext ctx)
    {
        ctx.Data = new
        {
            targetKind = "Duty",
            targetCode = "",
            reason = "",
            expectedExpireAt = (DateTime?)null
        };
    }

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }
        ctx.Data = store.Get(ctx.BizPK);
        if (ctx.Data == null)
            ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = Parse(ctx.PayloadJson);
        if (string.IsNullOrWhiteSpace(req.TargetKind) ||
            (string.IsNullOrWhiteSpace(req.TargetCode) && req.TargetId == null))
        {
            ctx.Error = "targetKind + targetCode/targetId required";
            return;
        }
        if (string.IsNullOrWhiteSpace(req.Reason))
        {
            ctx.Error = "reason required";
            return;
        }
        if (req.ExpectedExpireAt != null && req.ExpectedExpireAt <= DateTime.Now)
        {
            ctx.Error = "expectedExpireAt must be in the future";
            return;
        }

        var applicantId = string.IsNullOrWhiteSpace(req.ApplicantId) ? ctx.UserId : req.ApplicantId!.Trim();
        var applicantName = string.IsNullOrWhiteSpace(req.ApplicantName) ? ctx.UserName : req.ApplicantName!.Trim();
        if (store.HasPending(applicantId, req.TargetKind!, req.TargetCode, req.TargetId))
        {
            ctx.Error = "同一目标已有待审批申请";
            return;
        }

        Guid? procDef = Guid.TryParse(ctx.ProcessId, out var pid) ? pid : null;
        var row = new PermRequestEntity
        {
            ApplicantId = applicantId,
            ApplicantName = applicantName,
            InitiatorId = ctx.UserId,
            TargetKind = req.TargetKind!.Trim(),
            TargetCode = req.TargetCode?.Trim(),
            TargetId = req.TargetId,
            Reason = req.Reason!.Trim(),
            ExpectedExpireAt = req.ExpectedExpireAt,
            DocStatus = PermRequestStatus.Running,
            ConstraintRuleCode = req.ConstraintRuleCode,
            ProcDefId = procDef,
            ProcVer = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version,
            AppliedAt = DateTime.Now
        };
        row = store.Insert(row);

        ctx.BizChannel = FormCode;
        ctx.BizPK = row.Id?.ToString("D") ?? "";
        ctx.BizType = PermRequestStatus.BusinessType;
        ctx.BizName = "授权申请";
        if (!string.IsNullOrWhiteSpace(row.ConstraintRuleCode))
            ctx.Conditions["constraintRule"] = row.ConstraintRuleCode;
        ctx.Data = row;
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (ctx.Data is not PermRequestEntity row) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        row.ProcInstId = iid;
        row.FlowStarted = 1;
        row.FlowProgress = BizFlowFields.FormatProgress(2, null);
        store.Update(row);
        ctx.Data = row;
    }

    public override void OnFinish(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        if (string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Approved, StringComparison.OrdinalIgnoreCase))
        {
            // 授予落地：PostType/Duty 由运维或后续钩子完成；此处先置通过。
            // 演示：将通过状态写回；岗位授予可在 starter 侧扩展。
            store.ApplyStatusByBizPK(ctx.BizPK, PermRequestStatus.Approved, ctx.Kit);
            return;
        }
        if (string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Rejected, StringComparison.OrdinalIgnoreCase))
            store.ApplyStatusByBizPK(ctx.BizPK, PermRequestStatus.Rejected, ctx.Kit);
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        store.ApplyStatusByBizPK(ctx.BizPK, PermRequestStatus.Withdrawn, ctx.Kit);
    }

    static PermRequestPayload Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new PermRequestPayload();
        try
        {
            return JsonSerializer.Deserialize<PermRequestPayload>(json, JsonOpts) ?? new PermRequestPayload();
        }
        catch
        {
            return new PermRequestPayload();
        }
    }

    sealed class PermRequestPayload
    {
        public string? ApplicantId { get; set; }
        public string? ApplicantName { get; set; }
        public string? TargetKind { get; set; }
        public string? TargetCode { get; set; }
        public Guid? TargetId { get; set; }
        public string? Reason { get; set; }
        public DateTime? ExpectedExpireAt { get; set; }
        public string? ConstraintRuleCode { get; set; }
    }
}
