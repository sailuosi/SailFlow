namespace SleveenAdmin.Sailflow.Dto;

/// <summary>流程「更多设置」ExtraJson 运行时模型（与前端 packExtraJson 对齐）。</summary>
public sealed class SailProcessExtraDto
{
    public bool AllowCancelRunningProcess { get; set; } = true;
    public bool AllowWithdrawTask { get; set; }
    public SailProcessIdRuleDto ProcessIdRule { get; set; } = new();
    /// <summary>0不处理 · 1本实例曾办过则自动过 · 2仅连续节点同人自动过。</summary>
    public int AutoApprovalType { get; set; }
    public SailTitleSettingDto TitleSetting { get; set; } = new();
    public SailSummarySettingDto SummarySetting { get; set; } = new();
    public SailHttpTriggerSettingDto? ProcessBeforeTriggerSetting { get; set; }
    public SailHttpTriggerSettingDto? ProcessAfterTriggerSetting { get; set; }
    public SailHttpTriggerSettingDto? TaskBeforeTriggerSetting { get; set; }
    public SailHttpTriggerSettingDto? TaskAfterTriggerSetting { get; set; }
    public SailPrintTemplateSettingDto PrintTemplateSetting { get; set; } = new();

    /// <summary>
    /// 流程级退回目标默认（Prev|Starter|History）。
    /// 非空时覆盖节点 NodePolicy.sendBackTarget；空则节点优先。
    /// </summary>
    public string? SendBackTarget { get; set; }

    /// <summary>
    /// 流程级再发送方式默认（ForwardNormal|ReturnToSender|UserChoose）。
    /// 非空时覆盖节点 NodePolicy.resubmitMode；空则节点优先。
    /// </summary>
    public string? ResubmitMode { get; set; }

    /// <summary>启用裂变：发起可带明细列表，办理台按行给结论。</summary>
    public bool FissionEnabled { get; set; }

    /// <summary>发起必须带明细列表；仅 FissionEnabled 时有意义。</summary>
    public int? FissionMaxItems { get; set; }
    public int? FissionMaxLiveCohorts { get; set; }
    public int? FissionMaxGeneration { get; set; }
    public bool FissionRequired { get; set; }

    /// <summary>汇聚策略：WaitAll / PartialRelease / Threshold。空则 WaitAll。</summary>
    public string? FissionJoinPolicy { get; set; }

    /// <summary>Threshold 门槛，如 3 或 50%。</summary>
    public string? FissionThreshold { get; set; }

    /// <summary>先放行后再入：CatchUpThenReenter / Reenter / Reject。</summary>
    public string? FissionLateItemArrival { get; set; }

    /// <summary>Threshold 达阈后剩余：Wait / PartialRelease。</summary>
    public string? FissionThresholdRemainder { get; set; }

    /// <summary>回归熔合：Auto / Never / RejectIfGone。</summary>
    public string? FissionReturnFuse { get; set; }

    /// <summary>同岗自动熔合。缺省开。</summary>
    public bool? FissionFuseSameActivity { get; set; }
}

public sealed class SailProcessIdRuleDto
{
    public bool Enable { get; set; }
    public string Prefix { get; set; } = "";
    public string Infix { get; set; } = "";
    public string Postfix { get; set; } = "";
    public int Length { get; set; } = 5;
}

public sealed class SailTitleSettingDto
{
    public bool Enable { get; set; }
    public string Title { get; set; } = "";
}

public sealed class SailSummarySettingDto
{
    public bool Enable { get; set; }
    public List<string> Summary { get; set; } = new();
}

public sealed class SailHttpTriggerSettingDto
{
    public string Url { get; set; } = "";
    public List<SailHttpKvDto> Header { get; set; } = new();
    public List<SailHttpKvDto> Body { get; set; } = new();
    public List<SailHttpKvDto> Response { get; set; } = new();
}

public sealed class SailHttpKvDto
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}

public sealed class SailPrintTemplateSettingDto
{
    public bool Enable { get; set; }
    public string Template { get; set; } = "";
}
