using System;
using System.Collections.Generic;
using sailflow.expr;
using sailflow.nextStep;
using sailflow.utils;

namespace sailflow.runtime.NextStep;

/// <summary>
/// 默认条件求值适配器：把连线表达式交给 <c>SailClient.Expressions</c>。
/// 经 <c>UseSailRuntimeDefaults</c> 挂入 <c>UseNextStepRoute</c>；LINQ 能力体由 ext <c>UseBizExpressions</c> 挂载。
/// 未配置 Evaluator 或未挂表达式引擎时，有条件表达式会快速失败。
/// </summary>
public sealed class LinqDynamicConditionEvaluator : IConditionEvaluator
{
    static readonly IDictionary<string, string> Empty =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public bool IsMatch(ConditionEvaluateContext ctx) => true;

    public bool? TryEvaluate(ConditionEvaluateContext ctx)
    {
        if (ctx == null || string.IsNullOrWhiteSpace(ctx.Expression))
            return true;

        try
        {
            var engine = ExpressionEngineRequire.GetRequired(ctx.Sail);
            return engine.EvaluateBoolean(ctx.Expression, ctx.Variables ?? Empty);
        }
        catch (WfXpdlException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new WfXpdlException(
                $"Condition evaluation failed: {ex.Message}. ReasonCode=ConditionEvalFailed",
                ex);
        }
    }
}
