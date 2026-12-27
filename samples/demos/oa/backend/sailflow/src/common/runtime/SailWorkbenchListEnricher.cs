using System.Collections;
using System.Reflection;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.HostOrg;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 办理台列表展示富化：补姓名（缺省时）与 HR 部门名。组织主数据走主库 Position。
/// </summary>
public static class SailWorkbenchListEnricher
{
    public static int MasterDbPosition { get; set; } = MooSqlSetup.DefaultPosition;

    public static List<Dictionary<string, object?>> EnrichEntities(IEnumerable entities, SailClient? sail = null)
    {
        var rows = new List<Dictionary<string, object?>>();
        foreach (var entity in entities)
        {
            if (entity == null) continue;
            rows.Add(ToDict(entity));
        }
        if (rows.Count == 0) return rows;

        if (sail != null)
            FillFromProcessInstances(rows, sail);

        var accounts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(GetStr(row, "CreatedUserId"))
                && !string.IsNullOrWhiteSpace(GetStr(row, "StartUserId")))
                row["CreatedUserId"] = GetStr(row, "StartUserId");
            Collect(row, accounts, "SignId", "EndedUserId", "CreatedUserId", "ToUserId", "FromUserId", "StartUserId", "CreatorId");
        }

        Dictionary<string, string> names;
        Dictionary<string, string> depts;
        try
        {
            var kit = DBCash.useSQL(MasterDbPosition);
            names = HostOrgSql.LoadActiveAccounts(kit);
            depts = HostOrgSql.LookupHrOrgNamesByAccounts(kit, accounts.ToList());
        }
        catch
        {
            names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            depts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var row in rows)
        {
            ApplyPerson(row, "SignId", "SignName", "SignDisplayName", "SignDeptName", names, depts);
            ApplyPerson(row, "CreatedUserId", "CreatedUserName", "StarterDisplayName", "StarterDeptName", names, depts);
            ApplyPerson(row, "EndedUserId", "EndedUserName", "EndedDisplayName", "EndedDeptName", names, depts);
            ApplyPerson(row, "ToUserId", "ToUserName", "ToDisplayName", "ToDeptName", names, depts);
            ApplyPerson(row, "FromUserId", "FromUserName", "FromDisplayName", "FromDeptName", names, depts);
            ApplyPerson(row, "StartUserId", "StartUserName", "StartDisplayName", "StartDeptName", names, depts);
            ApplyPerson(row, "CreatorId", "CreatorName", "CreatorDisplayName", "CreatorDeptName", names, depts);
            if (string.IsNullOrWhiteSpace(GetStr(row, "StarterDisplayName"))
                && !string.IsNullOrWhiteSpace(GetStr(row, "StartDisplayName")))
                row["StarterDisplayName"] = GetStr(row, "StartDisplayName");

            if (TryGetInt(row, "ProcessState", out var st))
            {
                row["ProcessStateLabel"] = ProcessStateLabel(st);
                row["ProcessStateTag"] = ProcessStateTag(st);
            }

            if (string.IsNullOrWhiteSpace(GetStr(row, "StartUnitName")))
            {
                var dept = GetStr(row, "StarterDeptName");
                if (!string.IsNullOrWhiteSpace(dept))
                    row["StartUnitName"] = dept;
            }
        }

        return rows;
    }

    /// <summary>按流程实例补发起人、发起单位、发起/最近办理时间与分类。</summary>
    static void FillFromProcessInstances(List<Dictionary<string, object?>> rows, SailClient sail)
    {
        var piIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var piId = GetStr(row, "ProcessInstanceId");
            if (!string.IsNullOrWhiteSpace(piId))
                piIds.Add(piId!);
        }
        if (piIds.Count == 0) return;

        try
        {
            var kit = sail.UseRunSQL();
            var piRepo = kit.useRepo<ProcessInstanceEntity, string>();
            var piMap = new Dictionary<string, ProcessInstanceEntity>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in piIds)
            {
                var pi = piRepo.GetById(id);
                if (pi != null) piMap[id] = pi;
            }

            var processMap = LoadProcessMap(kit);
            var categoryMap = LoadCategoryMap(kit);
            var lastTrackAt = LoadLastTrackAt(kit, piIds);

            foreach (var row in rows)
            {
                var piId = GetStr(row, "ProcessInstanceId");
                ProcessInstanceEntity? pi = null;
                if (!string.IsNullOrWhiteSpace(piId))
                    piMap.TryGetValue(piId!, out pi);

                if (pi != null)
                {
                    if (string.IsNullOrWhiteSpace(GetStr(row, "CreatedUserId"))
                        && !string.IsNullOrWhiteSpace(pi.CreatedUserId))
                        row["CreatedUserId"] = pi.CreatedUserId;
                    if (string.IsNullOrWhiteSpace(GetStr(row, "CreatedUserName"))
                        && !string.IsNullOrWhiteSpace(pi.CreatedUserName))
                        row["CreatedUserName"] = pi.CreatedUserName;
                    if (!string.IsNullOrWhiteSpace(pi.StartUnitName))
                        row["StartUnitName"] = pi.StartUnitName;
                    if (pi.CreatedDateTime != null)
                        row["ProcessStartedAt"] = pi.CreatedDateTime;
                    var lastAt = LatestTime(
                        pi.UpdatedDateTime,
                        GetTime(row, "ActiveAt"),
                        GetTime(row, "SendAt"),
                        GetTime(row, "CompletedAt"),
                        !string.IsNullOrWhiteSpace(piId) && lastTrackAt.TryGetValue(piId!, out var trackAt)
                            ? trackAt
                            : null);
                    if (lastAt != null)
                        row["LastHandledAt"] = lastAt;
                    if (string.IsNullOrWhiteSpace(GetStr(row, "ProcessId"))
                        && !string.IsNullOrWhiteSpace(pi.ProcessId))
                        row["ProcessId"] = pi.ProcessId;
                    if (string.IsNullOrWhiteSpace(GetStr(row, "Version"))
                        && !string.IsNullOrWhiteSpace(pi.Version))
                        row["Version"] = pi.Version;
                }

                if (!row.TryGetValue("LastHandledAt", out var lastHandled) || lastHandled == null)
                {
                    if (row.TryGetValue("SendAt", out var sendAt) && sendAt != null)
                        row["LastHandledAt"] = sendAt;
                }

                var processId = GetStr(row, "ProcessId") ?? pi?.ProcessId;
                var version = GetStr(row, "Version") ?? pi?.Version ?? "1";
                var process = FindProcess(processMap, processId, version);
                var code = process?.AppType?.Trim() ?? "";
                row["CategoryCode"] = code;
                if (!string.IsNullOrWhiteSpace(code) && categoryMap.TryGetValue(code, out var catName))
                    row["CategoryName"] = catName;
                else
                    row["CategoryName"] = string.IsNullOrWhiteSpace(code) ? "未分类" : code;
            }
        }
        catch
        {
            /* 富化失败不阻断列表 */
        }
    }

    static Dictionary<string, ProcessEntity> LoadProcessMap(SQLBuilder kit)
    {
        var map = new Dictionary<string, ProcessEntity>(StringComparer.OrdinalIgnoreCase);
        var clip = kit.useClip();
        clip.from<ProcessEntity>(out var p);
        foreach (var entity in clip.select(p).queryList())
        {
            if (entity == null || string.IsNullOrWhiteSpace(entity.ProcessId)) continue;
            var ver = string.IsNullOrWhiteSpace(entity.Version) ? "1" : entity.Version.Trim();
            map[$"{entity.ProcessId.Trim()}|{ver}"] = entity;
            var anyKey = $"{entity.ProcessId.Trim()}|*";
            if (!map.ContainsKey(anyKey))
                map[anyKey] = entity;
        }
        return map;
    }

    static Dictionary<string, string> LoadCategoryMap(SQLBuilder kit)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var clip = kit.useClip();
            clip.from<SleveenAdmin.Sailflow.Entity.SailProcessCategoryEntity>(out var c);
            foreach (var cat in clip.select(c).queryList())
            {
                if (cat == null || string.IsNullOrWhiteSpace(cat.Code)) continue;
                if (cat.Deleted != 0) continue;
                map[cat.Code.Trim()] = string.IsNullOrWhiteSpace(cat.Name) ? cat.Code.Trim() : cat.Name.Trim();
            }
        }
        catch
        {
            /* 分类表缺失时列表仍可用 */
        }
        return map;
    }

    static ProcessEntity? FindProcess(
        Dictionary<string, ProcessEntity> map,
        string? processId,
        string? version)
    {
        if (string.IsNullOrWhiteSpace(processId)) return null;
        var id = processId.Trim();
        var ver = string.IsNullOrWhiteSpace(version) ? "1" : version.Trim();
        if (map.TryGetValue($"{id}|{ver}", out var hit)) return hit;
        return map.TryGetValue($"{id}|*", out var any) ? any : null;
    }

    static Dictionary<string, DateTime> LoadLastTrackAt(SQLBuilder kit, HashSet<string> piIds)
    {
        var map = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var clip = kit.useClip();
            clip.from<TrackEntity>(out var t);
            foreach (var track in clip.select(t).queryList() ?? [])
            {
                if (track == null || string.IsNullOrWhiteSpace(track.ProcessInstanceId) || track.CreatedDateTime == null)
                    continue;
                var piId = track.ProcessInstanceId.Trim();
                if (!piIds.Contains(piId)) continue;
                if (!map.TryGetValue(piId, out var prev) || track.CreatedDateTime.Value > prev)
                    map[piId] = track.CreatedDateTime.Value;
            }
        }
        catch
        {
            /* 轨迹缺失时列表仍可用 */
        }
        return map;
    }

    static DateTime? GetTime(Dictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return null;
        if (v is DateTime dt) return dt;
        return DateTime.TryParse(Convert.ToString(v), out var parsed) ? parsed : null;
    }

    static DateTime? LatestTime(params DateTime?[] values)
    {
        DateTime? max = null;
        foreach (var v in values)
        {
            if (v == null) continue;
            if (max == null || v.Value > max.Value) max = v;
        }
        return max;
    }

    static string? GetStr(Dictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return null;
        var s = Convert.ToString(v)?.Trim();
        return string.IsNullOrWhiteSpace(s) ? null : s;
    }

    static Dictionary<string, object?> ToDict(object entity)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in entity.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
            try
            {
                d[p.Name] = p.GetValue(entity);
            }
            catch
            {
                /* ignore */
            }
        }
        return d;
    }

    static void Collect(Dictionary<string, object?> row, HashSet<string> bag, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (!row.TryGetValue(k, out var v) || v == null) continue;
            var s = Convert.ToString(v)?.Trim();
            if (!string.IsNullOrWhiteSpace(s)) bag.Add(s!);
        }
    }

    static void ApplyPerson(
        Dictionary<string, object?> row,
        string idKey,
        string nameKey,
        string displayKey,
        string deptKey,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, string> depts)
    {
        if (!row.TryGetValue(idKey, out var idObj) || idObj == null) return;
        var id = Convert.ToString(idObj)?.Trim();
        if (string.IsNullOrWhiteSpace(id)) return;

        var existingName = row.TryGetValue(nameKey, out var nObj) ? Convert.ToString(nObj) : null;
        if (string.IsNullOrWhiteSpace(existingName) && names.TryGetValue(id!, out var resolved))
            row[nameKey] = resolved;
        row.TryGetValue(nameKey, out var displayObj);
        var display = Convert.ToString(displayObj);
        row[displayKey] = string.IsNullOrWhiteSpace(display) ? id : display;
        if (depts.TryGetValue(id!, out var dept))
            row[deptKey] = dept;
    }

    static bool TryGetInt(Dictionary<string, object?> row, string key, out int value)
    {
        value = 0;
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return false;
        try
        {
            value = Convert.ToInt32(v);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string ProcessStateLabel(int st) => st switch
    {
        0 => "未启动",
        1 => "就绪",
        2 => "运行中",
        4 => "已完成",
        5 => "已挂起",
        6 => "已取消",
        7 => "已作废",
        8 => "已终止",
        _ => $"状态 {st}"
    };

    public static string ProcessStateTag(int st) => st switch
    {
        2 => "warning",
        4 => "success",
        6 or 7 or 8 => "danger",
        5 => "info",
        _ => "info"
    };
}
