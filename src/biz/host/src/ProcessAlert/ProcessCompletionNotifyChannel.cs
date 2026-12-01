using System;
using System.Collections.Generic;

namespace sailflow.biz.ProcessAlert;

/// <summary>
/// 办结通知通道。已知码：<see cref="Message"/> / <see cref="Email"/> / <see cref="Sms"/>；未知码仍可保留原文字符串。
/// </summary>
public readonly struct ProcessCompletionNotifyChannel : IEquatable<ProcessCompletionNotifyChannel>
{
    public const string Message = "message";
    public const string Email = "email";
    public const string Sms = "sms";

    public ProcessCompletionNotifyChannel(string code)
    {
        Code = string.IsNullOrWhiteSpace(code) ? "" : code.Trim().ToLowerInvariant();
    }

    /// <summary>规范化后的通道码（小写）。</summary>
    public string Code { get; }

    public bool IsEmpty => string.IsNullOrEmpty(Code);

    public bool IsMessage => string.Equals(Code, Message, StringComparison.Ordinal);
    public bool IsEmail => string.Equals(Code, Email, StringComparison.Ordinal);
    public bool IsSms => string.Equals(Code, Sms, StringComparison.Ordinal);

    public static ProcessCompletionNotifyChannel Parse(string? raw) => new(raw ?? "");

    /// <summary>解析逗号/分号/空格分隔的通道列表；去重保序。</summary>
    public static IReadOnlyList<ProcessCompletionNotifyChannel> ParseList(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return Array.Empty<ProcessCompletionNotifyChannel>();

        var result = new List<ProcessCompletionNotifyChannel>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in raw.Split(new[] { ',', ';', ' ', '|', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ch = Parse(part);
            if (ch.IsEmpty || !seen.Add(ch.Code))
                continue;
            result.Add(ch);
        }
        return result;
    }

    public bool Equals(ProcessCompletionNotifyChannel other) =>
        string.Equals(Code, other.Code, StringComparison.Ordinal);

    public override bool Equals(object? obj) =>
        obj is ProcessCompletionNotifyChannel other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Code ?? "");

    public override string ToString() => Code;
}
