using System;
using sailflow.hosting;

namespace sailflow.expr;

/// <summary>表达式引擎未挂载时快速失败。</summary>
public static class ExpressionEngineRequire
{
    /// <summary>
    /// ConfigureHint。
    /// </summary>
    public const string ConfigureHint =
        "No IExpressionEngine registered. "
        + "Call UseBizExpressions() / UseBizRules() / UseBizRuntimeDefaults(), "
        + "or UseExpressionEngine(...).";

    /// <summary>
    /// GetRequired。
    /// </summary>
    public static IExpressionEngine GetRequired(SailClient sail)
    {
        var engine = sail?.Expressions;
        if (engine != null)
            return engine;
        throw new InvalidOperationException(ConfigureHint);
    }
}
