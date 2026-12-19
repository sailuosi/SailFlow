using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using sailflow.result;
using sailflow.utils;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Biz.TimeOff;

/// <summary>请假：草稿保存后走发起绑定启流。FormCode=TimeOff。路由 api/TimeOff。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class TimeOffController(
    TimeOffService timeOff,
    SailFormBizHost bizHost,
    IOptions<OaBizHostOptions> opts) : ControllerBase
{
    public sealed class CreateRequest
    {
        public int LeaveKind { get; set; } = 2;
        public string? Excuse { get; set; }
        public DateTime? BeginAt { get; set; }
        public DateTime? FinishAt { get; set; }
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
    }

    [HttpPost]
    public ResponseResult<List<TimeOffEntity>> List([FromBody] Dictionary<string, string?>? body)
    {
        var userId = body != null && body.TryGetValue("userId", out var u) ? u : null;
        if (string.IsNullOrWhiteSpace(userId))
            SailAuthIdentity.BindCreator(User, out userId, out _);
        return ResponseResult<List<TimeOffEntity>>.Success(timeOff.ListByApplicant(userId));
    }

    [HttpGet]
    public ResponseResult<TimeOffEntity> Get(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return ResponseResult<TimeOffEntity>.Error("id required");
        var row = timeOff.Get(id);
        return row == null
            ? ResponseResult<TimeOffEntity>.Error("not found")
            : ResponseResult<TimeOffEntity>.Success(row);
    }

    [HttpPost]
    public ResponseResult<TimeOffEntity> SaveDraft([FromBody] CreateRequest? req)
    {
        if (req == null)
            return ResponseResult<TimeOffEntity>.Error("body required");
        var err = ValidateDraft(req);
        if (err != null)
            return ResponseResult<TimeOffEntity>.Error(err);

        SailAuthIdentity.BindCreator(User, out var account, out var displayName);
        var span = TimeOffService.ComputeSpanDays(req.BeginAt, req.FinishAt);
        var row = timeOff.Insert(new TimeOffEntity
        {
            ApplicantId = account,
            ApplicantName = displayName,
            LeaveKind = req.LeaveKind is >= 1 and <= 3 ? req.LeaveKind : 2,
            Excuse = req.Excuse!.Trim(),
            BeginAt = req.BeginAt,
            FinishAt = req.FinishAt,
            SpanDays = span,
            DocStatus = TimeOffStatus.Draft,
            AppliedAt = DateTime.Now
        });
        return ResponseResult<TimeOffEntity>.Success(row, "saved");
    }

    [HttpPost]
    public ResponseResult<TimeOffEntity> AfterStartBind([FromBody] AfterStartBindRequest? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.BillId) || string.IsNullOrWhiteSpace(req.ProcessInstanceId))
            return ResponseResult<TimeOffEntity>.Error("billId and processInstanceId required");
        if (!Guid.TryParse(req.ProcessInstanceId, out var iid))
            return ResponseResult<TimeOffEntity>.Error("processInstanceId invalid");
        var deny = timeOff.CheckCanBindStart(req.BillId, iid);
        if (deny != null)
            return ResponseResult<TimeOffEntity>.Error(deny);
        var row = timeOff.Get(req.BillId);
        if (row == null)
            return ResponseResult<TimeOffEntity>.Error("not found");
        Guid? procDef = Guid.TryParse(req.ProcessId, out var pd) ? pd : null;
        timeOff.BindStart(row, iid, procDef, req.Version, req.ProcessCode ?? req.ProcessKey);
        return ResponseResult<TimeOffEntity>.Success(timeOff.Get(req.BillId) ?? row, "bound");
    }

    [HttpPost]
    public async Task<ResponseResult<TimeOffEntity>> Create([FromBody] CreateRequest? req)
    {
        if (req == null)
            return ResponseResult<TimeOffEntity>.Error("body required");

        SailAuthIdentity.BindCreator(User, out var account, out var displayName);
        var processId = string.IsNullOrWhiteSpace(req.ProcessId)
            ? opts.Value.TimeOffProcessId
            : req.ProcessId!.Trim();

        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = TimeOffStatus.FormCode,
            ProcessId = processId,
            Version = string.IsNullOrWhiteSpace(req.Version) ? "1" : req.Version,
            UserId = account,
            UserName = displayName,
            PayloadJson = JsonSerializer.Serialize(new
            {
                leaveKind = req.LeaveKind,
                excuse = req.Excuse,
                beginAt = req.BeginAt,
                finishAt = req.FinishAt,
                spanDays = TimeOffService.ComputeSpanDays(req.BeginAt, req.FinishAt)
            })
        });

        if (!string.IsNullOrWhiteSpace(ctx.Error))
            return ResponseResult<TimeOffEntity>.Error(ctx.Error);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            return ResponseResult<TimeOffEntity>.Error(exec?.Message ?? "StartProcess failed");

        var row = ctx.Data as TimeOffEntity ?? timeOff.Get(ctx.BizPK);
        return row == null
            ? ResponseResult<TimeOffEntity>.Error("row missing")
            : ResponseResult<TimeOffEntity>.Success(row, "created");
    }

    public sealed class UpdateRequest
    {
        public string? Id { get; set; }
        public int LeaveKind { get; set; } = 2;
        public string? Excuse { get; set; }
        public DateTime? BeginAt { get; set; }
        public DateTime? FinishAt { get; set; }
    }

    /// <summary>驳回后改单（仅审批中/驳回可改；勿业务侧 Complete）。</summary>
    [HttpPost]
    public ResponseResult<TimeOffEntity> Update([FromBody] UpdateRequest? req)
    {
        if (string.IsNullOrWhiteSpace(req?.Id))
            return ResponseResult<TimeOffEntity>.Error("id required");
        SailAuthIdentity.BindCreator(User, out var uid, out _);
        var row = timeOff.Get(req.Id);
        if (row == null) return ResponseResult<TimeOffEntity>.Error("not found");
        if (!string.Equals(row.ApplicantId, uid, StringComparison.OrdinalIgnoreCase))
            return ResponseResult<TimeOffEntity>.Error("仅申请人可改单");
        if (row.DocStatus is not (TimeOffStatus.Draft or TimeOffStatus.Running or TimeOffStatus.Rejected))
            return ResponseResult<TimeOffEntity>.Error("仅草稿、审批中或已驳回可改");
        if (req.BeginAt == null || req.FinishAt == null)
            return ResponseResult<TimeOffEntity>.Error("beginAt / finishAt required");
        if (req.FinishAt < req.BeginAt)
            return ResponseResult<TimeOffEntity>.Error("finishAt must be >= beginAt");
        if (string.IsNullOrWhiteSpace(req.Excuse))
            return ResponseResult<TimeOffEntity>.Error("excuse required");

        row.LeaveKind = req.LeaveKind is >= 1 and <= 3 ? req.LeaveKind : 2;
        row.Excuse = req.Excuse.Trim();
        row.BeginAt = req.BeginAt;
        row.FinishAt = req.FinishAt;
        row.SpanDays = TimeOffService.ComputeSpanDays(req.BeginAt, req.FinishAt);
        timeOff.Update(row);
        return ResponseResult<TimeOffEntity>.Success(row, "updated");
    }

    static string? ValidateDraft(CreateRequest req)
    {
        if (req.BeginAt == null || req.FinishAt == null) return "beginAt / finishAt required";
        if (req.FinishAt < req.BeginAt) return "finishAt must be >= beginAt";
        if (string.IsNullOrWhiteSpace(req.Excuse)) return "excuse required";
        if (TimeOffService.ComputeSpanDays(req.BeginAt, req.FinishAt) <= 0) return "spanDays must be > 0";
        return null;
    }

    public sealed class AfterStartBindRequest
    {
        public string? BillId { get; set; }
        public string? ProcessInstanceId { get; set; }
        public string? ProcessId { get; set; }
        public string? ProcessCode { get; set; }
        public string? ProcessKey { get; set; }
        public string? Version { get; set; }
    }
}
