namespace SleveenAdmin.Sailflow.Service;

/// <summary>
/// 发起绑定匹配纯函数：Org 精确→公共、MatchQuery 子集、Conditions 合并（请求覆盖同名键）。
/// </summary>
public static class SailStartBindMatch
{
    /// <summary>解析 URL 查询串为字典；空或仅 ? → 空字典。重复键后者覆盖。</summary>
    public static Dictionary<string, string> ParseQuery(string? raw)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var s = (raw ?? "").Trim();
        if (s.StartsWith('?')) s = s[1..];
        if (string.IsNullOrWhiteSpace(s)) return result;

        foreach (var part in s.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var i = part.IndexOf('=');
            string key;
            string val;
            if (i < 0)
            {
                key = Uri.UnescapeDataString(part.Trim());
                val = "";
            }
            else
            {
                key = Uri.UnescapeDataString(part[..i].Trim());
                val = Uri.UnescapeDataString(part[(i + 1)..].Trim());
            }
            if (string.IsNullOrEmpty(key)) continue;
            result[key] = val;
        }
        return result;
    }

    /// <summary>
    /// 边上 MatchQuery 为请求上下文的子集：边上每个键值均须出现在上下文中（大小写不敏感）。
    /// 边上无键 = 通配（恒 true）。
    /// </summary>
    public static bool MatchQuerySubset(string? edgeMatchQuery, IReadOnlyDictionary<string, string>? context)
    {
        var required = ParseQuery(edgeMatchQuery);
        if (required.Count == 0) return true;
        if (context == null || context.Count == 0) return false;

        var ctx = context is Dictionary<string, string> d
                  && d.Comparer == StringComparer.OrdinalIgnoreCase
            ? d
            : new Dictionary<string, string>(context, StringComparer.OrdinalIgnoreCase);

        foreach (var kv in required)
        {
            if (!ctx.TryGetValue(kv.Key, out var got)) return false;
            if (!string.Equals(got ?? "", kv.Value ?? "", StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Org：先精确命中当前单位边；若无命中则回落 OrgId 为空的公共边。
    /// 入参 edges 应已按 Enabled 过滤。
    /// </summary>
    public static List<T> FilterByOrg<T>(IEnumerable<T> edges, string? orgId, Func<T, string?> getOrgId)
    {
        var org = (orgId ?? "").Trim();
        var list = edges?.ToList() ?? new List<T>();
        if (list.Count == 0) return list;

        if (!string.IsNullOrEmpty(org))
        {
            var exact = list.Where(e =>
                string.Equals((getOrgId(e) ?? "").Trim(), org, StringComparison.OrdinalIgnoreCase)).ToList();
            if (exact.Count > 0) return exact;
        }

        return list.Where(e => string.IsNullOrWhiteSpace(getOrgId(e))).ToList();
    }

    /// <summary>DefaultStartParams ∪ 请求 Conditions；请求同名键覆盖。</summary>
    public static Dictionary<string, string> MergeConditions(
        string? defaultStartParams,
        IReadOnlyDictionary<string, string>? request)
    {
        var merged = ParseQuery(defaultStartParams);
        if (request == null) return merged;
        foreach (var kv in request)
        {
            if (string.IsNullOrWhiteSpace(kv.Key)) continue;
            merged[kv.Key.Trim()] = kv.Value ?? "";
        }
        return merged;
    }

    /// <summary>将对象字典或 query 串规范为上下文字典。</summary>
    public static Dictionary<string, string> NormalizeContext(
        string? contextQuery,
        IReadOnlyDictionary<string, string>? contextMap)
    {
        var map = ParseQuery(contextQuery);
        if (contextMap == null) return map;
        foreach (var kv in contextMap)
        {
            if (string.IsNullOrWhiteSpace(kv.Key)) continue;
            map[kv.Key.Trim()] = kv.Value ?? "";
        }
        return map;
    }
}
