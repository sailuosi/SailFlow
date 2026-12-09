namespace sailflow.join;

/// <summary>
/// 汇聚 Activate/Depart 运行时管道（薄契约）：与办理 Leave 正交，只判定支路令牌是否齐。
/// 实现由 <c>sailflow.join</c> 经 <c>UseJoinPolicies</c> 注入；engine 只调用；未挂管道须抛异常，不回落硬编码。
/// </summary>
public interface IJoinPolicyPipeline
{
    /// <summary>
    /// 按相位（Activate/Depart）求值。返回 false 表示本策略未处理（交下一策略）；
    /// PolicyType 未注册则抛异常，不得静默当 Waiting。
    /// </summary>
    bool TryEvaluate(JoinInvokeRequest request, out JoinJudgeResult result);
}
