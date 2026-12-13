using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using mooSQL.data;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Data;

namespace SleveenAdmin.Business.Erp.Controller;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/ErpHome")]
public class ErpHomeController : ControllerBase
{
    [HttpPost("stats")]
    public IActionResult Stats()
    {
        var db = DBCash.GetDBInstance(MooSqlSetup.DefaultPosition);
        var kit = db.useSQL();
        int Count(string table)
        {
            kit.clear().from($"{table} as mtb").whereIsOrNull("mtb.SYS_Deleted", 0);
            return kit.count();
        }
        int CountStatus(string table, int status)
        {
            kit.clear().from($"{table} as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).where("mtb.DocStatus", status);
            return kit.count();
        }
        decimal SumAmount(string table, int? status = null)
        {
            kit.clear().select("ifnull(sum(mtb.Amount),0) as s").from($"{table} as mtb").whereIsOrNull("mtb.SYS_Deleted", 0);
            if (status != null) kit.where("mtb.DocStatus", status.Value);
            var dt = kit.query();
            if (dt.Rows.Count == 0) return 0m;
            return Convert.ToDecimal(dt.Rows[0]["s"] ?? 0);
        }
        decimal SumStock()
        {
            kit.clear().select("ifnull(sum(mtb.Count),0) as s").from("Sa_ErpStock as mtb").whereIsOrNull("mtb.SYS_Deleted", 0);
            var dt = kit.query();
            if (dt.Rows.Count == 0) return 0m;
            return Convert.ToDecimal(dt.Rows[0]["s"] ?? 0);
        }
        return Ok(new
        {
            products = Count("Sa_ErpProduct"),
            vendors = Count("Sa_ErpVendor"),
            customers = Count("Sa_ErpCustomer"),
            warehouses = Count("Sa_ErpWarehouse"),
            accounts = Count("Sa_ErpAccount"),
            poDraft = CountStatus("Sa_ErpPo", 0),
            poRunning = CountStatus("Sa_ErpPo", 10),
            poApproved = CountStatus("Sa_ErpPo", 20),
            soDraft = CountStatus("Sa_ErpSo", 0),
            soRunning = CountStatus("Sa_ErpSo", 10),
            soApproved = CountStatus("Sa_ErpSo", 20),
            pinApproved = CountStatus("Sa_ErpPin", 20),
            soutApproved = CountStatus("Sa_ErpSout", 20),
            payApproved = CountStatus("Sa_ErpPay", 20),
            collectApproved = CountStatus("Sa_ErpCollect", 20),
            poAmount = SumAmount("Sa_ErpPo", 20),
            soAmount = SumAmount("Sa_ErpSo", 20),
            payAmount = SumAmount("Sa_ErpPay", 20),
            collectAmount = SumAmount("Sa_ErpCollect", 20),
            stockSkus = Count("Sa_ErpStock"),
            stockQty = SumStock(),
            stockRecords = Count("Sa_ErpStockRecord"),
        });
    }
}
