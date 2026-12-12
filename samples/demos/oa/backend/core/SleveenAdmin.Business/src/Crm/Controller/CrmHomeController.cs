using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using mooSQL.data;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Data;
namespace SleveenAdmin.Business.Crm.Controller;
[Authorize]
[ApiController]
[ApiResult]
[Route("api/CrmHome")]
public class CrmHomeController : ControllerBase
{
    [HttpPost("stats")]
    public IActionResult Stats()
    {
        var db = DBCash.GetDBInstance(MooSqlSetup.DefaultPosition);
        var kit = db.useSQL();
        int Count(string table, Action<SQLBuilder>? extra = null)
        {
            kit.clear().from($"{table} as mtb").whereIsOrNull("mtb.SYS_Deleted", 0);
            extra?.Invoke(kit);
            return kit.count();
        }
        return Ok(new
        {
            leads = Count("Sa_CrmLead"),
            accounts = Count("Sa_CrmAccount", k => k.where("mtb.InPool", 0)),
            pool = Count("Sa_CrmAccount", k => k.where("mtb.InPool", 1)),
            opps = Count("Sa_CrmOpp"),
            dealDraft = Count("Sa_CrmDeal", k => k.where("mtb.DocStatus", 0)),
            dealRunning = Count("Sa_CrmDeal", k => k.where("mtb.DocStatus", 10)),
            dealApproved = Count("Sa_CrmDeal", k => k.where("mtb.DocStatus", 20)),
            receipts = Count("Sa_CrmReceipt"),
        });
    }
}
