using System.Text.Json;
using Microsoft.Extensions.Options;
using sailflow.demo.oa.Hosting;
using sailflow.demo.oa.WfShell;
using sailflow.result;

namespace sailflow.demo.oa.Crm;

public static class CrmEndpoints
{
    static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static IEndpointRouteBuilder MapCrmEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/oa/crm");

        // —— 漏斗 CRUD ——
        api.MapGet("/leads", (DemoCrmFunnelService funnel) =>
            Results.Ok(new { ok = true, items = funnel.ListLeads() }));
        api.MapPost("/leads", (DemoCrmLeadEntity body, HttpRequest req, DemoCrmFunnelService funnel, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, body.OwnerId, body.OwnerName, opts.Value);
            body.OwnerId = u.UserId;
            body.OwnerName = u.UserName;
            return Results.Ok(new { ok = true, item = funnel.SaveLead(body) });
        });

        api.MapGet("/accounts", (DemoCrmFunnelService funnel) =>
            Results.Ok(new { ok = true, items = funnel.ListAccounts() }));
        api.MapPost("/accounts", (DemoCrmAccountEntity body, HttpRequest req, DemoCrmFunnelService funnel, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, body.OwnerId, body.OwnerName, opts.Value);
            body.OwnerId = u.UserId;
            body.OwnerName = u.UserName;
            return Results.Ok(new { ok = true, item = funnel.SaveAccount(body) });
        });

        api.MapGet("/contacts", (DemoCrmFunnelService funnel) =>
            Results.Ok(new { ok = true, items = funnel.ListContacts() }));
        api.MapPost("/contacts", (DemoCrmContactEntity body, HttpRequest req, DemoCrmFunnelService funnel, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, body.OwnerId, null, opts.Value);
            body.OwnerId = u.UserId;
            return Results.Ok(new { ok = true, item = funnel.SaveContact(body) });
        });

        api.MapGet("/opps", (DemoCrmFunnelService funnel) =>
            Results.Ok(new { ok = true, items = funnel.ListOpps() }));
        api.MapPost("/opps", (DemoCrmOppEntity body, HttpRequest req, DemoCrmFunnelService funnel, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, body.OwnerId, body.OwnerName, opts.Value);
            body.OwnerId = u.UserId;
            body.OwnerName = u.UserName;
            return Results.Ok(new { ok = true, item = funnel.SaveOpp(body) });
        });

        // —— 合同 ——
        api.MapGet("/deals", (string? userId, HttpRequest req, DemoCrmDealService deals, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, userId, null, opts.Value);
            return Results.Ok(new { ok = true, items = deals.List(u.UserId) });
        });
        api.MapGet("/deals/{id}", (string id, DemoCrmDealService deals) =>
        {
            var row = deals.Get(id);
            return row == null
                ? Results.NotFound(new { ok = false, message = "not found" })
                : Results.Ok(new { ok = true, item = row });
        });
        api.MapPost("/deals/save", (DemoCrmDealEntity body, HttpRequest req, DemoCrmDealService deals, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, body.OwnerId, body.OwnerName, opts.Value);
            if (body.DealId == null || body.DealId == Guid.Empty)
            {
                body.OwnerId = u.UserId;
                body.OwnerName = u.UserName;
                body.DocStatus = DemoDocStatus.Draft;
                body = deals.Insert(body);
            }
            else
            {
                var existing = deals.Get(body.DealId.Value.ToString("D"));
                if (existing == null)
                    return Results.NotFound(new { ok = false, message = "not found" });
                if (existing.DocStatus is not (DemoDocStatus.Draft or DemoDocStatus.Rejected))
                    return Results.BadRequest(new { ok = false, message = "only draft/rejected editable" });
                existing.DealName = body.DealName;
                existing.AccountId = body.AccountId;
                existing.AccountName = body.AccountName;
                existing.Amount = body.Amount;
                existing.DiscountPct = body.DiscountPct;
                existing.SignPartyA = body.SignPartyA;
                existing.SignPartyB = body.SignPartyB;
                existing.Remark = body.Remark;
                if (existing.DocStatus == DemoDocStatus.Rejected)
                    existing.DocStatus = DemoDocStatus.Draft;
                deals.Update(existing);
                body = existing;
            }

            return Results.Ok(new { ok = true, item = body });
        });
        api.MapPost("/deals/submit", async (
            DealSubmitRequest body,
            HttpRequest req,
            FormBizSubmitHost host,
            IOptions<DemoHostOptions> opts,
            CancellationToken ct) =>
        {
            var u = ResolveUser(req, body.UserId, body.UserName, opts.Value);
            var processId = string.IsNullOrWhiteSpace(body.ProcessId)
                ? opts.Value.CrmDealProcessId
                : body.ProcessId!.Trim();
            var (ctx, exec) = await host.SubmitAndStartAsync(new SubmitBizFormRequest
            {
                FormCode = DemoCrmDealCodes.FormCode,
                ProcessId = processId,
                Version = "1",
                PayloadJson = JsonSerializer.Serialize(new { dealId = body.DealId }, JsonOpts),
                UserId = u.UserId,
                UserName = u.UserName,
                AssigneeUserId = body.AssigneeUserId,
                AssigneeUserName = body.AssigneeUserName
            }, ct);
            if (!string.IsNullOrWhiteSpace(ctx.Error))
                return Results.BadRequest(new { ok = false, message = ctx.Error });
            return Results.Ok(new
            {
                ok = exec is { Status: WfExecutedStatus.Success },
                message = exec?.Message,
                bizPK = ctx.BizPK,
                processInstanceId = ctx.ProcessInstanceId,
                item = ctx.Data
            });
        });

        // —— 回款 ——
        api.MapGet("/receipts", (string? userId, HttpRequest req, DemoCrmReceiptService receipts, IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, userId, null, opts.Value);
            return Results.Ok(new { ok = true, items = receipts.List(u.UserId) });
        });
        api.MapGet("/receipts/{id}", (string id, DemoCrmReceiptService receipts) =>
        {
            var row = receipts.Get(id);
            return row == null
                ? Results.NotFound(new { ok = false, message = "not found" })
                : Results.Ok(new { ok = true, item = row });
        });
        api.MapPost("/receipts/save", (
            DemoCrmReceiptEntity body,
            HttpRequest req,
            DemoCrmReceiptService receipts,
            DemoCrmDealService deals,
            IOptions<DemoHostOptions> opts) =>
        {
            var u = ResolveUser(req, body.OwnerId, body.OwnerName, opts.Value);
            if (body.DealId != null)
            {
                var deal = deals.Get(body.DealId.Value.ToString("D"));
                if (deal != null)
                {
                    body.DealName = deal.DealName;
                    body.AccountName = deal.AccountName;
                }
            }

            if (body.ReceiptId == null || body.ReceiptId == Guid.Empty)
            {
                body.OwnerId = u.UserId;
                body.OwnerName = u.UserName;
                body.DocStatus = DemoDocStatus.Draft;
                body.ReceivedAt ??= DateTime.Now;
                body = receipts.Insert(body);
            }
            else
            {
                var existing = receipts.Get(body.ReceiptId.Value.ToString("D"));
                if (existing == null)
                    return Results.NotFound(new { ok = false, message = "not found" });
                if (existing.DocStatus is not (DemoDocStatus.Draft or DemoDocStatus.Rejected))
                    return Results.BadRequest(new { ok = false, message = "only draft/rejected editable" });
                existing.DealId = body.DealId;
                existing.DealName = body.DealName;
                existing.AccountName = body.AccountName;
                existing.Amount = body.Amount;
                existing.PayWay = body.PayWay;
                existing.ReceivedAt = body.ReceivedAt;
                existing.Remark = body.Remark;
                if (existing.DocStatus == DemoDocStatus.Rejected)
                    existing.DocStatus = DemoDocStatus.Draft;
                receipts.Update(existing);
                body = existing;
            }

            return Results.Ok(new { ok = true, item = body });
        });
        api.MapPost("/receipts/submit", async (
            ReceiptSubmitRequest body,
            HttpRequest req,
            FormBizSubmitHost host,
            IOptions<DemoHostOptions> opts,
            CancellationToken ct) =>
        {
            var u = ResolveUser(req, body.UserId, body.UserName, opts.Value);
            var processId = string.IsNullOrWhiteSpace(body.ProcessId)
                ? opts.Value.CrmReceiptProcessId
                : body.ProcessId!.Trim();
            var (ctx, exec) = await host.SubmitAndStartAsync(new SubmitBizFormRequest
            {
                FormCode = DemoCrmReceiptCodes.FormCode,
                ProcessId = processId,
                Version = "1",
                PayloadJson = JsonSerializer.Serialize(new { receiptId = body.ReceiptId }, JsonOpts),
                UserId = u.UserId,
                UserName = u.UserName,
                AssigneeUserId = body.AssigneeUserId,
                AssigneeUserName = body.AssigneeUserName
            }, ct);
            if (!string.IsNullOrWhiteSpace(ctx.Error))
                return Results.BadRequest(new { ok = false, message = ctx.Error });
            return Results.Ok(new
            {
                ok = exec is { Status: WfExecutedStatus.Success },
                message = exec?.Message,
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

    public sealed class DealSubmitRequest
    {
        public string? DealId { get; set; }
        public string? ProcessId { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? AssigneeUserId { get; set; }
        public string? AssigneeUserName { get; set; }
    }

    public sealed class ReceiptSubmitRequest
    {
        public string? ReceiptId { get; set; }
        public string? ProcessId { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? AssigneeUserId { get; set; }
        public string? AssigneeUserName { get; set; }
    }
}
