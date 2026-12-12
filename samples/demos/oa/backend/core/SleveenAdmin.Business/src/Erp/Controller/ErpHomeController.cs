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
        return Ok(new
        {
            products = Count("Sa_ErpProduct"),
            vendors = Count("Sa_ErpVendor"),
            customers = Count("Sa_ErpCustomer"),
            warehouses = Count("Sa_ErpWarehouse"),
            poDraft = CountStatus("Sa_ErpPo", 0),
            poRunning = CountStatus("Sa_ErpPo", 10),
            poApproved = CountStatus("Sa_ErpPo", 20),
            stockSkus = Count("Sa_ErpStock"),
        });
    }
}
