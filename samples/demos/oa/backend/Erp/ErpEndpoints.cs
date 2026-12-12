using System.Text.Json;
using Microsoft.Extensions.Options;
using sailflow.demo.oa.Crm;
using sailflow.demo.oa.Hosting;
using sailflow.demo.oa.WfShell;
using sailflow.result;

namespace sailflow.demo.oa.Erp;

public static class ErpEndpoints
{
    static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static IEndpointRouteBuilder MapErpEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/oa/erp");

        api.MapGet("/kinds", () => Results.Ok(new
        {
            ok = true,
            items = DemoErpBillKinds.Catalog.Select(kv => new
            {
                kind = kv.Key,
                formCode = kv.Value.FormCode,
                title = kv.Value.Title
            })
        }));

        api.MapGet("/masters", (DemoErpMasterService master) =>
        {
            master.EnsureSeed();
            return Results.Ok(new
            {
                ok = true,
                vendors = master.ListVendors(),
                customers = master.ListCustomers(),
                warehouses = master.ListWarehouses(),
                items = master.ListItems(),
                accounts = master.ListAccounts()
            });
        });

        api.MapPost("/vendors", (DemoErpVendorEntity body, DemoErpMasterService master) =>
            Results.Ok(new { ok = true, item = master.SaveVendor(body) }));
        api.MapPost("/customers", (DemoErpCustomerEntity body, DemoErpMasterService master) =>
            Results.Ok(new { ok = true, item = master.SaveCustomer(body) }));
        api.MapPost("/warehouses", (DemoErpWarehouseEntity body, DemoErpMasterService master) =>
            Results.Ok(new { ok = true, item = master.SaveWarehouse(body) }));
        api.MapPost("/items", (DemoErpItemEntity body, DemoErpMasterService master) =>
            Results.Ok(new { ok = true, item = master.SaveItem(body) }));
        api.MapPost("/accounts", (DemoErpAccountEntity body, DemoErpMasterService master) =>
            Results.Ok(new { ok = true, item = master.SaveAccount(body) }));

        api.MapGet("/bills", (
            string kind,
            string? userId,
            HttpRequest req,
            DemoErpBillService bills,
            IOptions<DemoHostOptions> opts) =>
        {
            if (!DemoErpBillKinds.Catalog.ContainsKey(kind))
                return Results.BadRequest(new { ok = false, message = "unknown kind" });
            var u = ResolveUser(req, userId, null, opts.Value);
            return Results.Ok(new { ok = true, items = bills.List(kind, u.UserId) });
        });

        api.MapGet("/bills/{id}", (string id, DemoErpBillService bills) =>
        {
            var row = bills.Get(id);
            return row == null
                ? Results.NotFound(new { ok = false, message = "not found" })
                : Results.Ok(new { ok = true, item = row });
        });

        api.MapPost("/bills/save", (
            DemoErpBillEntity body,
            HttpRequest req,
            DemoErpBillService bills,
            IOptions<DemoHostOptions> opts) =>
        {
            if (string.IsNullOrWhiteSpace(body.BillKind) || !DemoErpBillKinds.Catalog.ContainsKey(body.BillKind))
                return Results.BadRequest(new { ok = false, message = "billKind required" });

            var u = ResolveUser(req, body.OwnerId, body.OwnerName, opts.Value);
            if (body.BillId == null || body.BillId == Guid.Empty)
            {
                body.OwnerId = u.UserId;
                body.OwnerName = u.UserName;
                body.DocStatus = DemoDocStatus.Draft;
                body = bills.Insert(body);
            }
            else
            {
                var existing = bills.Get(body.BillId.Value.ToString("D"));
                if (existing == null)
                    return Results.NotFound(new { ok = false, message = "not found" });
                if (existing.DocStatus is not (DemoDocStatus.Draft or DemoDocStatus.Rejected))
                    return Results.BadRequest(new { ok = false, message = "only draft/rejected editable" });
                existing.Title = body.Title;
                existing.PartnerName = body.PartnerName;
                existing.WhName = body.WhName;
                existing.Amount = body.Amount;
                existing.Qty = body.Qty;
                existing.Remark = body.Remark;
                if (existing.DocStatus == DemoDocStatus.Rejected)
                    existing.DocStatus = DemoDocStatus.Draft;
                bills.Update(existing);
                body = existing;
            }

            return Results.Ok(new { ok = true, item = body });
        });

        api.MapPost("/bills/submit", async (
            BillSubmitRequest body,
            HttpRequest req,
            FormBizSubmitHost host,
            DemoErpBillService bills,
            IOptions<DemoHostOptions> opts,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(body.BillId))
                return Results.BadRequest(new { ok = false, message = "billId required" });
            var row = bills.Get(body.BillId);
            if (row == null)
                return Results.NotFound(new { ok = false, message = "not found" });

            var formCode = DemoErpBillKinds.FormCodeOf(row.BillKind);
            if (string.IsNullOrWhiteSpace(formCode))
                return Results.BadRequest(new { ok = false, message = "unknown kind" });

            var u = ResolveUser(req, body.UserId, body.UserName, opts.Value);
            var processId = string.IsNullOrWhiteSpace(body.ProcessId)
                ? opts.Value.ErpBillProcessId
                : body.ProcessId!.Trim();

            var (ctx, exec) = await host.SubmitAndStartAsync(new SubmitBizFormRequest
            {
                FormCode = formCode,
                ProcessId = processId,
                Version = "1",
                PayloadJson = JsonSerializer.Serialize(new { billId = body.BillId }, JsonOpts),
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

    public sealed class BillSubmitRequest
    {
        public string? BillId { get; set; }
        public string? ProcessId { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? AssigneeUserId { get; set; }
        public string? AssigneeUserName { get; set; }
    }
}
