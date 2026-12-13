using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using mooSQL.data;
using SleveenAdmin.Business.Crm.Service;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Data;
namespace SleveenAdmin.Business.Crm.Controller;
[Authorize]
[ApiController]
[ApiResult]
[Route("api/CrmHome")]
public class CrmHomeController(BizSaCrmDealConfigService dealConfig, BizSaCrmPoolConfigService poolConfig) : ControllerBase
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
        decimal SumAmount(string table, string col, Action<SQLBuilder>? extra = null)
        {
            kit.clear().select($"sum(mtb.{col}) as s").from($"{table} as mtb").whereIsOrNull("mtb.SYS_Deleted", 0);
            extra?.Invoke(kit);
            var dt = kit.query();
            if (dt.Rows.Count == 0 || dt.Rows[0]["s"] is DBNull or null) return 0;
            return Convert.ToDecimal(dt.Rows[0]["s"]);
        }

        var stages = new List<object>();
        {
            var dt = kit.clear().select("mtb.StageName, count(1) as cnt")
                .from("Sa_CrmOpp as mtb").whereIsOrNull("mtb.SYS_Deleted", 0)
                .groupBy("mtb.StageName").orderBy("cnt desc").query();
            foreach (System.Data.DataRow r in dt.Rows)
                stages.Add(new { stage = r["StageName"]?.ToString() ?? "(未设阶段)", count = Convert.ToInt32(r["cnt"]) });
        }

        var cfg = dealConfig.GetOrCreate();
        var remindDeals = 0;
        if ((cfg.NotifyEnabled ?? 0) == 1 && (cfg.NotifyDays ?? 0) > 0)
        {
            var until = DateTime.Now.Date.AddDays(cfg.NotifyDays!.Value);
            remindDeals = Count("Sa_CrmDeal", k =>
            {
                k.where("mtb.DocStatus", 20);
                k.where("mtb.EndTime", until.AddDays(1), "<");
                k.where("mtb.EndTime", DateTime.Now.Date, ">=");
            });
        }

        var poolCfg = poolConfig.GetOrCreate();
        var poolRemind = 0;
        if ((poolCfg.Enabled ?? 0) == 1 && (poolCfg.NotifyDays ?? 0) > 0)
        {
            var expireBefore = DateTime.Now.Date.AddDays(-(poolCfg.ContactExpireDays ?? 30) + (poolCfg.NotifyDays ?? 0));
            poolRemind = Count("Sa_CrmAccount", k =>
            {
                k.where("mtb.InPool", 0);
                k.where("mtb.ContactLastTime", expireBefore, "<");
            });
        }

        return Ok(new
        {
            leads = Count("Sa_CrmLead"),
            accounts = Count("Sa_CrmAccount", k => k.where("mtb.InPool", 0)),
            pool = Count("Sa_CrmAccount", k => k.where("mtb.InPool", 1)),
            opps = Count("Sa_CrmOpp"),
            oppWin = Count("Sa_CrmOpp", k => k.where("mtb.EndStatus", CrmBizTypes.EndWin)),
            oppLose = Count("Sa_CrmOpp", k => k.where("mtb.EndStatus", CrmBizTypes.EndLose)),
            dealDraft = Count("Sa_CrmDeal", k => k.where("mtb.DocStatus", 0)),
            dealRunning = Count("Sa_CrmDeal", k => k.where("mtb.DocStatus", 10)),
            dealApproved = Count("Sa_CrmDeal", k => k.where("mtb.DocStatus", 20)),
            dealAmount = SumAmount("Sa_CrmDeal", "TotalPrice", k => k.where("mtb.DocStatus", 20)),
            receipts = Count("Sa_CrmReceipt"),
            receiptAmount = SumAmount("Sa_CrmReceipt", "Amount", k => k.where("mtb.DocStatus", 20)),
            funnel = stages,
            remindDeals,
            poolRemind,
        });
    }
}
