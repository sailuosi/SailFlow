namespace sailflow.expr;

/// <summary>
/// 规则引擎等实现可接收当前 <see cref="IExpressionEngine"/>。
/// <c>SailClient.useExpressionEngine</c> / <c>addRuleEngine</c> 会把已挂能力体灌进去。
/// </summary>
public interface IExpressionEngineAware
{
    /// <summary>挂上（或覆盖）表达式能力体。</summary>
    void UseExpressions(IExpressionEngine expressions);
}
