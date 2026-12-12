using System.Text.Json;
using sailflow.biz.Approval;

namespace sailflow.demo.oa.Crm;

public sealed class DemoCrmReceiptApproval(DemoCrmReceiptService receipts) : SailApprovalBusinessBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public override string FormCode => DemoCrmReceiptCodes.FormCode;

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = receipts.Get(ctx.BizPK);
        if (ctx.Data == null) ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = Parse(ctx.PayloadJson);
        if (string.IsNullOrWhiteSpace(req.ReceiptId))
        {
            ctx.Error = "receiptId required (save draft first)";
            return;
        }

        var row = receipts.Get(req.ReceiptId);
        if (row == null)
        {
            ctx.Error = "receipt not found";
            return;
        }

        if (row.DocStatus != DemoDocStatus.Draft && row.DocStatus != DemoDocStatus.Rejected)
        {
            ctx.Error = "only draft/rejected can submit";
            return;
        }

        if (row.DealId == null)
        {
            ctx.Error = "dealId required on receipt";
            return;
        }

        if (Guid.TryParse(ctx.ProcessId, out var pid))
            row.ProcDefId = pid;
        row.ProcVer = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version;
        row.DocStatus = DemoDocStatus.Running;
        receipts.Update(row);

        ctx.BizChannel = FormCode;
        ctx.BizPK = row.ReceiptId?.ToString("D") ?? "";
        ctx.BizType = DemoCrmReceiptCodes.BusinessType;
        ctx.BizName = row.ReceiptNo;
        ctx.Conditions["amount"] = row.Amount.ToString("0.##");
        ctx.Data = row;
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (ctx.Data is not DemoCrmReceiptEntity row) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        row.ProcInstId = iid;
        receipts.Update(row);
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
        receipts.ApplyStatusByBizPK(ctx.BizPK, status, ctx.Kit);
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        receipts.ApplyStatusByBizPK(ctx.BizPK, DemoDocStatus.Aborted, ctx.Kit);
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
        public string? ReceiptId { get; set; }
    }
}
