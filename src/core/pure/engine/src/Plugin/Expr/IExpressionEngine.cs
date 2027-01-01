using System.Collections.Generic;

namespace sailflow.expr;

/// <summary>
/// 表达式能力体：条件求值、按类型求值、文本插值共用同一契约。
/// 实现由 ext 默认 LINQ 或宿主 <c>UseExpressionEngine</c> 挂到 <c>SailClient.Expressions</c>；后注册覆盖先注册。
/// </summary>
public interface IExpressionEngine
{
    /// <summary>将表达式求值为布尔。空表达式视为 true。</summary>
    bool EvaluateBoolean(string expression, IDictionary<string, string> variables);

    /// <summary>按表达式自身结果类型求值。空表达式返回 null。</summary>
    object Evaluate(string expression, IDictionary<string, string> variables);

    /// <summary>按指定结果类型求值。</summary>
    T Evaluate<T>(string expression, IDictionary<string, string> variables);

    /// <summary>将表达式求值为文本。单标识符优先直接取条件袋原值。</summary>
    string Interpolate(string expression, IDictionary<string, string> variables);
}
