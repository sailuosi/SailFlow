using System.Text.Json;
using sailflow.biz.Approval;

namespace sailflow.demo.oa.Crm;

/// <summary>合同：草稿已存在 → OnSubmit 置审批中并启流。</summary>
public sealed class DemoCrmDealApproval(DemoCrmDealService deals) : SailApprovalBusinessBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public override string FormCode => DemoCrmDealCodes.FormCode;

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = deals.Get(ctx.BizPK);
        if (ctx.Data == null) ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = Parse(ctx.PayloadJson);
        if (string.IsNullOrWhiteSpace(req.DealId))
        {
            ctx.Error = "dealId required (save draft first)";
            return;
        }

        var row = deals.Get(req.DealId);
        if (row == null)
        {
            ctx.Error = "deal not found";
            return;
        }

        if (row.DocStatus != DemoDocStatus.Draft && row.DocStatus != DemoDocStatus.Rejected)
        {
            ctx.Error = "only draft/rejected can submit";
            return;
        }

        if (Guid.TryParse(ctx.ProcessId, out var pid))
            row.ProcDefId = pid;
        row.ProcVer = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version;
        row.DocStatus = DemoDocStatus.Running;
        deals.Update(row);

        ctx.BizChannel = FormCode;
        ctx.BizPK = row.DealId?.ToString("D") ?? "";
        ctx.BizType = DemoCrmDealCodes.BusinessType;
        ctx.BizName = string.IsNullOrWhiteSpace(row.DealName) ? row.DealNo : row.DealName;
        ctx.Conditions["amount"] = row.Amount.ToString("0.##");
        ctx.Data = row;
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (ctx.Data is not DemoCrmDealEntity row) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        row.ProcInstId = iid;
        deals.Update(row);
        ctx.Data = row;
    }

    public override void OnFinish(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        var status = string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Approved, StringComparison.OrdinalIgnoreCase)
            ? DemoDocStatus.Approved
            : string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Rejected, StringComparison.OrdinalIgnoreCase)
                ? DemoDocStatus.Rejected
                : 0;
        if (status <= 0) return;
        deals.ApplyStatusByBizPK(ctx.BizPK, status, ctx.Kit);
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        deals.ApplyStatusByBizPK(ctx.BizPK, DemoDocStatus.Aborted, ctx.Kit);
    }

    static SubmitPayload Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new SubmitPayload();
        try
        {
            return JsonSerializer.Deserialize<SubmitPayload>(json, JsonOpts) ?? new();
        }
        catch
        {
            return new();
        }
    }

    sealed class SubmitPayload
    {
        public string? DealId { get; set; }
    }
}
