using System.Text.Json;
using sailflow.biz.Approval;
using sailflow.demo.oa.Crm;

namespace sailflow.demo.oa.Erp;

/// <summary>ERP 单据通用 FormBiz：草稿已存在 → 提交置审批中并启流。</summary>
public sealed class DemoErpBillApproval : SailApprovalBusinessBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    readonly DemoErpBillService _bills;
    readonly string _kind;

    public DemoErpBillApproval(DemoErpBillService bills, string kind)
    {
        _bills = bills;
        _kind = kind;
        FormCode = DemoErpBillKinds.FormCodeOf(kind);
    }

    public override string FormCode { get; }

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = _bills.Get(ctx.BizPK);
        if (ctx.Data == null) ctx.Error = "not found";
    }

    public override void OnSubmit(SailApprovalBusinessContext ctx)
    {
        var req = Parse(ctx.PayloadJson);
        if (string.IsNullOrWhiteSpace(req.BillId))
        {
            ctx.Error = "billId required (save draft first)";
            return;
        }

        var row = _bills.Get(req.BillId);
        if (row == null)
        {
            ctx.Error = "bill not found";
            return;
        }

        if (!string.Equals(row.BillKind, _kind, StringComparison.OrdinalIgnoreCase))
        {
            ctx.Error = "bill kind mismatch";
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
        _bills.Update(row);

        ctx.BizChannel = FormCode;
        ctx.BizPK = row.BillId?.ToString("D") ?? "";
        ctx.BizType = "erp_" + _kind;
        ctx.BizName = string.IsNullOrWhiteSpace(row.Title) ? row.BillNo : row.Title;
        ctx.Conditions["amount"] = row.Amount.ToString("0.##");
        ctx.Data = row;
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (ctx.Data is not DemoErpBillEntity row) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        row.ProcInstId = iid;
        _bills.Update(row);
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
        _bills.ApplyStatusByBizPK(ctx.BizPK, status, ctx.Kit);
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        _bills.ApplyStatusByBizPK(ctx.BizPK, DemoDocStatus.Aborted, ctx.Kit);
    }

    static SubmitPayload Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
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
        public string? BillId { get; set; }
    }
}
