using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>
/// 旧薄栈（erp_bill）。正式 CRUD 见 Biz_Sa_Erp*；提交见 api/ErpForm/submit。
/// </summary>
[Obsolete("Use Biz_Sa_Erp* + api/ErpForm instead of erp_bill thin stack.")]
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class ErpController(ErpMasterService master) : ControllerBase
{
    const string Moved = "单据已迁到 biz/saerp*list 的 savefull/qlines。提交 POST api/ErpForm/submit { formCode, billId }。";
    [HttpPost]
    public ResponseResult<object> Masters()
    {
        master.EnsureSeed();
        return ResponseResult<object>.Success(new
        {
            vendors = master.ListVendors(),
            customers = master.ListCustomers(),
            warehouses = master.ListWarehouses(),
            items = master.ListItems(),
            accounts = master.ListAccounts()
        });
    }

    [HttpPost] public ResponseResult<object> SaveVendor([FromBody] ErpVendorEntity body)
        => ResponseResult<object>.Success(master.SaveVendor(body));
    [HttpPost] public ResponseResult<object> DeleteVendor([FromBody] IdRequest? body)
        => DeleteMaster(body, master.DeleteVendor);

    [HttpPost] public ResponseResult<object> SaveCustomer([FromBody] ErpCustomerEntity body)
        => ResponseResult<object>.Success(master.SaveCustomer(body));
    [HttpPost] public ResponseResult<object> DeleteCustomer([FromBody] IdRequest? body)
        => DeleteMaster(body, master.DeleteCustomer);

    [HttpPost] public ResponseResult<object> SaveWarehouse([FromBody] ErpWarehouseEntity body)
        => ResponseResult<object>.Success(master.SaveWarehouse(body));
    [HttpPost] public ResponseResult<object> DeleteWarehouse([FromBody] IdRequest? body)
        => DeleteMaster(body, master.DeleteWarehouse);

    [HttpPost] public ResponseResult<object> SaveItem([FromBody] ErpItemEntity body)
        => ResponseResult<object>.Success(master.SaveItem(body));
    [HttpPost] public ResponseResult<object> DeleteItem([FromBody] IdRequest? body)
        => DeleteMaster(body, master.DeleteItem);

    [HttpPost] public ResponseResult<object> SaveAccount([FromBody] ErpAccountEntity body)
        => ResponseResult<object>.Success(master.SaveAccount(body));
    [HttpPost] public ResponseResult<object> DeleteAccount([FromBody] IdRequest? body)
        => DeleteMaster(body, master.DeleteAccount);

    [HttpPost] public ResponseResult<object> Kinds()
        => ResponseResult<object>.Success(ErpDocCatalog.All.Select(x => new
        {
            kind = x.Kind,
            formCode = x.FormCode,
            title = x.Title
        }));

    [HttpPost]
    [Obsolete(Moved)]
    public ResponseResult<object> ListBills([FromBody] KindRequest? _)
        => ResponseResult<object>.Error(Moved);

    [HttpGet]
    [Obsolete(Moved)]
    public ResponseResult<ErpBillEntity> GetBill(string? id)
        => ResponseResult<ErpBillEntity>.Error(Moved);

    [HttpPost]
    [Obsolete(Moved)]
    public ResponseResult<ErpBillEntity> SaveBill([FromBody] ErpBillEntity body)
        => ResponseResult<ErpBillEntity>.Error(Moved);

    [HttpPost]
    [Obsolete(Moved)]
    public ResponseResult<object> DeleteBill([FromBody] SubmitBillRequest? body)
        => ResponseResult<object>.Error(Moved);

    [HttpPost]
    [Obsolete(Moved)]
    public ResponseResult<object> ListBillLines([FromBody] SubmitBillRequest? body)
        => ResponseResult<object>.Error(Moved);

    [HttpPost]
    [Obsolete(Moved)]
    public ResponseResult<object> SaveBillLine([FromBody] ErpBillLineEntity body)
        => ResponseResult<object>.Error(Moved);

    [HttpPost]
    [Obsolete(Moved)]
    public ResponseResult<object> SubmitBill([FromBody] SubmitBillRequest? body)
        => ResponseResult<object>.Error(Moved);

    ResponseResult<object> DeleteMaster(IdRequest? body, Func<string, bool> delete)
    {
        if (string.IsNullOrWhiteSpace(body?.Id))
            return ResponseResult<object>.Error("id required");
        return delete(body.Id)
            ? ResponseResult<object>.Success(new { id = body.Id }, "deleted")
            : ResponseResult<object>.Error("not found");
    }

    public sealed class KindRequest { public string? Kind { get; set; } }
    public sealed class SubmitBillRequest { public string? BillId { get; set; } }
    public sealed class IdRequest { public string? Id { get; set; } }
}
