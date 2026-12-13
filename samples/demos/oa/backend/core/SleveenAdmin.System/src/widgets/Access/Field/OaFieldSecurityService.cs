using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.System.Access.Field;

[Scoped]
public sealed class OaFieldSecurityService(
    MooRepository<OaFieldSecurityRuleEntity> repo,
    IOptions<OaAccessOptions> options)
{
    static readonly object CacheLock = new();
    static List<OaFieldSecurityRuleEntity>? _cache;
    static DateTime _cacheAt = DateTime.MinValue;

    public IReadOnlyList<object> Entities() =>
        OaFieldEntityCatalog.All.Select(e => new { Code = e.Code, Fields = e.Fields }).ToList();

    public IReadOnlyList<OaFieldSecurityRuleEntity> List() =>
        repo.Repo.GetList(_ => true).OrderBy(x => x.EntityCode).ThenBy(x => x.FieldName).ToList();

    public Guid Create(OaFieldSecurityRuleEntity input)
    {
        Validate(input);
        if (FindDup(input) != null)
            throw new InvalidOperationException("同目标同实体同字段已有规则");
        input.Id = Guid.CreateVersion7();
        input.CreateTime = DateTime.Now;
        input.Status = string.IsNullOrWhiteSpace(input.Status) ? "Active" : input.Status;
        repo.Repo.Insert(input);
        Invalidate();
        return input.Id;
    }

    public void Update(Guid id, OaFieldSecurityRuleEntity input)
    {
        var row = repo.Repo.GetById(id) ?? throw new InvalidOperationException("规则不存在");
        Validate(input);
        row.TargetKind = input.TargetKind;
        row.TargetId = input.TargetId;
        row.TargetCode = input.TargetCode;
        row.EntityCode = input.EntityCode;
        row.FieldName = input.FieldName;
        row.ReadStrategy = input.ReadStrategy;
        row.Writable = input.Writable;
        row.PartialKeepLeft = input.PartialKeepLeft;
        row.PartialKeepRight = input.PartialKeepRight;
        row.RedactText = input.RedactText;
        row.Status = input.Status;
        if (FindDup(row, id) != null)
            throw new InvalidOperationException("同目标同实体同字段已有规则");
        repo.Repo.Update(row);
        Invalidate();
    }

    public void Delete(Guid id)
    {
        var row = repo.Repo.GetById(id) ?? throw new InvalidOperationException("规则不存在");
        repo.Repo.Delete(row);
        Invalidate();
    }

    public void EnsureWritable(string entityCode, string fieldName, Guid? userId, IEnumerable<string> dutyOrPostCodes)
    {
        if (!options.Value.FieldSecurityEnabled) return;
        var hit = Resolve(entityCode, fieldName, userId, dutyOrPostCodes);
        if (hit != null && !hit.Writable)
            throw new InvalidOperationException($"字段只读受保护: {entityCode}.{fieldName}");
    }

    public object? MaskObject(object? data, string entityCode, Guid? userId, IEnumerable<string> dutyOrPostCodes)
    {
        if (!options.Value.FieldSecurityEnabled || data is null) return data;
        var json = JsonSerializer.SerializeToNode(data);
        if (json is null) return data;
        ApplyNode(json, entityCode, userId, dutyOrPostCodes);
        return json;
    }

    public string? MaskJson(string? json, string entityCode, Guid? userId, IEnumerable<string> dutyOrPostCodes)
    {
        if (!options.Value.FieldSecurityEnabled || string.IsNullOrWhiteSpace(json)) return json;
        try
        {
            var node = JsonNode.Parse(json);
            if (node is null) return json;
            ApplyNode(node, entityCode, userId, dutyOrPostCodes);
            return node.ToJsonString();
        }
        catch
        {
            return json;
        }
    }

    void ApplyNode(JsonNode node, string entityCode, Guid? userId, IEnumerable<string> codes)
    {
        if (node is JsonArray arr)
        {
            foreach (var item in arr)
                if (item != null) ApplyNode(item, entityCode, userId, codes);
            return;
        }
        if (node is not JsonObject obj) return;
        foreach (var prop in obj.ToList())
        {
            var rule = Resolve(entityCode, prop.Key, userId, codes);
            if (rule == null) continue;
            obj[prop.Key] = MaskValue(prop.Value?.ToString(), rule);
        }
    }

    public OaFieldSecurityRuleEntity? Resolve(string entityCode, string fieldName, Guid? userId, IEnumerable<string> codes)
    {
        var codeSet = codes.Where(c => !string.IsNullOrWhiteSpace(c)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidates = GetActive()
            .Where(r => string.Equals(r.EntityCode, entityCode, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(r.FieldName, fieldName, StringComparison.OrdinalIgnoreCase))
            .Where(r =>
                (r.TargetKind == "User" && userId != null && r.TargetId == userId) ||
                ((r.TargetKind == "Duty" || r.TargetKind == "PostType") &&
                 ((!string.IsNullOrWhiteSpace(r.TargetCode) && codeSet.Contains(r.TargetCode)) ||
                  (r.TargetId != null && codeSet.Contains(r.TargetId.Value.ToString("D"))))))
            .ToList();
        if (candidates.Count == 0) return null;
        return candidates.OrderByDescending(Severity).First();
    }

    static int Severity(OaFieldSecurityRuleEntity r) => r.ReadStrategy switch
    {
        "None" => 0,
        "PartialMask" => 1,
        "Hash" => 2,
        "FullMask" => 3,
        "Redact" => 4,
        "Hidden" => 5,
        _ => 0
    };

    static JsonNode? MaskValue(string? raw, OaFieldSecurityRuleEntity rule)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        return rule.ReadStrategy switch
        {
            "None" => raw,
            "Hidden" => null,
            "FullMask" => new string('*', Math.Min(raw.Length, 32)),
            "PartialMask" => Partial(raw, rule.PartialKeepLeft, rule.PartialKeepRight),
            "Hash" => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)))[..16].ToLowerInvariant(),
            "Redact" => rule.RedactText ?? "***",
            _ => raw
        };
    }

    static string Partial(string raw, int left, int right)
    {
        left = Math.Clamp(left, 0, 32);
        right = Math.Clamp(right, 0, 32);
        if (left + right >= raw.Length) return new string('*', raw.Length);
        return raw[..left] + new string('*', raw.Length - left - right) + raw[^right..];
    }

    List<OaFieldSecurityRuleEntity> GetActive()
    {
        lock (CacheLock)
        {
            if (_cache != null && DateTime.UtcNow - _cacheAt < TimeSpan.FromSeconds(60))
                return _cache;
        }
        var list = repo.Repo.GetList(x => x.Status == "Active").ToList();
        lock (CacheLock)
        {
            _cache = list;
            _cacheAt = DateTime.UtcNow;
        }
        return list;
    }

    void Invalidate()
    {
        lock (CacheLock)
        {
            _cache = null;
        }
    }

    OaFieldSecurityRuleEntity? FindDup(OaFieldSecurityRuleEntity input, Guid? except = null) =>
        repo.Repo.GetList(x =>
                x.EntityCode == input.EntityCode &&
                x.FieldName == input.FieldName &&
                x.TargetKind == input.TargetKind)
            .FirstOrDefault(x =>
                (except == null || x.Id != except) &&
                x.TargetId == input.TargetId &&
                string.Equals(x.TargetCode, input.TargetCode, StringComparison.OrdinalIgnoreCase));

    static void Validate(OaFieldSecurityRuleEntity input)
    {
        if (!OaFieldEntityCatalog.IsKnown(input.EntityCode, input.FieldName))
            throw new InvalidOperationException("实体或字段未登记");
        if (input.ReadStrategy is "None" && input.Writable)
            throw new InvalidOperationException("明文且可改无限制");
        if (input.ReadStrategy is "PartialMask" && input.PartialKeepLeft == 0 && input.PartialKeepRight == 0)
            throw new InvalidOperationException("部分脱敏保留位数无效");
        if (input.ReadStrategy is "Redact" && string.IsNullOrWhiteSpace(input.RedactText))
            throw new InvalidOperationException("固定文本必填");
    }
}
