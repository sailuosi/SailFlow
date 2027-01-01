using System.Text.Json;
using sailflow.biz.Approval;
using SleveenAdmin.Sailflow.Biz.Crm;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>分表单据 FormBiz 基类。每个 FormCode 一个薄子类，Approved 时同事务过账。</summary>
public abstract class ErpDocApprovalHandler : SailFormBizHandlerBase
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    readonly ErpDocStore _docs;
    readonly ErpStockPosting _posting;
    readonly ErpDocCatalog.DocMeta _meta;

    protected ErpDocApprovalHandler(ErpDocStore docs, ErpStockPosting posting, ErpDocCatalog.DocMeta meta)
    {
        _docs = docs;
        _posting = posting;
        _meta = meta;
        BizChannel = meta.FormCode;
    }

    public override string BizChannel { get; }

    public override void OnQuery(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK))
        {
            ctx.Error = "BizPK required";
            return;
        }

        ctx.Data = _docs.GetBundle(_meta, ctx.BizPK);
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

        var header = _docs.GetHeader(_meta, req.BillId);
        if (header == null)
        {
            ctx.Error = "bill not found";
            return;
        }

        var status = ErpDocStore.AsInt(header.GetValueOrDefault("DocStatus"));
        if (status != BizDocStatus.Draft && status != BizDocStatus.Rejected)
        {
            ctx.Error = "only draft/rejected can submit";
            return;
        }

        var id = ErpDocStore.AsGuid(header[_meta.HeaderOid]) ?? Guid.Empty;
        Guid? procDef = Guid.TryParse(ctx.ProcessId, out var pid) ? pid : null;
        _docs.SetRunning(_meta, id, procDef, ctx.Version);

        ctx.BizChannel = FormCode;
        ctx.BizPK = id.ToString("D");
        ctx.BizType = "erp_" + _meta.Kind;
        ctx.BizName = string.IsNullOrWhiteSpace(ErpDocStore.AsStr(header.GetValueOrDefault("Title")))
            ? ErpDocStore.AsStr(header.GetValueOrDefault("BillNo"))
            : ErpDocStore.AsStr(header.GetValueOrDefault("Title"));
        ctx.Conditions["amount"] = ErpDocStore.AsDec(header.GetValueOrDefault("Amount")).ToString("0.##");
        ctx.Data = _docs.GetBundle(_meta, ctx.BizPK);
    }

    public override void OnStarted(SailApprovalBusinessContext ctx)
    {
        if (!Guid.TryParse(ctx.BizPK, out var id)) return;
        if (!Guid.TryParse(ctx.ProcessInstanceId, out var iid)) return;
        _docs.SetProcInst(_meta, id, iid, ctx.Kit);
        _docs.ApplyFlowFields(_meta, id, new BizFlowFields.Patch
        {
            FlowStarted = 1,
            ProcInstId = iid,
            FlowNo = _meta.FormCode,
            FlowProgress = BizFlowFields.FormatProgress(2, null)
        }, ctx.Kit);
        ctx.Data = _docs.GetBundle(_meta, ctx.BizPK, ctx.Kit);
    }

    public override void OnFinish(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        if (ctx.Kit == null)
            throw new InvalidOperationException("Erp OnFinish requires ctx.Kit");
        var status = string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Approved, StringComparison.OrdinalIgnoreCase)
            ? BizDocStatus.Approved
            : string.Equals(ctx.Outcome, ApprovalOutcomeCodes.Rejected, StringComparison.OrdinalIgnoreCase)
                ? BizDocStatus.Rejected
                : 0;
        if (status <= 0) return;
        _docs.ApplyStatus(_meta, ctx.BizPK, status, ctx.Kit);
        if (Guid.TryParse(ctx.BizPK, out var id))
        {
            _docs.ApplyFlowFields(_meta, id, new BizFlowFields.Patch
            {
                FlowProgress = BizFlowFields.FormatProgress(4, null),
                FlowStarted = 1
            }, ctx.Kit);
        }
        if (status == BizDocStatus.Approved)
            _posting.PostIfNeeded(_meta, ctx.BizPK, ctx.Kit);
    }

    public override void OnAborted(SailApprovalBusinessContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.BizPK)) return;
        if (ctx.Kit == null)
            throw new InvalidOperationException("Erp OnAborted requires ctx.Kit");
        _docs.ApplyStatus(_meta, ctx.BizPK, BizDocStatus.Aborted, ctx.Kit);
        if (Guid.TryParse(ctx.BizPK, out var id))
        {
            _docs.ApplyFlowFields(_meta, id, new BizFlowFields.Patch
            {
                FlowProgress = BizFlowFields.FormatProgress(6, null),
                FlowStarted = 1
            }, ctx.Kit);
        }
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
