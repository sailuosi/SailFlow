using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.result;
using SleveenAdmin.Foundation.Access;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Biz.PermRequest;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/oa-access/perm-requests")]
public sealed class PermRequestController(
    PermRequestService store,
    SailFormBizHost bizHost) : ControllerBase
{
    const string DefaultProcessId = "perm-request";

    [HttpGet]
    [Permission(OaAccessPermissionCodes.PermRequestsView)]
    public IActionResult List() => Ok(store.List());

    [HttpGet("{id}")]
    [Permission(OaAccessPermissionCodes.PermRequestsView)]
    public IActionResult Get(string id)
    {
        var row = store.Get(id);
        return row is null ? NotFound() : Ok(row);
    }

    [HttpGet("candidates")]
    [Permission(OaAccessPermissionCodes.PermRequestsEdit)]
    public IActionResult Candidates() => Ok(new
    {
        duties = Array.Empty<object>(),
        postTypes = Array.Empty<object>()
    });

    [HttpPost]
    [Permission(OaAccessPermissionCodes.PermRequestsEdit)]
    public async Task<IActionResult> Create([FromBody] CreateBody? body)
    {
        if (body == null) return BadRequest("body required");
        SailAuthIdentity.BindCreator(User, out var account, out var displayName);
        var processId = string.IsNullOrWhiteSpace(body.ProcessId) ? DefaultProcessId : body.ProcessId!.Trim();

        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = PermRequestStatus.FormCode,
            ProcessId = processId,
            Version = string.IsNullOrWhiteSpace(body.Version) ? "1" : body.Version,
            UserId = account,
            UserName = displayName,
            PayloadJson = JsonSerializer.Serialize(new
            {
                applicantId = body.ApplicantId,
                applicantName = body.ApplicantName,
                targetKind = body.TargetKind,
                targetCode = body.TargetCode,
                targetId = body.TargetId,
                reason = body.Reason,
                expectedExpireAt = body.ExpectedExpireAt,
                constraintRuleCode = body.ConstraintRuleCode
            })
        });

        if (!string.IsNullOrWhiteSpace(ctx.Error))
            return BadRequest(ctx.Error);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            return BadRequest(exec?.Message ?? "StartProcess failed");

        var row = ctx.Data as PermRequestEntity ?? store.Get(ctx.BizPK);
        return Ok(row);
    }

    [HttpPost("{id}/withdraw")]
    [Permission(OaAccessPermissionCodes.PermRequestsEdit)]
    public IActionResult Withdraw(string id)
    {
        var row = store.Get(id) ?? throw new InvalidOperationException("不存在");
        SailAuthIdentity.BindCreator(User, out var account, out _);
        if (!string.Equals(row.ApplicantId, account, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(row.InitiatorId, account, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("只能撤回自己的申请");
        if (row.DocStatus != PermRequestStatus.Running)
            throw new InvalidOperationException("仅待审批可撤回");
        row.DocStatus = PermRequestStatus.Withdrawn;
        store.Update(row);
        return Ok();
    }

    public sealed class CreateBody
    {
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
        public string? ApplicantId { get; set; }
        public string? ApplicantName { get; set; }
        public string? TargetKind { get; set; }
        public string? TargetCode { get; set; }
        public Guid? TargetId { get; set; }
        public string? Reason { get; set; }
        public DateTime? ExpectedExpireAt { get; set; }
        public string? ConstraintRuleCode { get; set; }
    }
}
