using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using sailflow.expr;
using sailflow.utils;

namespace sailflow.hub.Expr;

/// <summary>
/// 默认表达式能力体：Dynamic LINQ externals 绑定，变量值不拼进表达式源码。
/// 由 <c>UseBizExpressions</c> / <c>UseBizRules</c> 挂到 <c>SailClient.Expressions</c>。
/// </summary>
public sealed class LinqExpressionEngine : IExpressionEngine
{
    static readonly Regex SuspiciousInvoke = new(
        @"\b(new|typeof|Convert|System\.|Process\.|File\.|Assembly)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    static readonly Regex SingleIdentifier = new(
        @"^\s*@?[A-Za-z_][A-Za-z0-9_]*\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <inheritdoc />
    public bool EvaluateBoolean(string expression, IDictionary<string, string> variables)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return true;
        var raw = EvaluateCore(typeof(bool), expression, variables);
        return Convert.ToBoolean(raw, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public object Evaluate(string expression, IDictionary<string, string> variables)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return null;
        return EvaluateCore(typeof(object), expression, variables);
    }

    /// <inheritdoc />
    public T Evaluate<T>(string expression, IDictionary<string, string> variables)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return default;
        var raw = EvaluateCore(typeof(T), expression, variables);
        if (raw is T typed)
            return typed;
        if (raw == null)
            return default;
        return (T)Convert.ChangeType(raw, typeof(T), CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public string Interpolate(string expression, IDictionary<string, string> variables)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return string.Empty;

        var trimmed = expression.Trim();
        if (SingleIdentifier.IsMatch(trimmed) && TryGetVariable(trimmed, variables, out var direct))
            return direct ?? string.Empty;

        var raw = Evaluate(trimmed, variables);
        return raw == null ? string.Empty : Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    static object EvaluateCore(Type resultType, string expression, IDictionary<string, string> variables)
    {
        RejectSuspiciousExpression(expression);
        var externals = BindExternals(expression, variables);
        var parsed = System.Linq.Dynamic.DynamicExpression.Parse(resultType, expression, externals);
        var lambda = Expression.Lambda(parsed);
        return lambda.Compile().DynamicInvoke();
    }

    static Dictionary<string, object> BindExternals(string expression, IDictionary<string, string> variables)
    {
        var bag = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (variables == null || variables.Count == 0)
            return bag;

        foreach (var kv in variables)
        {
            if (string.IsNullOrEmpty(kv.Key))
                continue;

            var raw = kv.Value ?? string.Empty;
            object bound;
            if (IsNumeric(raw) && !PrefersStringLiteral(expression, kv.Key))
            {
                bound = ParseNumber(raw);
            }
            else
            {
                RejectUnsafeStringValue(raw);
                bound = raw;
            }

            WriteAliases(bag, kv.Key, bound);
        }

        return bag;
    }

    static void WriteAliases(IDictionary<string, object> bag, string key, object bound)
    {
        bag[key] = bound;
        if (key[0] == '@' && key.Length > 1)
            bag[key.Substring(1)] = bound;
        else
            bag["@" + key] = bound;
    }

    static bool TryGetVariable(string identifier, IDictionary<string, string> variables, out string value)
    {
        value = null;
        if (variables == null)
            return false;
        if (variables.TryGetValue(identifier, out value))
            return true;
        var bare = identifier[0] == '@' && identifier.Length > 1 ? identifier.Substring(1) : identifier;
        if (!string.Equals(bare, identifier, StringComparison.Ordinal)
            && variables.TryGetValue(bare, out value))
            return true;
        if (identifier[0] != '@' && variables.TryGetValue("@" + identifier, out value))
            return true;
        return false;
    }

    static object ParseNumber(string raw)
    {
        if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
            return integer;
        if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var dec))
            return dec;
        return raw;
    }

    static bool PrefersStringLiteral(string expression, string key)
    {
        foreach (var name in IdentifierNames(key))
        {
            var ident = Regex.Escape(name);
            const string bound = @"(?<![A-Za-z0-9_@])";
            const string end = @"(?![A-Za-z0-9_@])";
            if (Regex.IsMatch(expression, bound + ident + end + @"\s*(==|!=|=|<>)\s*"""))
                return true;
            if (Regex.IsMatch(expression, @"""[^""]*""\s*(==|!=|=|<>)\s*" + bound + ident + end))
                return true;
            if (Regex.IsMatch(
                    expression,
                    bound + ident + end + @"\s*\.\s*(Contains|StartsWith|EndsWith|Equals|ToLower|ToUpper|Trim|Substring|IndexOf|Replace)\s*\(",
                    RegexOptions.IgnoreCase))
                return true;
        }
        return false;
    }

    static IEnumerable<string> IdentifierNames(string key)
    {
        yield return key;
        if (key[0] == '@' && key.Length > 1)
            yield return key.Substring(1);
        else
            yield return "@" + key;
    }

    static bool IsNumeric(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;
        return Regex.IsMatch(value, @"^[+-]?\d+(\.\d+)?$");
    }

    static void RejectUnsafeStringValue(string raw)
    {
        if (raw == null)
            return;
        for (var i = 0; i < raw.Length; i++)
        {
            if (char.IsControl(raw[i]) && raw[i] != '\t')
                throw new WfXpdlException(
                    "Condition variable contains control character. ReasonCode=BadConditionVariable");
        }
    }

    static void RejectSuspiciousExpression(string expression)
    {
        if (SuspiciousInvoke.IsMatch(expression))
            throw new WfXpdlException(
                "Condition expression contains disallowed tokens. ReasonCode=BadConditionExpression");
    }
}
