using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using sailflow.result;
using sailflow.utils;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>ERP FormBiz 提交入口（草稿已由 Biz_ save/savefull 落库）。</summary>
[Authorize]
[ApiController]
[Route("api/ErpForm")]
public class ErpFormSubmitController(
    SailFormBizHost bizHost,
    ErpDocStore docs,
    IOptions<OaBizHostOptions> opts) : ControllerBase
{
    [HttpPost("kinds")]
    public ResponseResult<object> Kinds()
        => ResponseResult<object>.Success(ErpDocCatalog.All.Select(x => new
        {
            kind = x.Kind,
            formCode = x.FormCode,
            title = x.Title
        }));

    [HttpPost("submit")]
    public async Task<ResponseResult<object>> Submit([FromBody] JsonElement body)
    {
        var formCode = body.TryGetProperty("formCode", out var fc) ? fc.GetString() : null;
        var billId = body.TryGetProperty("billId", out var bi) ? bi.GetString() : null;
        if (string.IsNullOrWhiteSpace(formCode) || string.IsNullOrWhiteSpace(billId))
            return ResponseResult<object>.Error("formCode and billId required");

        var meta = ErpDocCatalog.ByFormCode(formCode);
        if (meta == null) return ResponseResult<object>.Error("unknown formCode");
        if (string.IsNullOrWhiteSpace(opts.Value.ErpBillProcessId))
            return ResponseResult<object>.Error("OaBiz:ErpBillProcessId missing");

        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = meta.FormCode,
            ProcessId = opts.Value.ErpBillProcessId,
            Version = "1",
            UserId = uid,
            UserName = uname,
            PayloadJson = JsonSerializer.Serialize(new { billId })
        });
        if (!string.IsNullOrWhiteSpace(ctx.Error))
            return ResponseResult<object>.Error(ctx.Error);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            return ResponseResult<object>.Error(exec?.Message ?? "start failed");
        return ResponseResult<object>.Success(new
        {
            bizPK = ctx.BizPK,
            processInstanceId = ctx.ProcessInstanceId,
            item = ctx.Data
        });
    }

    /// <summary>StartBind Kit 已启流后回写 ERP 单据（不二次 Start）。</summary>
    [HttpPost("afterStartBind")]
    public ResponseResult<object> AfterStartBind([FromBody] JsonElement body)
    {
        var formCode = body.TryGetProperty("formCode", out var fc) ? fc.GetString() : null;
        var billId = body.TryGetProperty("billId", out var bi) ? bi.GetString() : null;
        var processInstanceId = body.TryGetProperty("processInstanceId", out var pi) ? pi.GetString() : null;
        var processId = body.TryGetProperty("processId", out var pidEl) ? pidEl.GetString() : null;
        var version = body.TryGetProperty("version", out var verEl) ? verEl.GetString() : "1";
        var processCode = body.TryGetProperty("processCode", out var pcEl) ? pcEl.GetString()
            : body.TryGetProperty("processKey", out var pkEl) ? pkEl.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(formCode) || string.IsNullOrWhiteSpace(billId)
            || string.IsNullOrWhiteSpace(processInstanceId))
            return ResponseResult<object>.Error("formCode, billId, processInstanceId required");
        if (!Guid.TryParse(billId, out var id) || !Guid.TryParse(processInstanceId, out var iid))
            return ResponseResult<object>.Error("billId / processInstanceId invalid");

        var meta = ErpDocCatalog.ByFormCode(formCode);
        if (meta == null) return ResponseResult<object>.Error("unknown formCode");

        var deny = docs.CheckCanBindStart(meta, billId, iid);
        if (deny != null) return ResponseResult<object>.Error(deny);

        Guid? procDef = Guid.TryParse(processId, out var pd) ? pd : null;
        docs.SetRunning(meta, id, procDef, version);
        docs.SetProcInst(meta, id, iid);
        docs.ApplyFlowFields(meta, id, new BizFlowFields.Patch
        {
            FlowStarted = 1,
            ProcInstId = iid,
            FlowNo = string.IsNullOrWhiteSpace(processCode) ? meta.FormCode : processCode.Trim(),
            FlowProgress = BizFlowFields.FormatProgress(2, null)
        });
        return ResponseResult<object>.Success(docs.GetBundle(meta, billId), "bound");
    }
}
