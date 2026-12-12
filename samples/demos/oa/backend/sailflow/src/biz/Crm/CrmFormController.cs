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

        var processId = string.Equals(formCode, CrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase)
            ? opts.Value.CrmDealProcessId
            : string.Equals(formCode, CrmReceiptCodes.FormCode, StringComparison.OrdinalIgnoreCase)
                ? opts.Value.CrmReceiptProcessId
                : null;
        if (string.IsNullOrWhiteSpace(processId))
            return ResponseResult<object>.Error("unknown formCode or OaBiz process id missing");

        var payload = string.Equals(formCode, CrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase)
            ? JsonSerializer.Serialize(new { dealId = billId })
            : JsonSerializer.Serialize(new { receiptId = billId });

        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = formCode!,
            ProcessId = processId,
            Version = "1",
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
}
