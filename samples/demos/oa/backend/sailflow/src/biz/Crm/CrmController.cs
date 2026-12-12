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

/// <summary>旧薄栈。正式 CRUD 见 Biz_Sa_Crm*；提交见 api/CrmForm/submit。</summary>
[Obsolete("Use Biz_Sa_Crm* + api/CrmForm instead.")]
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class CrmController(
    CrmFunnelService funnel,
    CrmDealService deals,
    CrmReceiptService receipts,
    SailFormBizHost bizHost,
    IOptions<OaBizHostOptions> opts) : ControllerBase
{
    [HttpPost] public ResponseResult<object> ListLeads() => ResponseResult<object>.Success(funnel.ListLeads());
    [HttpPost] public ResponseResult<object> SaveLead([FromBody] CrmLeadEntity body)
    {
        SailAuthIdentity.BindCreator(User, out var id, out var name);
        if (string.IsNullOrWhiteSpace(body.OwnerId)) { body.OwnerId = id; body.OwnerName = name; }
        return ResponseResult<object>.Success(funnel.SaveLead(body));
    }

    [HttpPost]
    public ResponseResult<object> ConvertLead([FromBody] ConvertLeadRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.LeadId))
            return ResponseResult<object>.Error("leadId required");
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var account = funnel.ConvertLead(body.LeadId, uid, uname);
        return account == null
            ? ResponseResult<object>.Error("lead not found or already converted")
            : ResponseResult<object>.Success(account);
    }

    [HttpPost] public ResponseResult<object> ListAccounts() => ResponseResult<object>.Success(funnel.ListAccounts());
    [HttpPost] public ResponseResult<object> ListPool()
        => ResponseResult<object>.Success(funnel.ListAccounts().Where(a => a.InPool).ToList());
    [HttpPost] public ResponseResult<object> SaveAccount([FromBody] CrmAccountEntity body)
        => ResponseResult<object>.Success(funnel.SaveAccount(body));

    [HttpPost]
    public ResponseResult<object> ClaimPool([FromBody] PoolRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.AccountId))
            return ResponseResult<object>.Error("accountId required");
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var row = funnel.ClaimPool(body.AccountId, uid, uname);
        return row == null
            ? ResponseResult<object>.Error("account not in pool")
            : ResponseResult<object>.Success(row);
    }

    [HttpPost]
    public ResponseResult<object> ReleasePool([FromBody] PoolRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.AccountId))
            return ResponseResult<object>.Error("accountId required");
        var row = funnel.ReleasePool(body.AccountId);
        return row == null
            ? ResponseResult<object>.Error("account not found")
            : ResponseResult<object>.Success(row);
    }

    [HttpPost] public ResponseResult<object> ListContacts() => ResponseResult<object>.Success(funnel.ListContacts());
    [HttpPost] public ResponseResult<object> SaveContact([FromBody] CrmContactEntity body)
        => ResponseResult<object>.Success(funnel.SaveContact(body));

    [HttpPost] public ResponseResult<object> ListOpps() => ResponseResult<object>.Success(funnel.ListOpps());
    [HttpPost] public ResponseResult<object> SaveOpp([FromBody] CrmOppEntity body)
        => ResponseResult<object>.Success(funnel.SaveOpp(body));

    [HttpPost] public ResponseResult<object> ListStages() => ResponseResult<object>.Success(funnel.ListStages());
    [HttpPost] public ResponseResult<object> SaveStage([FromBody] CrmOppStageEntity body)
        => ResponseResult<object>.Success(funnel.SaveStage(body));

    [HttpPost] public ResponseResult<object> ListSkus() => ResponseResult<object>.Success(funnel.ListSkus());
    [HttpPost] public ResponseResult<object> SaveSku([FromBody] CrmSkuEntity body)
        => ResponseResult<object>.Success(funnel.SaveSku(body));

    [HttpPost]
    public ResponseResult<object> ListFollows([FromBody] BizIdRequest? body)
        => ResponseResult<object>.Success(funnel.ListFollows(body?.BizId));

    [HttpPost]
    public ResponseResult<object> SaveFollow([FromBody] CrmFollowEntity body)
    {
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        if (string.IsNullOrWhiteSpace(body.OwnerId)) { body.OwnerId = uid; body.OwnerName = uname; }
        return ResponseResult<object>.Success(funnel.SaveFollow(body));
    }

    [HttpPost]
    public ResponseResult<object> ListStats()
    {
        return ResponseResult<object>.Success(new
        {
            funnel = funnel.ListStats(),
            deals = deals.List(null, 500).Count,
            receipts = receipts.List(null, 500).Count
        });
    }

    [HttpPost]
    public ResponseResult<object> ListDeals()
    {
        SailAuthIdentity.BindCreator(User, out var id, out _);
        return ResponseResult<object>.Success(deals.List(id));
    }

    [HttpGet]
    public ResponseResult<CrmDealEntity> GetDeal(string? id)
    {
        var row = string.IsNullOrWhiteSpace(id) ? null : deals.Get(id);
        return row == null
            ? ResponseResult<CrmDealEntity>.Error("not found")
            : ResponseResult<CrmDealEntity>.Success(row);
    }

    [HttpPost]
    public ResponseResult<CrmDealEntity> SaveDeal([FromBody] CrmDealEntity body)
    {
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        if (body.DealId == null || body.DealId == Guid.Empty)
        {
            body.OwnerId = uid;
            body.OwnerName = uname;
            body.DocStatus = BizDocStatus.Draft;
            return ResponseResult<CrmDealEntity>.Success(deals.Insert(body));
        }

        var existing = deals.Get(body.DealId.Value.ToString("D"));
        if (existing == null) return ResponseResult<CrmDealEntity>.Error("not found");
        if (existing.DocStatus is not (BizDocStatus.Draft or BizDocStatus.Rejected))
            return ResponseResult<CrmDealEntity>.Error("only draft/rejected editable");
        existing.DealName = body.DealName;
        existing.AccountId = body.AccountId;
        existing.AccountName = body.AccountName;
        existing.OppId = body.OppId;
        existing.Amount = body.Amount;
        existing.DiscountPct = body.DiscountPct;
        existing.SignPartyA = body.SignPartyA;
        existing.SignPartyB = body.SignPartyB;
        existing.Remark = body.Remark;
        if (existing.DocStatus == BizDocStatus.Rejected) existing.DocStatus = BizDocStatus.Draft;
        deals.Update(existing);
        return ResponseResult<CrmDealEntity>.Success(existing);
    }

    [HttpPost]
    public ResponseResult<object> DeleteDeal([FromBody] SubmitIdRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.Id))
            return ResponseResult<object>.Error("id required");
        return deals.DeleteDraft(body.Id)
            ? ResponseResult<object>.Success(new { id = body.Id }, "deleted")
            : ResponseResult<object>.Error("only draft can delete");
    }

    [HttpPost]
    public ResponseResult<object> ListDealLines([FromBody] DealIdRequest? body)
        => ResponseResult<object>.Success(deals.ListLines(body?.DealId));

    [HttpPost]
    public ResponseResult<object> SaveDealLine([FromBody] CrmDealLineEntity body)
        => ResponseResult<object>.Success(deals.SaveLine(body));

    [HttpPost]
    public async Task<ResponseResult<CrmDealEntity>> SubmitDeal([FromBody] SubmitIdRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.Id))
            return ResponseResult<CrmDealEntity>.Error("id required");
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = CrmDealCodes.FormCode,
            ProcessId = opts.Value.CrmDealProcessId,
            Version = "1",
            UserId = uid,
            UserName = uname,
            PayloadJson = JsonSerializer.Serialize(new { dealId = body.Id })
        });
        if (!string.IsNullOrWhiteSpace(ctx.Error))
            return ResponseResult<CrmDealEntity>.Error(ctx.Error);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            return ResponseResult<CrmDealEntity>.Error(exec?.Message ?? "start failed");
        var row = ctx.Data as CrmDealEntity ?? deals.Get(ctx.BizPK);
        return row == null
            ? ResponseResult<CrmDealEntity>.Error("row missing")
            : ResponseResult<CrmDealEntity>.Success(row);
    }

    [HttpPost]
    public ResponseResult<object> ListReceipts()
    {
        SailAuthIdentity.BindCreator(User, out var id, out _);
        return ResponseResult<object>.Success(receipts.List(id));
    }

    [HttpGet]
    public ResponseResult<CrmReceiptEntity> GetReceipt(string? id)
    {
        var row = string.IsNullOrWhiteSpace(id) ? null : receipts.Get(id);
        return row == null
            ? ResponseResult<CrmReceiptEntity>.Error("not found")
            : ResponseResult<CrmReceiptEntity>.Success(row);
    }

    [HttpPost]
    public ResponseResult<CrmReceiptEntity> SaveReceipt([FromBody] CrmReceiptEntity body)
    {
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        if (body.ReceiptId == null || body.ReceiptId == Guid.Empty)
        {
            body.OwnerId = uid;
            body.OwnerName = uname;
            body.DocStatus = BizDocStatus.Draft;
            return ResponseResult<CrmReceiptEntity>.Success(receipts.Insert(body));
        }

        var existing = receipts.Get(body.ReceiptId.Value.ToString("D"));
        if (existing == null) return ResponseResult<CrmReceiptEntity>.Error("not found");
        if (existing.DocStatus is not (BizDocStatus.Draft or BizDocStatus.Rejected))
            return ResponseResult<CrmReceiptEntity>.Error("only draft/rejected editable");
        existing.Amount = body.Amount;
        existing.Remark = body.Remark;
        existing.DealId = body.DealId;
        existing.DealName = body.DealName;
        existing.PlanId = body.PlanId;
        existing.AccountName = body.AccountName;
        existing.PayWay = body.PayWay;
        existing.ReceivedAt = body.ReceivedAt;
        if (existing.DocStatus == BizDocStatus.Rejected) existing.DocStatus = BizDocStatus.Draft;
        receipts.Update(existing);
        return ResponseResult<CrmReceiptEntity>.Success(existing);
    }

    [HttpPost]
    public ResponseResult<object> DeleteReceipt([FromBody] SubmitIdRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.Id))
            return ResponseResult<object>.Error("id required");
        return receipts.DeleteDraft(body.Id)
            ? ResponseResult<object>.Success(new { id = body.Id }, "deleted")
            : ResponseResult<object>.Error("only draft can delete");
    }

    [HttpPost]
    public ResponseResult<object> ListPlans([FromBody] DealIdRequest? body)
        => ResponseResult<object>.Success(receipts.ListPlans(body?.DealId));

    [HttpPost]
    public ResponseResult<object> SavePlan([FromBody] CrmReceiptPlanEntity body)
        => ResponseResult<object>.Success(receipts.SavePlan(body));

    [HttpPost]
    public async Task<ResponseResult<CrmReceiptEntity>> SubmitReceipt([FromBody] SubmitIdRequest? body)
    {
        if (string.IsNullOrWhiteSpace(body?.Id))
            return ResponseResult<CrmReceiptEntity>.Error("id required");
        SailAuthIdentity.BindCreator(User, out var uid, out var uname);
        var (ctx, exec) = await bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
        {
            FormCode = CrmReceiptCodes.FormCode,
            ProcessId = opts.Value.CrmReceiptProcessId,
            Version = "1",
            UserId = uid,
            UserName = uname,
            PayloadJson = JsonSerializer.Serialize(new { receiptId = body.Id })
        });
        if (!string.IsNullOrWhiteSpace(ctx.Error))
            return ResponseResult<CrmReceiptEntity>.Error(ctx.Error);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            return ResponseResult<CrmReceiptEntity>.Error(exec?.Message ?? "start failed");
        var row = ctx.Data as CrmReceiptEntity ?? receipts.Get(ctx.BizPK);
        return row == null
            ? ResponseResult<CrmReceiptEntity>.Error("row missing")
            : ResponseResult<CrmReceiptEntity>.Success(row);
    }

    public sealed class SubmitIdRequest
    {
        public string? Id { get; set; }
    }

    public sealed class ConvertLeadRequest
    {
        public string? LeadId { get; set; }
    }

    public sealed class PoolRequest
    {
        public string? AccountId { get; set; }
    }

    public sealed class DealIdRequest
    {
        public string? DealId { get; set; }
    }

    public sealed class BizIdRequest
    {
        public string? BizId { get; set; }
    }
}
