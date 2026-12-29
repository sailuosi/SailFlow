using System.Collections.Generic;
using sailflow.utils;

namespace sailflow.biz.Command;

/// <summary>
/// HTTP/宿主命令请求袋：办理相关字段；不含 <see cref="FlowCommandContext.AdminOps"/> /
/// <see cref="FlowCommandContext.UserId"/> / <see cref="FlowCommandContext.UserName"/>（由投影写入）。
/// </summary>
public sealed class SailFlowCommandRequest
{
    public string? BizChannel { get; set; }
    public string? BizPK { get; set; }
    public string? BizCode { get; set; }
    public string? BizType { get; set; }
    public string? BizName { get; set; }
    public BizDataDto? BizData { get; set; }

    public string? ProcessId { get; set; }
    public string? ProcessCode { get; set; }
    public string? Version { get; set; }

    public string? CompanyId { get; set; }
    public string? StartUnitId { get; set; }
    public string? StartUnitCode { get; set; }
    public string? StartUnitName { get; set; }

    public string? TaskId { get; set; }
    public string? ProcessInstanceId { get; set; }
    public string? ActivityInstanceId { get; set; }

    public ApprovalStatusEnum ApprovalStatus { get; set; }

    public IDictionary<string, string>? Conditions { get; set; }
    public IDictionary<string, string>? DynamicVariables { get; set; }
    public ControlParameterSheet? ControlParameterSheet { get; set; }
    public IDictionary<string, PerformerList>? NextActivityPerformers { get; set; }
    public NextPerformerIntTypeEnum NextPerformerType { get; set; }

    public string? MessageTopic { get; set; }
    public int? Hurry { get; set; }
    public string? Tips { get; set; }
    public string? RowPara { get; set; }

    public IList<FissionItemInput>? FissionItems { get; set; }
    public bool? FissionEnabled { get; set; }
    public int? FissionMaxItems { get; set; }
    public int? FissionMaxLiveCohorts { get; set; }
    public int? FissionMaxGeneration { get; set; }
    public bool FissionRequired { get; set; }
    public string? CohortId { get; set; }
    public IList<FissionItemDecision>? ItemDecisions { get; set; }
    public string? FissionJoinPolicy { get; set; }
    public string? FissionThreshold { get; set; }
    public string? FissionLateItemArrival { get; set; }
    public string? FissionThresholdRemainder { get; set; }
    public string? FissionReturnFuse { get; set; }
    public bool? FissionFuseSameActivity { get; set; }

    /// <summary>投影为办理 Context（AdminOps=false）。</summary>
    public FlowCommandContext ToTaskContext(string userId, string? userName = null)
        => ToContext(userId, userName, adminOps: false);

    /// <summary>投影为运维 Context（AdminOps=true）。由 Admin* 入口选用。</summary>
    public FlowCommandContext ToManageContext(string userId, string? userName = null)
        => ToContext(userId, userName, adminOps: true);

    FlowCommandContext ToContext(string userId, string? userName, bool adminOps)
    {
        var ctx = new FlowCommandContext
        {
            BizChannel = BizChannel,
            BizPK = BizPK,
            BizCode = BizCode,
            BizType = BizType,
            BizName = BizName,
            BizData = BizData,
            ProcessId = ProcessId,
            ProcessCode = ProcessCode,
            Version = Version,
            CompanyId = CompanyId,
            StartUnitId = StartUnitId,
            StartUnitCode = StartUnitCode,
            StartUnitName = StartUnitName,
            TaskId = TaskId,
            ProcessInstanceId = ProcessInstanceId,
            ActivityInstanceId = ActivityInstanceId,
            ApprovalStatus = ApprovalStatus,
            DynamicVariables = DynamicVariables,
            ControlParameterSheet = ControlParameterSheet,
            NextActivityPerformers = NextActivityPerformers,
            NextPerformerType = NextPerformerType,
            MessageTopic = MessageTopic,
            Hurry = Hurry,
            Tips = Tips,
            RowPara = RowPara,
            FissionItems = FissionItems,
            FissionEnabled = FissionEnabled,
            FissionMaxItems = FissionMaxItems,
            FissionMaxLiveCohorts = FissionMaxLiveCohorts,
            FissionMaxGeneration = FissionMaxGeneration,
            FissionRequired = FissionRequired,
            CohortId = CohortId,
            ItemDecisions = ItemDecisions,
            FissionJoinPolicy = FissionJoinPolicy,
            FissionThreshold = FissionThreshold,
            FissionLateItemArrival = FissionLateItemArrival,
            FissionThresholdRemainder = FissionThresholdRemainder,
            FissionReturnFuse = FissionReturnFuse,
            FissionFuseSameActivity = FissionFuseSameActivity,
            UserId = userId,
            UserName = string.IsNullOrWhiteSpace(userName) ? userId : userName,
        };
        if (adminOps)
            ctx.ElevateAdminOps();
        if (Conditions != null)
            ctx.Conditions = Conditions;
        ctx.ApplyBizData();
        return ctx;
    }
}
