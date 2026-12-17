using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// Expression Parser（公开供规则引擎等扩展使用，如 bindingsJson when 表达式）。
    /// 变量替换对字符串做转义，防止内嵌引号逃逸进 Dynamic LINQ。
    /// </summary>
    public class ExpressionParser
    {
        static readonly Regex SuspiciousInvoke = new(
            @"\b(new|typeof|Convert|System\.|Process\.|File\.|Assembly)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>
        /// 解析表达式
        /// </summary>
        public static bool Parse(string expressionReplaced)
        {
            if (string.IsNullOrWhiteSpace(expressionReplaced))
                return true;

            RejectSuspiciousExpression(expressionReplaced);

            Expression e = System.Linq.Dynamic.DynamicExpression.Parse(typeof(Boolean), expressionReplaced);
            LambdaExpression LE = Expression.Lambda(e);
            Func<bool> testMe = (Func<bool>)LE.Compile();
            return testMe();
        }

        /// <summary>
        /// 取代条件表达式中的参数值（字符串字面量严格转义）。
        /// </summary>
        public static string ReplaceParameterToValue(string expression, IDictionary<string, string> dictoinary)
        {
            if (string.IsNullOrEmpty(expression) || dictoinary == null || dictoinary.Count == 0)
                return expression;

            foreach (KeyValuePair<string, string> p in dictoinary)
            {
                if (string.IsNullOrEmpty(p.Key))
                    continue;

                var raw = p.Value ?? string.Empty;
                if (raw.Length == 0 || !IsNumeric(raw))
                {
                    RejectUnsafeStringValue(raw);
                    // DynamicExpression 字符串字面量用双引号加倍转义（非 C# \"）
                    var s = "\"" + EscapeDynamicLinqStringLiteral(raw) + "\"";
                    expression = expression.Replace(p.Key, s);
                }
                else
                {
                    expression = expression.Replace(p.Key, raw);
                }
            }
            return expression;
        }

        /// <summary>
        /// 判断字符串是否是数字类型（至少一位数字；空串不算）。
        /// </summary>
        public static bool IsNumeric(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            return Regex.IsMatch(value, @"^[+-]?\d+(\.\d+)?$");
        }

        /// <summary>
        /// 将值编码为 Dynamic LINQ 双引号字符串内容（不含两侧引号）。
        /// 引号加倍；换行等控制字符拒绝（不引入反斜杠转义，因词法器不认 \\"）。
        /// </summary>
        public static string EscapeDynamicLinqStringLiteral(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var sb = new StringBuilder(value.Length + 8);
            foreach (var ch in value)
            {
                if (ch == '"')
                {
                    sb.Append("\"\"");
                    continue;
                }
                if (char.IsControl(ch))
                    throw new WfXpdlException(
                        "Condition variable contains control character. ReasonCode=BadConditionVariable");
                sb.Append(ch);
            }
            return sb.ToString();
        }

        /// <summary>兼容旧名：同 <see cref="EscapeDynamicLinqStringLiteral"/>。</summary>
        public static string EscapeCSharpStringLiteral(string value)
            => EscapeDynamicLinqStringLiteral(value);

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
}
