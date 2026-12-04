namespace sailflow.join;

/// <summary>
/// 汇聚 Activate/Depart 运行时管道（薄契约）。
/// 实现由 <c>sailflow.join</c> 经 <c>UseJoinPolicies</c> 注入；engine 只调用。
/// </summary>
public interface IJoinPolicyPipeline
{
    /// <summary>
    /// 按相位求值。返回 false：未挂策略/未处理（调用方应回落硬编码）。
    /// Type 未注册：抛异常，不返回 false。
    /// </summary>
    bool TryEvaluate(JoinInvokeRequest request, out JoinJudgeResult result);
}
