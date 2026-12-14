using System.Text.Json;
using sailflow.biz.Approval;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;

namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>合同 FormBiz：读 Sa_CrmDeal；草稿再提交。</summary>
public sealed class CrmDealApproval(CrmSaDocStore docs) : SailFormBizHandlerBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public override string FormCode => CrmDealCodes.FormCode;

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = docs.GetDealBundle(ctx.BizPK);
        if (ctx.Data == null) ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = Parse(ctx.PayloadJson);
        var dealId = req.DealId ?? req.BillId;
        if (string.IsNullOrWhiteSpace(dealId))
        {
            ctx.Error = "dealId required (save draft first)";
            return;
        }

        var header = docs.GetDeal(dealId);
        if (header == null)
        {
            ctx.Error = "deal not found";
            return;
        }

        var status = CrmSaDocStore.AsInt(header.GetValueOrDefault("DocStatus"));
        if (status != BizDocStatus.Draft && status != BizDocStatus.Rejected)
        {
            ctx.Error = "only draft/rejected can submit";
            return;
        }

        var id = CrmSaDocStore.AsGuid(header[CrmSaDocStore.DealOid]) ?? Guid.Empty;
        Guid? procDef = Guid.TryParse(ctx.ProcessId, out var pid) ? pid : null;
        docs.SetDealRunning(id, procDef, ctx.Version);

        ctx.BizChannel = FormCode;
        ctx.BizPK = id.ToString("D");
        ctx.BizType = CrmDealCodes.BusinessType;
        var name = CrmSaDocStore.AsStr(header.GetValueOrDefault("DealName"));
        ctx.BizName = string.IsNullOrWhiteSpace(name)
            ? CrmSaDocStore.AsStr(header.GetValueOrDefault("DealNo"))
            : name;
        ctx.Conditions["amount"] = CrmSaDocStore.AsDec(header.GetValueOrDefault("Amount")).ToString("0.##");
        ctx.Data = docs.GetDealBundle(ctx.BizPK);
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (!Guid.TryParse(ctx.BizPK, out var id)) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        docs.SetDealProcInst(id, iid);
        docs.ApplyDealFlowFields(id, new BizFlowFields.Patch
        {
            FlowStarted = 1,
            ProcInstId = iid,
            FlowProgress = BizFlowFields.FormatProgress(2, null)
        });
        ctx.Data = docs.GetDealBundle(ctx.BizPK);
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
        docs.ApplyDealStatus(ctx.BizPK, status);
        if (Guid.TryParse(ctx.BizPK, out var id))
        {
            docs.ApplyDealFlowFields(id, new BizFlowFields.Patch
            {
                FlowProgress = BizFlowFields.FormatProgress(4, null),
                FlowStarted = 1
            });
        }
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        docs.ApplyDealStatus(ctx.BizPK, BizDocStatus.Aborted);
        if (Guid.TryParse(ctx.BizPK, out var id))
        {
            docs.ApplyDealFlowFields(id, new BizFlowFields.Patch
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
        public string? DealId { get; set; }
        public string? BillId { get; set; }
    }
}
