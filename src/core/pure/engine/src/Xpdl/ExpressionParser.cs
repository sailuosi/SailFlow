using System;
using System.Collections.Generic;

namespace sailflow.xml
{
    /// <summary>
    /// 旧静态表达式入口。实现已迁到 <c>IExpressionEngine</c>（默认 LINQ 在 sailflow.bizRule）。
    /// 运行路径请走 <c>SailClient.Expressions</c>。
    /// </summary>
    [Obsolete("Use SailClient.Expressions / IExpressionEngine. ExpressionParser no longer evaluates expressions.")]
    public class ExpressionParser
    {
        const string Hint =
            "ExpressionParser is retired. Mount IExpressionEngine via UseExpressionEngine / UseBizExpressions / UseBizRules.";

        /// <summary>已退役。请改用 <c>IExpressionEngine.EvaluateBoolean</c>。</summary>
        public static bool Parse(string expressionReplaced)
            => throw new InvalidOperationException(Hint);

        /// <summary>已退役。变量绑定由 <c>IExpressionEngine</c> 完成，不再改写表达式源码。</summary>
        public static string ReplaceParameterToValue(string expression, IDictionary<string, string> dictoinary)
            => throw new InvalidOperationException(Hint);

        /// <summary>判断字符串是否是数字类型（至少一位数字；空串不算）。</summary>
        public static bool IsNumeric(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            return System.Text.RegularExpressions.Regex.IsMatch(value, @"^[+-]?\d+(\.\d+)?$");
        }

        /// <summary>兼容旧名。新代码请走表达式引擎，勿再拼接源码。</summary>
        public static string EscapeDynamicLinqStringLiteral(string value)
            => value ?? string.Empty;

        /// <summary>兼容旧名：同 <see cref="EscapeDynamicLinqStringLiteral"/>。</summary>
        public static string EscapeCSharpStringLiteral(string value)
            => EscapeDynamicLinqStringLiteral(value);
    }
}
