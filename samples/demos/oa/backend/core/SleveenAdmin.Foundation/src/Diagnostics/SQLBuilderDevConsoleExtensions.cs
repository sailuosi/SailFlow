using mooSQL.data;

namespace SleveenAdmin.Foundation.Diagnostics;

/// <summary>
/// 用 <see cref="DevConsole"/> 侧边框打印 SQLBuilder 执行 SQL（开发核验）。
/// </summary>
public static class SQLBuilderDevConsoleExtensions
{
    /// <summary>
    /// 登记打印：执行时用 DevConsole 框输出参数已替换的 SQL。语义同 <see cref="SQLBuilder.print"/>。
    /// </summary>
    public static SQLBuilder println(this SQLBuilder sql, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(sql);
        var head = string.IsNullOrWhiteSpace(title) ? "SQL" : title.Trim();
        return sql.print(text =>
        {
            var body = string.IsNullOrEmpty(text)
                ? Array.Empty<string>()
                : text.Replace("\r\n", "\n").Split('\n');
            DevConsole.WriteBlock(head, description: null, body);
        });
    }
}
