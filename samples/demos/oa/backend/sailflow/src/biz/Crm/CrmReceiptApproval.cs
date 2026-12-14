using System.Text.Json;
using sailflow.biz.Approval;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;

namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>回款 FormBiz：须关联已通过合同；读 Sa_CrmReceipt。</summary>
public sealed class CrmReceiptApproval(CrmSaDocStore docs) : SailFormBizHandlerBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public override string FormCode => CrmReceiptCodes.FormCode;

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = docs.GetReceipt(ctx.BizPK);
        if (ctx.Data == null) ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = Parse(ctx.PayloadJson);
        var receiptId = req.ReceiptId ?? req.BillId;
        if (string.IsNullOrWhiteSpace(receiptId))
        {
            ctx.Error = "receiptId required (save draft first)";
            return;
        }

        var header = docs.GetReceipt(receiptId);
        if (header == null)
        {
            ctx.Error = "receipt not found";
            return;
        }

        var status = CrmSaDocStore.AsInt(header.GetValueOrDefault("DocStatus"));
        if (status != BizDocStatus.Draft && status != BizDocStatus.Rejected)
        {
            ctx.Error = "only draft/rejected can submit";
            return;
        }

        var dealOid = CrmSaDocStore.AsGuid(header.GetValueOrDefault("DealOID"));
        if (dealOid == null)
        {
            ctx.Error = "dealOID required on receipt";
            return;
        }

        var deal = docs.GetDeal(dealOid.Value.ToString("D"));
        if (deal == null)
        {
            ctx.Error = "linked deal not found";
            return;
        }

        if (CrmSaDocStore.AsInt(deal.GetValueOrDefault("DocStatus")) != BizDocStatus.Approved)
        {
            ctx.Error = "linked deal must be approved";
            return;
        }

        var id = CrmSaDocStore.AsGuid(header[CrmSaDocStore.ReceiptOid]) ?? Guid.Empty;
        Guid? procDef = Guid.TryParse(ctx.ProcessId, out var pid) ? pid : null;
        docs.SetReceiptRunning(id, procDef, ctx.Version);

        ctx.BizChannel = FormCode;
        ctx.BizPK = id.ToString("D");
        ctx.BizType = CrmReceiptCodes.BusinessType;
        ctx.BizName = CrmSaDocStore.AsStr(header.GetValueOrDefault("ReceiptNo"));
        ctx.Conditions["amount"] = CrmSaDocStore.AsDec(header.GetValueOrDefault("Amount")).ToString("0.##");
        ctx.Data = docs.GetReceipt(ctx.BizPK);
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (!Guid.TryParse(ctx.BizPK, out var id)) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        docs.SetReceiptProcInst(id, iid);
        docs.ApplyReceiptFlowFields(id, new BizFlowFields.Patch
        {
            FlowStarted = 1,
            ProcInstId = iid,
            FlowProgress = BizFlowFields.FormatProgress(2, null)
        });
        ctx.Data = docs.GetReceipt(ctx.BizPK);
    }

    public override void OnFinish(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        var status = string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Approved, StringComparison.OrdinalIgnoreCase)
            ? BizDocStatus.Approved
            : string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Rejected, StringComparison.OrdinalIgnoreCase)
                ? BizDocStatus.Rejected
                : 0;
        if (status <= 0) return;
        docs.ApplyReceiptStatus(ctx.BizPK, status);
        if (Guid.TryParse(ctx.BizPK, out var id))
        {
            docs.ApplyReceiptFlowFields(id, new BizFlowFields.Patch
            {
                FlowProgress = BizFlowFields.FormatProgress(4, null),
                FlowStarted = 1
            });
        }
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        docs.ApplyReceiptStatus(ctx.BizPK, BizDocStatus.Aborted);
        if (Guid.TryParse(ctx.BizPK, out var id))
        {
            docs.ApplyReceiptFlowFields(id, new BizFlowFields.Patch
            {
                FlowProgress = BizFlowFields.FormatProgress(6, null),
                FlowStarted = 1
            });
        }
    }

    static SubmitPayload Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<SubmitPayload>(json, JsonOpts) ?? new(); }
        catch { return new(); }
    }

    sealed class SubmitPayload
    {
        public string? ReceiptId { get; set; }
        public string? BillId { get; set; }
    }
}
