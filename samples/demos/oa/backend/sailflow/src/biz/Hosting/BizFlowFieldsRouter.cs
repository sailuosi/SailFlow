using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Biz.Crm;
using SleveenAdmin.Sailflow.Biz.Erp;

namespace SleveenAdmin.Sailflow.Biz.Hosting;

/// <summary>按 BizChannel 把流程套件字段写回对应业务表。</summary>
public sealed class BizFlowFieldsRouter(SailClient sail)
{
    static readonly Dictionary<string, (string Table, string Oid)> SaMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["CrmDeal"] = (CrmSaDocStore.DealTable, CrmSaDocStore.DealOid),
            ["CrmReceipt"] = (CrmSaDocStore.ReceiptTable, CrmSaDocStore.ReceiptOid),
        };

    public void Apply(string? bizChannel, string? bizPk, BizFlowFields.Patch patch, SQLBuilder? kit = null)
    {
        if (string.IsNullOrWhiteSpace(bizChannel) || string.IsNullOrWhiteSpace(bizPk)) return;
        if (!Guid.TryParse(bizPk, out var oid)) return;
        var ch = bizChannel.Trim();

        if (SaMap.TryGetValue(ch, out var sa))
        {
            // CRM 业务库与引擎库可能分离：固定主库
            BizFlowFields.ApplySaColumns(DBCash.useCRM(), sa.Table, sa.Oid, oid, patch);
            return;
        }

        var erp = ErpDocCatalog.ByFormCode(ch);
        if (erp != null)
        {
            // ERP 业务库与引擎库分离：固定主库
            BizFlowFields.ApplySaColumns(DBCash.useSQL(MooSqlSetup.DefaultPosition), erp.HeaderTable, erp.HeaderOid, oid, patch);
            return;
        }

        if (string.Equals(ch, "TimeOff", StringComparison.OrdinalIgnoreCase))
        {
            BizFlowFields.ApplySnakeColumns(kit ?? sail.UseRunSQL(), "oa_timeoff", "toff_id", oid, patch);
            return;
        }

        if (string.Equals(ch, "SailLeave", StringComparison.OrdinalIgnoreCase))
        {
            BizFlowFields.ApplySnakeColumns(
                kit ?? sail.UseRunSQL(),
                "sf_demo_leave",
                "id",
                oid,
                patch,
                procInstCol: "process_instance_id");
            return;
        }

        if (string.Equals(ch, "PermRequest", StringComparison.OrdinalIgnoreCase))
        {
            BizFlowFields.ApplyPermColumns(kit ?? sail.UseRunSQL(), oid, patch);
        }
    }

    public static string? TryResolveProcessCode(SQLBuilder? kit, SailClient sail, string? processId)
    {
        if (string.IsNullOrWhiteSpace(processId)) return null;
        try
        {
            var sql = kit ?? sail.UseRunSQL();
            var clip = sql.useClip();
            clip.from<ProcessEntity>(out var t);
            clip.where(() => t.ProcessId, processId.Trim());
            clip.orderByDesc(() => t.Version);
            var row = clip.select(t).top(1).queryList()?.FirstOrDefault();
            return string.IsNullOrWhiteSpace(row?.ProcessCode) ? null : row!.ProcessCode.Trim();
        }
        catch
        {
            return null;
        }
    }

    public static string? TryResolveActivityName(SQLBuilder? kit, string? taskId, string? activityInstanceId)
    {
        if (kit == null) return null;
        try
        {
            if (!string.IsNullOrWhiteSpace(taskId))
            {
                var task = kit.findRowById<TaskEntity>(taskId.Trim());
                if (!string.IsNullOrWhiteSpace(task?.ActivityName))
                    return task!.ActivityName.Trim();
            }
            if (!string.IsNullOrWhiteSpace(activityInstanceId))
            {
                var act = kit.findRowById<ActivityInstanceEntity>(activityInstanceId.Trim());
                if (!string.IsNullOrWhiteSpace(act?.ActivityName))
                    return act!.ActivityName.Trim();
            }
        }
        catch
        {
            /* ignore */
        }
        return null;
    }

    public static short? TryResolveProcessState(SQLBuilder? kit, string? processInstanceId)
    {
        if (kit == null || string.IsNullOrWhiteSpace(processInstanceId)) return null;
        try
        {
            var pi = kit.findRowById<ProcessInstanceEntity>(processInstanceId.Trim());
            return pi?.ProcessState;
        }
        catch
        {
            return null;
        }
    }
}
