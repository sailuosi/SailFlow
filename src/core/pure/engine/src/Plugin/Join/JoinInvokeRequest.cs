using sailflow.data;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.join;

/// <summary>汇聚管道调用入参（引擎组装；策略只读）。</summary>
public class JoinInvokeRequest
{
    /// <summary>
    /// 获取或设置 ProcessInstanceId。
    /// </summary>
    public string ProcessInstanceId { get; set; }

    /// <summary>汇聚网关设计活动。</summary>
    public Activity JoinActivity { get; set; }

    /// <summary>当前汇聚活动实例（已累加本支 token 后）。</summary>
    public ActivityInstanceEntity JoinActivityInstance { get; set; }

    /// <summary>已到达支数（通常 = TokensHad）。</summary>
    public int ArrivedCount { get; set; }

    /// <summary>分母：And=入边数 / Or=已发支数；XOr 可忽略。</summary>
    public int Denominator { get; set; }

    /// <summary>
    /// 获取或设置 GatewayDirection。
    /// </summary>
    public GatewayDirectionEnum GatewayDirection { get; set; }

    /// <summary><see cref="JoinPhase"/> Activate 或 Depart。</summary>
    public string Phase { get; set; }

    /// <summary>本相位 Type（BPMN 或方向推断）。</summary>
    public string PolicyType { get; set; }

    /// <summary>本相位 params JSON（可空）。</summary>
    public string PolicyParamsJson { get; set; }

    /// <summary>本次到达的转移定义 Id（BPMN sequenceFlow id）。</summary>
    public string CurrentTransitionId { get; set; }

    /// <summary>
    /// 已到达本汇聚 AI 的转移 Id 集合（含本次；由引擎从 Track 按 ToActInstanceId 汇总）。
    /// 供 Params <c>branches</c> / <c>branchMode</c> 判定。
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<string> ArrivedTransitionIds { get; set; }
}
