using mooSQL.data;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Biz.Hosting;

/// <summary>业务表流程套件字段：拼装与通用写入（与 DocStatus 正交）。</summary>
public static class BizFlowFields
{
    public sealed class Patch
    {
        public string? FlowNo { get; init; }
        public string? FlowProgress { get; init; }
        public int? FlowBizState { get; init; }
        public bool ClearFlowBizState { get; init; }
        public int? FlowStarted { get; init; }
        public Guid? ProcInstId { get; init; }
    }

    public static string FormatProgress(short? processState, string? activityName)
    {
        var label = ProcessStateLabel(processState);
        var name = string.IsNullOrWhiteSpace(activityName) ? "" : activityName.Trim();
        return string.IsNullOrEmpty(name) ? $"【{label}】" : $"【{label}】{name}";
    }

    public static string ProcessStateLabel(short? processState)
    {
        if (processState == null) return "运行中";
        return (ProcessStateEnum)processState.Value switch
        {
            ProcessStateEnum.Running => "运行中",
            ProcessStateEnum.Completed => "已完成",
            ProcessStateEnum.Suspended => "已挂起",
            ProcessStateEnum.Canceled => "已关闭",
            ProcessStateEnum.Discarded => "已废弃",
            ProcessStateEnum.Terminated => "已终止",
            ProcessStateEnum.Ready => "就绪",
            _ => "运行中"
        };
    }

    /// <summary>Sa_* 表 Pascal 列名写入。</summary>
    public static void ApplySaColumns(SQLBuilder sql, string table, string oidCol, Guid oid, Patch patch)
    {
        ArgumentNullException.ThrowIfNull(sql);
        sql.clear();
        var any = false;
        if (patch.FlowNo != null)
        {
            sql.set("FlowNo", patch.FlowNo);
            any = true;
        }
        if (patch.FlowProgress != null)
        {
            sql.set("FlowProgress", patch.FlowProgress);
            any = true;
        }
        if (patch.ClearFlowBizState)
        {
            sql.set("FlowBizState", null);
            any = true;
        }
        else if (patch.FlowBizState != null)
        {
            sql.set("FlowBizState", patch.FlowBizState.Value);
            any = true;
        }
        if (patch.FlowStarted != null)
        {
            sql.set("FlowStarted", patch.FlowStarted.Value);
            any = true;
        }
        if (patch.ProcInstId != null)
        {
            sql.set("ProcInstId", patch.ProcInstId.Value);
            any = true;
        }
        if (!any) return;
        sql.set("SYS_LAST_UPD", DateTime.Now);
        sql.setTable(table).where(oidCol, oid).doUpdate();
    }

    /// <summary>蛇形列（oa_timeoff / sf_demo_leave）。</summary>
    public static void ApplySnakeColumns(
        SQLBuilder sql,
        string table,
        string oidCol,
        Guid oid,
        Patch patch,
        string? procInstCol = "proc_inst_id")
    {
        ArgumentNullException.ThrowIfNull(sql);
        sql.clear();
        var any = false;
        if (patch.FlowNo != null)
        {
            sql.set("flow_no", patch.FlowNo);
            any = true;
        }
        if (patch.FlowProgress != null)
        {
            sql.set("flow_progress", patch.FlowProgress);
            any = true;
        }
        if (patch.ClearFlowBizState)
        {
            sql.set("flow_biz_state", null);
            any = true;
        }
        else if (patch.FlowBizState != null)
        {
            sql.set("flow_biz_state", patch.FlowBizState.Value);
            any = true;
        }
        if (patch.FlowStarted != null)
        {
            sql.set("flow_started", patch.FlowStarted.Value);
            any = true;
        }
        if (patch.ProcInstId != null && !string.IsNullOrWhiteSpace(procInstCol))
        {
            sql.set(procInstCol, patch.ProcInstId.Value);
            any = true;
        }
        if (!any) return;
        sql.setTable(table).where(oidCol, oid).doUpdate();
    }

    /// <summary>授权申请 Pr_* 前缀列。</summary>
    public static void ApplyPermColumns(SQLBuilder sql, Guid oid, Patch patch)
    {
        ArgumentNullException.ThrowIfNull(sql);
        sql.clear();
        var any = false;
        if (patch.FlowNo != null)
        {
            sql.set("Pr_FlowNo", patch.FlowNo);
            any = true;
        }
        if (patch.FlowProgress != null)
        {
            sql.set("Pr_FlowProgress", patch.FlowProgress);
            any = true;
        }
        if (patch.ClearFlowBizState)
        {
            sql.set("Pr_FlowBizState", null);
            any = true;
        }
        else if (patch.FlowBizState != null)
        {
            sql.set("Pr_FlowBizState", patch.FlowBizState.Value);
            any = true;
        }
        if (patch.FlowStarted != null)
        {
            sql.set("Pr_FlowStarted", patch.FlowStarted.Value);
            any = true;
        }
        if (patch.ProcInstId != null)
        {
            sql.set("Pr_ProcInstId", patch.ProcInstId.Value);
            any = true;
        }
        if (!any) return;
        sql.setTable("Oa_PermRequest").where("Pr_Id", oid).doUpdate();
    }
}
