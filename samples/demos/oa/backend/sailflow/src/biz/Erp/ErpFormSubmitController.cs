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
}
