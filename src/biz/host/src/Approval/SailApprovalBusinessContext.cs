using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;

namespace sailflow.biz.Approval;

/// <summary>审批业务门面上下文（宿主发起模板可 <see cref="ToRunner"/>）。</summary>
public class SailApprovalBusinessContext
{
    /// <summary>已废弃，改用 <see cref="BizChannel"/>。读写仍保留，供 HTTP FormCode 别名。</summary>
    [Obsolete("Use BizChannel")]
    public string FormCode { get; set; } = "";
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
    public string ProcessId { get; set; } = "";
    public string Version { get; set; } = "1";
    public string BizChannel { get; set; } = "";
    public string BizPK { get; set; } = "";
    public string? BizType { get; set; }
    public string? BizCode { get; set; }
    public string? BizName { get; set; }
    public string ProcessInstanceId { get; set; } = "";
    public Dictionary<string, string> Conditions { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>发起/查询 JSON（Submit 入参）。</summary>
    public string? PayloadJson { get; set; }

    /// <summary>Handler 可挂业务实体等。</summary>
    public object? Data { get; set; }

    public FissionChange? Item { get; set; }
    public int? FissionLiveCount { get; set; }
    public int? FissionRejectedCount { get; set; }
    public string? ButtonId { get; set; }

    /// <summary>触发终态的引擎事件（可选）。</summary>
    public EventFireTypeEnum? FinishEvent { get; set; }

    /// <summary>OnFinish 结论：<see cref="ApprovalOutcomeCodes"/>。</summary>
    public string? Outcome { get; set; }

    /// <summary>OnAborted 种类。</summary>
    public ApprovalAbortKind? AbortKind { get; set; }

    /// <summary>Gate Completing 时的操作。</summary>
    public FlowOperation? CompletingOperation { get; set; }

    public string? Error { get; set; }

    /// <summary>
    /// Sync Hook 同事务 kit（来自 <c>FlowHookContext.Kit</c>）。
    /// 回写业务表时必须用此连接，勿另开 <c>UseRunSQL</c>。
    /// </summary>
    public SQLBuilder? Kit { get; set; }

    /// <summary>发起首跳办理人；空则 Host 可按首个人工节点默认填当前用户。</summary>
    public IDictionary<string, PerformerList>? NextActivityPerformers { get; set; }

    /// <summary>发起纳入的裂变明细；有列表即本实例进入裂变。</summary>
    public IList<FissionItemInput>? FissionItems { get; set; }

    /// <summary>流程要求发起必须带明细。</summary>
    public bool? FissionEnabled { get; set; }
    public int? FissionMaxItems { get; set; }
    public int? FissionMaxLiveCohorts { get; set; }
    public int? FissionMaxGeneration { get; set; }
    public bool FissionRequired { get; set; }

    /// <summary>裂变汇聚策略。空则引擎按 WaitAll。</summary>
    public string? FissionJoinPolicy { get; set; }

    /// <summary>Threshold 门槛。</summary>
    public string? FissionThreshold { get; set; }

    /// <summary>先放行后再入策略。</summary>
    public string? FissionLateItemArrival { get; set; }

    /// <summary>Threshold 达阈后剩余明细策略。</summary>
    public string? FissionThresholdRemainder { get; set; }

    /// <summary>回归熔合策略。</summary>
    public string? FissionReturnFuse { get; set; }

    /// <summary>同岗自动熔合。</summary>
    public bool? FissionFuseSameActivity { get; set; }

    public FlowCommandContext ToRunner()
    {
        var context = new FlowCommandContext
        {
            UserId = UserId,
            UserName = UserName,
            ProcessId = ProcessId,
            Version = string.IsNullOrWhiteSpace(Version) ? "1" : Version,
            Conditions = Conditions.Count > 0 ? new Dictionary<string, string>(Conditions) : null,
            NextActivityPerformers = NextActivityPerformers,
            FissionItems = FissionItems,
            FissionEnabled = FissionEnabled,
            FissionMaxItems = FissionMaxItems,
            FissionMaxLiveCohorts = FissionMaxLiveCohorts,
            FissionMaxGeneration = FissionMaxGeneration,
            FissionRequired = FissionRequired,
            FissionJoinPolicy = FissionJoinPolicy,
            FissionThreshold = FissionThreshold,
            FissionLateItemArrival = FissionLateItemArrival,
            FissionThresholdRemainder = FissionThresholdRemainder,
            FissionReturnFuse = FissionReturnFuse,
            FissionFuseSameActivity = FissionFuseSameActivity
        };
        context.ApplyBizData(new BizDataDto
        {
            BizPK = BizPK,
            BizType = BizType,
            BizCode = BizCode,
            BizChannel = ResolveBizChannel(),
            BizName = BizName
        });
        return context;
    }

    string ResolveBizChannel()
    {
        if (!string.IsNullOrWhiteSpace(BizChannel))
            return BizChannel;
#pragma warning disable CS0618
        return FormCode ?? "";
#pragma warning restore CS0618
    }
}
