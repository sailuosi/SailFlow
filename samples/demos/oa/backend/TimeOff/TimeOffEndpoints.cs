using System.Text.Json;
using Microsoft.Extensions.Options;
using sailflow.demo.oa.Hosting;
using sailflow.demo.oa.WfShell;
using sailflow.result;

namespace sailflow.demo.oa.TimeOff;

public static class TimeOffEndpoints
{
    static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static IEndpointRouteBuilder MapTimeOffEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/oa/timeoff");

        api.MapGet("/list", (
            string? userId,
            HttpRequest request,
            DemoTimeOffService svc,
            IOptions<DemoHostOptions> opts) =>
        {
            var user = ResolveUser(request, userId, null, opts.Value);
            var items = svc.ListByApplicant(user.UserId);
            return Results.Ok(new { ok = true, items });
        });

        api.MapGet("/{id}", (string id, DemoTimeOffService svc) =>
        {
            var row = svc.Get(id);
            return row == null
                ? Results.NotFound(new { ok = false, message = "not found" })
                : Results.Ok(new { ok = true, item = row });
        });

        api.MapPost("/create", async (
            TimeOffCreateRequest body,
            HttpRequest request,
            FormBizSubmitHost host,
            IOptions<DemoHostOptions> opts,
            CancellationToken ct) =>
        {
            var user = ResolveUser(request, body.UserId, body.UserName, opts.Value);
            var processId = string.IsNullOrWhiteSpace(body.ProcessId)
                ? opts.Value.TimeOffProcessId
                : body.ProcessId!.Trim();

            var payload = JsonSerializer.Serialize(new
            {
                leaveKind = body.LeaveKind,
                excuse = body.Excuse,
                beginAt = body.BeginAt,
                finishAt = body.FinishAt,
                spanDays = body.SpanDays
            }, JsonOpts);

            var (ctx, exec) = await host.SubmitAndStartAsync(new SubmitBizFormRequest
            {
                FormCode = DemoTimeOffStatus.FormCode,
                ProcessId = processId,
                Version = string.IsNullOrWhiteSpace(body.Version) ? "1" : body.Version,
                PayloadJson = payload,
                UserId = user.UserId,
                UserName = user.UserName,
                AssigneeUserId = body.AssigneeUserId,
                AssigneeUserName = body.AssigneeUserName
            }, ct);

            if (!string.IsNullOrWhiteSpace(ctx.Error))
                return Results.BadRequest(new { ok = false, message = ctx.Error });

            var ok = exec is { Status: WfExecutedStatus.Success };
            return Results.Ok(new
            {
                ok,
                message = exec?.Message ?? ctx.Error,
                bizPK = ctx.BizPK,
                processInstanceId = ctx.ProcessInstanceId,
                item = ctx.Data
            });
        });

        return app;
    }

    static (string UserId, string UserName) ResolveUser(
        HttpRequest request,
        string? userId,
        string? userName,
        DemoHostOptions opts)
    {
        var headerUser = request.Headers["X-Demo-User"].FirstOrDefault();
        var headerName = request.Headers["X-Demo-User-Name"].FirstOrDefault();
        var id = !string.IsNullOrWhiteSpace(userId) ? userId!.Trim()
            : !string.IsNullOrWhiteSpace(headerUser) ? headerUser!.Trim()
            : opts.DefaultUserId;
        var name = !string.IsNullOrWhiteSpace(userName) ? userName!.Trim()
            : !string.IsNullOrWhiteSpace(headerName) ? headerName!.Trim()
            : opts.DefaultUserName;
        var hit = OaResourceService.SeedUsers
            .FirstOrDefault(u => string.Equals(u.UserId, id, StringComparison.OrdinalIgnoreCase));
        if (hit.UserId != null && string.IsNullOrWhiteSpace(userName) && string.IsNullOrWhiteSpace(headerName))
            name = hit.UserName;
        return (id, name);
    }

    public sealed class TimeOffCreateRequest
    {
        public int LeaveKind { get; set; } = 2;
        public string? Excuse { get; set; }
        public DateTime? BeginAt { get; set; }
        public DateTime? FinishAt { get; set; }
        public decimal SpanDays { get; set; }
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? AssigneeUserId { get; set; }
        public string? AssigneeUserName { get; set; }
    }
}
