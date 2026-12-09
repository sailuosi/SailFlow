namespace sailflow.nextStep;
/// <summary>
/// 连线 / Conditional 条件表达式求值器（属 NextStep 管道，≠ ScriptMethod）。
/// <see cref="TryEvaluate"/> 返回 null 表示交下一 Order；true/false 终止链（null ≠ false）。
/// </summary>
public interface IConditionEvaluator
{
    /// <summary>Options 已命中后的第二道门；默认 true。</summary>
    bool IsMatch(ConditionEvaluateContext ctx);

    /// <summary>尝试求值；null=移交下一 Evaluator，true/false=终止链。</summary>
    bool? TryEvaluate(ConditionEvaluateContext ctx);
}
