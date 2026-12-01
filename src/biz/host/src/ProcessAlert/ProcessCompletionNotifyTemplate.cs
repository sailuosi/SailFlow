using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace sailflow.biz.ProcessAlert;

/// <summary>办结通知主题/正文模版初步解析（简单 <c>{Key}</c> 替换）。</summary>
public static class ProcessCompletionNotifyTemplate
{
    static readonly Regex TokenRegex = new(@"\{([A-Za-z0-9_]+)\}", RegexOptions.Compiled);

    public const string DefaultSubjectTemplate = "流程办结：{Title}";
    public const string DefaultBodyTemplate = "您参与的流程「{Title}」已于 {EndedAt} 办结。";

    /// <summary>由实例快照构建占位符字典。</summary>
    public static IReadOnlyDictionary<string, string> BuildTokens(ProcessCompletionNotifyPayload snapshot)
    {
        if (snapshot == null)
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var title = FirstNonEmpty(snapshot.Title, snapshot.ProcessName, snapshot.ProcessInstanceId);
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Title"] = title,
            ["ProcessName"] = snapshot.ProcessName ?? "",
            ["ProcessInstanceId"] = snapshot.ProcessInstanceId ?? "",
            ["BizPK"] = snapshot.BizPK ?? "",
            ["BizCode"] = snapshot.BizCode ?? "",
            ["BizName"] = snapshot.BizName ?? "",
            ["BizChannel"] = snapshot.BizChannel ?? "",
            ["BizType"] = snapshot.BizType ?? "",
            ["StarterId"] = snapshot.StarterId ?? "",
            ["StarterName"] = snapshot.StarterName ?? "",
            ["EndedUserId"] = snapshot.EndedUserId ?? "",
            ["EndedUserName"] = snapshot.EndedUserName ?? "",
            ["EndedAt"] = FormatEndedAt(snapshot.EndedAt)
        };
    }

    /// <summary>渲染主题；空模版回落默认。</summary>
    public static string RenderSubject(string? template, IReadOnlyDictionary<string, string> tokens)
    {
        var raw = string.IsNullOrWhiteSpace(template) ? DefaultSubjectTemplate : template.Trim();
        return Render(raw, tokens);
    }

    /// <summary>渲染正文；空模版回落默认。</summary>
    public static string RenderBody(string? template, IReadOnlyDictionary<string, string> tokens)
    {
        var raw = string.IsNullOrWhiteSpace(template) ? DefaultBodyTemplate : template.Trim();
        return Render(raw, tokens);
    }

    /// <summary>未知占位符保留原文。</summary>
    public static string Render(string template, IReadOnlyDictionary<string, string>? tokens)
    {
        if (string.IsNullOrEmpty(template))
            return "";
        if (tokens == null || tokens.Count == 0)
            return template;

        return TokenRegex.Replace(template, m =>
        {
            var key = m.Groups[1].Value;
            if (tokens.TryGetValue(key, out var value))
                return value ?? "";
            return m.Value;
        });
    }

    static string FormatEndedAt(DateTime? endedAt)
    {
        if (endedAt == null)
            return "";
        return endedAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    static string FirstNonEmpty(params string?[] values)
    {
        if (values == null)
            return "";
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v))
                return v.Trim();
        }
        return "";
    }
}
