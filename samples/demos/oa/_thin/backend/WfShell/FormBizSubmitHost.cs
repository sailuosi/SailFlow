using sailflow.biz.Approval;
using sailflow.result;
using sailflow.service;
using sailflow.utils;

namespace sailflow.demo.oa.WfShell;

public sealed class SubmitBizFormRequest
{
    public string FormCode { get; set; } = "";
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? PayloadJson { get; set; }
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string? AssigneeUserId { get; set; }
    public string? AssigneeUserName { get; set; }
}

/// <summary>OnSubmit → StartProcess → OnStarted。</summary>
public sealed class FormBizSubmitHost(
    SailApprovalBusinessRegistry registry,
    IWorkflowService wf)
{
    public async Task<(SailApprovalBusinessContext Ctx, WfExecutedResult? Exec)> SubmitAndStartAsync(
        SubmitBizFormRequest req,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.FormCode))
            throw new ArgumentException("FormCode required", nameof(req));
        if (string.IsNullOrWhiteSpace(req.ProcessId))
            throw new ArgumentException("ProcessId required", nameof(req));

        var handler = registry.GetRequired(req.FormCode);
        var ctx = new SailApprovalBusinessContext
        {
            FormCode = req.FormCode.Trim(),
            UserId = req.UserId ?? "",
            UserName = req.UserName ?? "",
            ProcessId = req.ProcessId!,
            Version = string.IsNullOrWhiteSpace(req.Version) ? "1" : req.Version!,
            BizChannel = req.FormCode.Trim(),
            PayloadJson = req.PayloadJson
        };

        handler.OnSubmit(ctx);
        if (!string.IsNullOrWhiteSpace(ctx.Error))
            return (ctx, null);

        EnsureFirstHopPerformers(ctx, req);

        var exec = await wf.StartProcessAsync(ctx.ToRunner(), ct).ConfigureAwait(false);
        if (exec.Status == WfExecutedStatus.Success
            && !string.IsNullOrWhiteSpace(exec.ProcessInstanceIdStarted))
        {
            ctx.ProcessInstanceId = exec.ProcessInstanceIdStarted.Trim();
            handler.OnStarted(ctx);
        }

        return (ctx, exec);
    }

    void EnsureFirstHopPerformers(SailApprovalBusinessContext ctx, SubmitBizFormRequest req)
    {
        if (ctx.NextActivityPerformers is { Count: > 0 })
            return;
        if (string.IsNullOrWhiteSpace(ctx.ProcessId))
            return;

        var assigneeId = !string.IsNullOrWhiteSpace(req.AssigneeUserId)
            ? req.AssigneeUserId!.Trim()
            : ctx.UserId;
        var assigneeName = !string.IsNullOrWhiteSpace(req.AssigneeUserName)
            ? req.AssigneeUserName!.Trim()
            : string.IsNullOrWhiteSpace(ctx.UserName) ? assigneeId : ctx.UserName;
        if (string.IsNullOrWhiteSpace(assigneeId))
            return;

        try
        {
            var ver = string.IsNullOrWhiteSpace(ctx.Version) ? "1" : ctx.Version;
            var tasks = wf.GetTaskActivityList(ctx.ProcessId, ver);
            var first = tasks?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a?.ActivityId));
            if (first == null)
            {
                var act = wf.GetFirstActivity(ctx.ProcessId, ver);
                if (act == null || string.IsNullOrWhiteSpace(act.ActivityId))
                    return;
                first = act;
            }

            ctx.NextActivityPerformers = new Dictionary<string, PerformerList>
            {
                [first.ActivityId!] = new PerformerList { new Performer(assigneeId, assigneeName) }
            };
        }
        catch
        {
            /* 定义缺失时交给引擎报错 */
        }
    }
}
