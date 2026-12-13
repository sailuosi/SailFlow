using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SleveenAdmin.System.Access.Policy;

public sealed class OaAccessConditionGroup
{
    public List<OaAccessCondition> Conditions { get; set; } = [];
}

public sealed class OaAccessCondition
{
    public string Attr { get; set; } = "";
    public string Op { get; set; } = "eq";
    public string? Value { get; set; }
}

public static class OaAccessConditionEngine
{
    static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static List<OaAccessConditionGroup> ParseGroups(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<OaAccessConditionGroup>>(json, JsonOpts) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static bool Evaluate(IReadOnlyList<OaAccessConditionGroup> groups, IReadOnlyDictionary<string, string> attrs)
    {
        if (groups.Count == 0) return true;
        foreach (var g in groups)
        {
            if (g.Conditions.Count == 0) continue;
            if (g.Conditions.All(c => Match(c, attrs))) return true;
        }
        return false;
    }

    public static bool Match(OaAccessCondition c, IReadOnlyDictionary<string, string> attrs)
    {
        var key = (c.Attr ?? "").Trim().ToLowerInvariant();
        attrs.TryGetValue(key, out var actual);
        actual ??= "";
        var expected = c.Value ?? "";
        var op = (c.Op ?? "eq").Trim().ToLowerInvariant();

        return op switch
        {
            "eq" => string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase),
            "neq" => !string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase),
            "in" => SplitList(expected).Any(x => string.Equals(x, actual, StringComparison.OrdinalIgnoreCase)),
            "not_in" => !SplitList(expected).Any(x => string.Equals(x, actual, StringComparison.OrdinalIgnoreCase)),
            "between" => Between(actual, expected),
            "cidr" or "in_cidr" => IpInCidrs(actual, expected),
            _ => false
        };
    }

    static IEnumerable<string> SplitList(string raw) =>
        raw.Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    static bool Between(string actual, string expected)
    {
        var parts = expected.Split("..", 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2) return false;
        if (TimeSpan.TryParse(actual, CultureInfo.InvariantCulture, out var t) &&
            TimeSpan.TryParse(parts[0], CultureInfo.InvariantCulture, out var a) &&
            TimeSpan.TryParse(parts[1], CultureInfo.InvariantCulture, out var b))
        {
            if (a <= b) return t >= a && t <= b;
            return t >= a || t <= b; // 跨零点
        }
        return string.CompareOrdinal(actual, parts[0]) >= 0 && string.CompareOrdinal(actual, parts[1]) <= 0;
    }

    static bool IpInCidrs(string ipText, string cidrs)
    {
        if (!IPAddress.TryParse(ipText, out var ip)) return false;
        foreach (var cidr in SplitList(cidrs))
        {
            if (IpInCidr(ip, cidr)) return true;
        }
        return false;
    }

    static bool IpInCidr(IPAddress ip, string cidr)
    {
        var m = Regex.Match(cidr.Trim(), @"^(?<net>[^/]+)/(?<bits>\d+)$");
        if (!m.Success)
            return IPAddress.TryParse(cidr, out var single) && ip.Equals(single);
        if (!IPAddress.TryParse(m.Groups["net"].Value, out var network)) return false;
        if (!int.TryParse(m.Groups["bits"].Value, out var bits)) return false;
        var ipBytes = ip.GetAddressBytes();
        var netBytes = network.GetAddressBytes();
        if (ipBytes.Length != netBytes.Length) return false;
        var full = bits / 8;
        var rem = bits % 8;
        for (var i = 0; i < full; i++)
            if (ipBytes[i] != netBytes[i]) return false;
        if (rem == 0) return true;
        var mask = (byte)(0xFF << (8 - rem));
        return (ipBytes[full] & mask) == (netBytes[full] & mask);
    }
}
