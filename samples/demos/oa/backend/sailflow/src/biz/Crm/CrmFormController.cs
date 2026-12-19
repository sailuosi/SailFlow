using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using sailflow.result;
using sailflow.utils;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>CRM FormBiz 提交（草稿由 Biz_ save/savefull 落库）。</summary>
[Authorize]
[ApiController]
[Route("api/CrmForm")]
public class CrmFormController(
    SailFormBizHost bizHost,
    CrmSaDocStore docs,
    IOptions<OaBizHostOptions> opts) : ControllerBase
{
    [HttpPost("submit")]
    public async Task<ResponseResult<object>> Submit([FromBody] JsonElement body)
    {
        var formCode = body.TryGetProperty("formCode", out var fc) ? fc.GetString() : null;
        var billId = body.TryGetProperty("billId", out var bi) ? bi.GetString()
            : body.TryGetProperty("dealId", out var di) ? di.GetString()
            : body.TryGetProperty("receiptId", out var ri) ? ri.GetString()
            : null;
        if (string.IsNullOrWhiteSpace(formCode) || string.IsNullOrWhiteSpace(billId))
            return ResponseResult<object>.Error("formCode and billId required");

        // 优先客户端传入（StartBind 解析结果）；缺省回落宿主配置
        var processId = body.TryGetProperty("processId", out var pidEl) ? pidEl.GetString() : null;
        var version = body.TryGetProperty("version", out var verEl) ? verEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(processId))
        {
            processId = string.Equals(formCode, CrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase)
                ? opts.Value.CrmDealProcessId
                : string.Equals(formCode, CrmReceiptCodes.FormCode, StringComparison.OrdinalIgnoreCase)
                    ? opts.Value.CrmReceiptProcessId
                    : null;
        }
        if (string.IsNullOrWhiteSpace(processId))
            return ResponseResult<object>.Error("unknown formCode or processId missing");

        var payload = string.Equals(formCode, CrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase)
            ? JsonSerializer.Serialize(new { dealId = billId })
            : JsonSerializer.Serialize(new { receiptId = billId });

        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = formCode!,
            ProcessId = processId,
            Version = string.IsNullOrWhiteSpace(version) ? "1" : version!,
            UserId = uid,
            UserName = uname,
            PayloadJson = payload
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

    /// <summary>
    /// StartBind Kit 已启流后回写业务单据状态（不二次 Start）。
    /// body: { formCode, billId, processId?, version?, processInstanceId }
    /// </summary>
    [HttpPost("afterStartBind")]
    public ResponseResult<object> AfterStartBind([FromBody] JsonElement body)
    {
        var formCode = body.TryGetProperty("formCode", out var fc) ? fc.GetString() : null;
        var billId = body.TryGetProperty("billId", out var bi) ? bi.GetString()
            : body.TryGetProperty("dealId", out var di) ? di.GetString()
            : body.TryGetProperty("receiptId", out var ri) ? ri.GetString()
            : null;
        var processInstanceId = body.TryGetProperty("processInstanceId", out var pi)
            ? pi.GetString()
            : null;
        var processId = body.TryGetProperty("processId", out var pidEl) ? pidEl.GetString() : null;
        var version = body.TryGetProperty("version", out var verEl) ? verEl.GetString() : "1";

        if (string.IsNullOrWhiteSpace(formCode) || string.IsNullOrWhiteSpace(billId)
            || string.IsNullOrWhiteSpace(processInstanceId))
            return ResponseResult<object>.Error("formCode, billId, processInstanceId required");
        if (!Guid.TryParse(billId, out var id) || !Guid.TryParse(processInstanceId, out var iid))
            return ResponseResult<object>.Error("billId / processInstanceId invalid");

        Guid? procDef = Guid.TryParse(processId, out var pd) ? pd : null;
        var processCode = body.TryGetProperty("processCode", out var pcEl) ? pcEl.GetString()
            : body.TryGetProperty("processKey", out var pkEl) ? pkEl.GetString()
            : null;
        var flowPatch = new BizFlowFields.Patch
        {
            FlowStarted = 1,
            ProcInstId = iid,
            FlowNo = string.IsNullOrWhiteSpace(processCode) ? null : processCode.Trim(),
            FlowProgress = BizFlowFields.FormatProgress(2, null)
        };
        if (string.Equals(formCode, CrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase))
        {
            var deny = docs.CheckDealCanBindStart(billId, iid);
            if (deny != null)
                return ResponseResult<object>.Error(deny);
            docs.SetDealRunning(id, procDef, version);
            docs.SetDealProcInst(id, iid);
            docs.ApplyDealFlowFields(id, flowPatch);
            return ResponseResult<object>.Success(docs.GetDealBundle(billId), "bound");
        }

        if (string.Equals(formCode, CrmReceiptCodes.FormCode, StringComparison.OrdinalIgnoreCase))
        {
            var deny = docs.CheckReceiptCanBindStart(billId, iid);
            if (deny != null)
                return ResponseResult<object>.Error(deny);
            docs.SetReceiptRunning(id, procDef, version);
            docs.SetReceiptProcInst(id, iid);
            docs.ApplyReceiptFlowFields(id, flowPatch);
            return ResponseResult<object>.Success(new { billId, processInstanceId }, "bound");
        }

        return ResponseResult<object>.Error("unknown formCode");
    }
}
