using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using mooSQL.data;
using sailflow.biz.query;
using sailflow.hosting;
using sailflow.data;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Models;
using SleveenAdmin.Sailflow.HostOrg;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>
/// Sail 办理台只读列表（待办/已办/流程实例/抄送）。无增删改。
/// </summary>
[Authorize]
[ApiController]
[ApiResult]
[Route("biz/sailworkbench")]
public class BizSailWorkbenchListController : ControllerBase
{
    private readonly WorkflowQueryService _query;
    private readonly SailCopytoService _copyto;
    private readonly SailCopytoReadService _copytoRead;
    private readonly SailInstanceOpsAccess _instanceOps;
    private readonly SailClient _sail;

    public BizSailWorkbenchListController(
        WorkflowQueryService query,
        SailClient sail,
        SailCopytoReadService copytoRead,
        SailInstanceOpsAccess instanceOps)
    {
        _query = query;
        _sail = sail;
        _copyto = new SailCopytoService(sail);
        _copytoRead = copytoRead;
        _instanceOps = instanceOps;
    }

    /// <summary>待办 Ready：mine=true 为我的待办；mine=false 为任务管理（全量，仅平台管理员）。</summary>
    [HttpPost("todo/qlist")]
    public IActionResult TodoQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        if (!input.Mine)
            _instanceOps.RequireOpsList(User);
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var dueFilter = NormalizeDueFilter(input.DueFilter);
        var query = BuildReadyQuery(input);

        if (NeedsTodoMemoryFilter(input, dueFilter))
        {
            var ready = LoadAllReady(query, mine: input.Mine);
            var enriched = SailWorkbenchListEnricher.EnrichEntities(ready, _sail);
            var filtered = FilterTodoRows(enriched, input, dueFilter, DateTime.Now);
            var slice = filtered.Skip((page - 1) * size).Take(size).ToList();
            return Ok(PagedResult<Dictionary<string, object?>>.Create(slice, page, size, filtered.Count));
        }

        query.PageIndex = page;
        query.PageSize = size;
        var (items, total) = input.Mine
            ? _query.QueryReadyTasksPaged(query)
            : _query.QueryReadyTasksMonitorPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>待办分类树：mine=true 为我的待办；mine=false 为任务管理全量（仅平台管理员）。</summary>
    [HttpPost("todo/tree")]
    public IActionResult TodoTree([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        if (!input.Mine)
            _instanceOps.RequireOpsList(User);
        var ready = LoadAllReady(BuildReadyQuery(input), mine: input.Mine);
        var rows = SailWorkbenchListEnricher.EnrichEntities(ready, _sail);
        return Ok(BuildCategoryTree(rows));
    }

    /// <summary>我的待办汇总：全部 / 即将超时 / 已超时 / 今日已办。</summary>
    [HttpPost("todo/summary")]
    public IActionResult TodoSummary([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        input.Mine = true;
        var ready = LoadAllReady(BuildReadyQuery(input), mine: true);
        var now = DateTime.Now;
        var soonUntil = now.AddHours(2);
        var kinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var soon = 0;
        var overdue = 0;
        foreach (var task in ready)
        {
            var kind = FirstNonEmpty(task.ProcessId, task.ProcessName, task.BizChannel);
            if (!string.IsNullOrWhiteSpace(kind))
                kinds.Add(kind);
            var due = NormalizeTime(task.DueAt);
            if (due == null) continue;
            if (due.Value < now) overdue++;
            else if (due.Value <= soonUntil) soon++;
        }

        var done = LoadAllCompleted(BuildDoneQuery(input));
        var today = now.Date;
        var doneToday = 0;
        double hoursSum = 0;
        var hoursCount = 0;
        foreach (var task in done)
        {
            var completed = NormalizeTime(task.CompletedAt);
            if (completed == null || completed.Value.Date != today)
                continue;
            doneToday++;
            var start = NormalizeTime(task.ActiveAt ?? task.CreatedDateTime);
            if (start == null) continue;
            var hours = (completed.Value - start.Value).TotalHours;
            if (hours < 0) continue;
            hoursSum += hours;
            hoursCount++;
        }

        return Ok(new
        {
            total = ready.Count,
            soon,
            overdue,
            doneToday,
            processKinds = kinds.Count,
            avgDoneHours = hoursCount > 0 ? Math.Round(hoursSum / hoursCount, 1) : (double?)null
        });
    }

    /// <summary>我的已办。</summary>
    [HttpPost("done/qlist")]
    public IActionResult DoneQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        input.Mine = true;
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();

        if (NeedsDoneMemoryFilter(input))
        {
            var filtered = FilterDoneRows(LoadDoneRows(input), input, DateTime.Now);
            var slice = filtered.Skip((page - 1) * size).Take(size).ToList();
            return Ok(PagedResult<Dictionary<string, object?>>.Create(slice, page, size, filtered.Count));
        }

        var query = BuildDoneQuery(input, applyKeywordToEngine: true);
        query.PageIndex = page;
        query.PageSize = size;
        var (items, total) = _query.QueryCompletedTasksPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>我的已办分类树：分类 + 流程，仅含当前有已办的节点。</summary>
    [HttpPost("done/tree")]
    public IActionResult DoneTree([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        input.Mine = true;
        var scope = CloneDoneScope(input);
        scope.DoneFilter = "all";
        var rows = FilterDoneRows(LoadDoneRows(scope), scope, DateTime.Now, applyStatusFilter: false);
        return Ok(BuildCategoryTree(rows));
    }

    /// <summary>我的已办汇总：全部 / 本月完成 / 处理中 / 已逾期。</summary>
    [HttpPost("done/summary")]
    public IActionResult DoneSummary([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        input.Mine = true;
        var now = DateTime.Now;
        var scope = CloneDoneScope(input);
        var rows = FilterDoneRows(LoadDoneRows(scope), scope, now, applyStatusFilter: false);
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var monthDone = 0;
        var processing = 0;
        var overdue = 0;
        var completed = 0;
        foreach (var row in rows)
        {
            if (IsDoneThisMonth(row, monthStart, monthEnd)) monthDone++;
            if (IsDoneProcessing(row)) processing++;
            if (IsDoneCompleted(row)) completed++;
            if (IsDoneOverdue(row)) overdue++;
        }

        return Ok(new
        {
            total = rows.Count,
            monthDone,
            processing,
            overdue,
            completed
        });
    }

    /// <summary>流程实例：mine=true 为我的流程；mine=false 为实例管理（仅平台管理员）。</summary>
    [HttpPost("process/qlist")]
    public IActionResult ProcessQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        if (!input.Mine)
            _instanceOps.RequireOpsList(User);
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();

        if (NeedsProcessMemoryFilter(input))
        {
            var filtered = FilterProcessRows(LoadProcessRows(input), input);
            var slice = filtered.Skip((page - 1) * size).Take(size).ToList();
            return Ok(PagedResult<Dictionary<string, object?>>.Create(slice, page, size, filtered.Count));
        }

        var query = BuildProcessQuery(input, applyKeywordToEngine: true);
        query.PageIndex = page;
        query.PageSize = size;
        var (items, total) = _query.QueryProcessInstancesPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>流程分类树：mine=true 为我的流程；mine=false 为实例管理全量（仅平台管理员）。</summary>
    [HttpPost("process/tree")]
    public IActionResult ProcessTree([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        if (!input.Mine)
            _instanceOps.RequireOpsList(User);
        var rows = FilterProcessRows(LoadProcessRows(input), new SailWorkbenchQueryInput
        {
            Mine = input.Mine,
            ProcessState = input.ProcessState
        });
        return Ok(BuildCategoryTree(rows));
    }

    /// <summary>抄送我的。</summary>
    [HttpPost("copyto/qlist")]
    public IActionResult CopytoQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var userId = SailAuthIdentity.RequireAccount(User);

        if (NeedsCopytoMemoryFilter(input))
        {
            var filtered = FilterCopytoRows(LoadCopytoRows(userId), input);
            var slice = filtered.Skip((page - 1) * size).Take(size).ToList();
            return Ok(PagedResult<Dictionary<string, object?>>.Create(slice, page, size, filtered.Count));
        }

        var (items, total) = _copyto.QueryMyPage(userId, page, size);
        var rows = EnrichCopytoRows(items, userId);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>抄送我的分类树：分类 + 流程，仅含当前有抄送的节点。</summary>
    [HttpPost("copyto/tree")]
    public IActionResult CopytoTree([FromBody] SailWorkbenchQueryInput? input)
    {
        var userId = SailAuthIdentity.RequireAccount(User);
        return Ok(BuildCategoryTree(LoadCopytoRows(userId)));
    }

    static string? DictStr(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var v) && v != null ? Convert.ToString(v) : null;

    TaskQuery BuildReadyQuery(SailWorkbenchQueryInput input)
    {
        var dueFilter = NormalizeDueFilter(input.DueFilter);
        var memory = NeedsTodoMemoryFilter(input, dueFilter);
        var query = new TaskQuery
        {
            BizChannel = memory || string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim(),
            ProcessId = string.IsNullOrWhiteSpace(input.ProcessId) ? null : input.ProcessId.Trim()
        };
        if (input.Mine)
            query.UserId = SailAuthIdentity.RequireAccount(User);
        SailAuthIdentity.BindTaskQueryMine(User, query);
        return query;
    }

    static bool NeedsTodoMemoryFilter(SailWorkbenchQueryInput input, string dueFilter)
    {
        if (dueFilter != "all") return true;
        if (!string.IsNullOrWhiteSpace(input.Keyword)) return true;
        if (input.CategoryCode != null && string.IsNullOrWhiteSpace(input.ProcessId))
            return true;
        return false;
    }

    static List<Dictionary<string, object?>> FilterTodoRows(
        List<Dictionary<string, object?>> rows,
        SailWorkbenchQueryInput input,
        string dueFilter,
        DateTime now)
    {
        var keyword = (input.Keyword ?? "").Trim();
        var category = (input.CategoryCode ?? "").Trim();
        var processId = (input.ProcessId ?? "").Trim();
        var soonUntil = now.AddHours(2);

        return rows.Where(row =>
        {
            if (!string.IsNullOrWhiteSpace(processId))
            {
                var pid = DictStr(row, "ProcessId") ?? "";
                if (!string.Equals(pid, processId, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            else if (!string.IsNullOrWhiteSpace(category) || input.CategoryCode == "")
            {
                var code = DictStr(row, "CategoryCode") ?? "";
                if (!string.Equals(code, category, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            if (!string.IsNullOrWhiteSpace(keyword) && !MatchTodoKeyword(row, keyword))
                return false;

            if (dueFilter == "all") return true;
            var due = DictTime(row, "DueAt") ?? DictTime(row, "dueAt");
            if (due == null) return false;
            return dueFilter == "soon"
                ? due.Value >= now && due.Value <= soonUntil
                : due.Value < now;
        }).ToList();
    }

    static bool MatchTodoKeyword(Dictionary<string, object?> row, string keyword)
    {
        foreach (var key in new[]
        {
            "Title", "title", "ProcessName", "processName", "BizChannel", "bizChannel",
            "ActivityName", "activityName", "StarterDisplayName", "starterDisplayName",
            "CreatedUserName", "createdUserName", "StartUnitName", "startUnitName"
        })
        {
            var value = DictStr(row, key);
            if (!string.IsNullOrWhiteSpace(value) &&
                value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    Dictionary<string, int> LoadCategoryOrder()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var clip = _sail.UseRunSQL().useClip();
            clip.from<SleveenAdmin.Sailflow.Entity.SailProcessCategoryEntity>(out var c);
            foreach (var cat in clip.select(c).queryList())
            {
                if (cat == null || string.IsNullOrWhiteSpace(cat.Code) || cat.Deleted != 0) continue;
                map[cat.Code.Trim()] = cat.SortOrder;
            }
        }
        catch
        {
            /* ignore */
        }
        return map;
    }

    object BuildCategoryTree(List<Dictionary<string, object?>> rows)
    {
        var cats = LoadCategoryOrder();
        var groups = new Dictionary<string, TodoTreeCategory>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var code = DictStr(row, "CategoryCode") ?? "";
            var name = DictStr(row, "CategoryName") ?? (string.IsNullOrWhiteSpace(code) ? "未分类" : code);
            if (!groups.TryGetValue(code, out var cat))
            {
                cat = new TodoTreeCategory
                {
                    Code = code,
                    Name = name,
                    SortOrder = cats.TryGetValue(code, out var order) ? order : int.MaxValue
                };
                groups[code] = cat;
            }

            cat.Count++;
            var processId = DictStr(row, "ProcessId") ?? "";
            var processName = DictStr(row, "ProcessName") ?? processId;
            if (string.IsNullOrWhiteSpace(processId))
                processId = processName;
            var proc = cat.Processes.Find(p =>
                string.Equals(p.ProcessId, processId, StringComparison.OrdinalIgnoreCase));
            if (proc == null)
            {
                proc = new TodoTreeProcess { ProcessId = processId, ProcessName = processName };
                cat.Processes.Add(proc);
            }
            proc.Count++;
        }

        var categories = groups.Values
            .OrderBy(c => string.IsNullOrWhiteSpace(c.Code) ? 1 : 0)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .Select(c =>
            {
                c.Processes = c.Processes
                    .OrderBy(p => p.ProcessName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                return c;
            })
            .ToList();

        return new { total = rows.Count, categories };
    }

    static bool MatchCategoryFilter(Dictionary<string, object?> row, SailWorkbenchQueryInput input)
    {
        var category = (input.CategoryCode ?? "").Trim();
        var processId = (input.ProcessId ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(processId))
        {
            var pid = DictStr(row, "ProcessId") ?? "";
            return string.Equals(pid, processId, StringComparison.OrdinalIgnoreCase);
        }
        if (!string.IsNullOrWhiteSpace(category) || input.CategoryCode == "")
        {
            var code = DictStr(row, "CategoryCode") ?? "";
            return string.Equals(code, category, StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    TaskQuery BuildDoneQuery(SailWorkbenchQueryInput input, bool applyKeywordToEngine = true)
    {
        var account = SailAuthIdentity.RequireAccount(User);
        var query = new TaskQuery
        {
            BizChannel = applyKeywordToEngine && !string.IsNullOrWhiteSpace(input.Keyword)
                ? input.Keyword.Trim()
                : null,
            ProcessId = string.IsNullOrWhiteSpace(input.ProcessId) ? null : input.ProcessId.Trim(),
            UserId = account,
            EndedUserId = account
        };
        SailAuthIdentity.BindTaskQueryMine(User, query);
        return query;
    }

    ProcessInstanceQuery BuildProcessQuery(SailWorkbenchQueryInput input, bool applyKeywordToEngine = true)
    {
        var query = new ProcessInstanceQuery
        {
            BizChannel = applyKeywordToEngine && !string.IsNullOrWhiteSpace(input.Keyword)
                ? input.Keyword.Trim()
                : null,
            ProcessId = string.IsNullOrWhiteSpace(input.ProcessId) ? null : input.ProcessId.Trim(),
            ProcessState = input.ProcessState
        };
        if (input.Mine)
            query.CreatedUserId = SailAuthIdentity.RequireAccount(User);
        SailAuthIdentity.BindProcessInstanceMine(User, query);
        return query;
    }

    List<Dictionary<string, object?>> LoadProcessRows(SailWorkbenchQueryInput input)
    {
        var items = LoadAllProcessInstances(BuildProcessQuery(input, applyKeywordToEngine: false));
        return SailWorkbenchListEnricher.EnrichEntities(items, _sail);
    }

    List<Dictionary<string, object?>> LoadCopytoRows(string userId)
    {
        var items = LoadAllCopyto(userId);
        return EnrichCopytoRows(items, userId);
    }

    List<Dictionary<string, object?>> EnrichCopytoRows(IList<sailflow.data.SailProcessCopytoEntity> items, string userId)
    {
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        var readMap = _copytoRead.MapReadTimes(items.Select(x => x.ProcessCopytoId), userId);
        foreach (var row in rows)
        {
            var cid = DictStr(row, "ProcessCopytoId") ?? DictStr(row, "processCopytoId");
            if (!string.IsNullOrWhiteSpace(cid) && readMap.TryGetValue(cid, out var rt))
            {
                row["ReadTime"] = rt;
                row["IsRead"] = true;
            }
            else
            {
                row["ReadTime"] = null;
                row["IsRead"] = false;
            }
        }
        return rows;
    }

    List<Dictionary<string, object?>> LoadDoneRows(SailWorkbenchQueryInput input)
    {
        var items = LoadAllCompleted(BuildDoneQuery(input, applyKeywordToEngine: false));
        return SailWorkbenchListEnricher.EnrichEntities(items, _sail);
    }

    static SailWorkbenchQueryInput CloneDoneScope(SailWorkbenchQueryInput input) => new()
    {
        Keyword = input.Keyword,
        Mine = true,
        ProcessName = input.ProcessName,
        CompletedFrom = input.CompletedFrom,
        CompletedTo = input.CompletedTo
    };

    static bool NeedsDoneMemoryFilter(SailWorkbenchQueryInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.Keyword)) return true;
        if (!string.IsNullOrWhiteSpace(input.ProcessName)) return true;
        if (input.CompletedFrom != null || input.CompletedTo != null) return true;
        if (input.CategoryCode != null && string.IsNullOrWhiteSpace(input.ProcessId))
            return true;
        var filter = NormalizeDoneFilter(input.DoneFilter);
        return filter != "all";
    }

    static bool NeedsProcessMemoryFilter(SailWorkbenchQueryInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.Keyword)) return true;
        if (input.CategoryCode != null && string.IsNullOrWhiteSpace(input.ProcessId))
            return true;
        return false;
    }

    static bool NeedsCopytoMemoryFilter(SailWorkbenchQueryInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.Keyword)) return true;
        if (!string.IsNullOrWhiteSpace(input.ProcessId)) return true;
        if (input.CategoryCode != null) return true;
        return false;
    }

    static List<Dictionary<string, object?>> FilterDoneRows(
        List<Dictionary<string, object?>> rows,
        SailWorkbenchQueryInput input,
        DateTime now,
        bool applyStatusFilter = true)
    {
        var keyword = (input.Keyword ?? "").Trim();
        var processName = (input.ProcessName ?? "").Trim();
        var from = NormalizeTime(input.CompletedFrom);
        var to = NormalizeTime(input.CompletedTo);
        if (to != null && to.Value.TimeOfDay == TimeSpan.Zero)
            to = to.Value.Date.AddDays(1).AddTicks(-1);
        var filter = applyStatusFilter ? NormalizeDoneFilter(input.DoneFilter) : "all";
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        return rows.Where(row =>
        {
            if (!MatchCategoryFilter(row, input))
                return false;
            if (!string.IsNullOrWhiteSpace(keyword) && !MatchDoneKeyword(row, keyword))
                return false;
            if (!string.IsNullOrWhiteSpace(processName))
            {
                var name = DictStr(row, "ProcessName") ?? DictStr(row, "processName") ?? "";
                if (name.IndexOf(processName, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }
            var completedAt = DictTime(row, "CompletedAt") ?? DictTime(row, "completedAt");
            if (from != null && (completedAt == null || completedAt < from))
                return false;
            if (to != null && (completedAt == null || completedAt > to))
                return false;
            return filter switch
            {
                "completed" => IsDoneCompleted(row),
                "processing" => IsDoneProcessing(row),
                "overdue" => IsDoneOverdue(row),
                "month" => IsDoneThisMonth(row, monthStart, monthEnd),
                _ => true
            };
        }).ToList();
    }

    static List<Dictionary<string, object?>> FilterProcessRows(
        List<Dictionary<string, object?>> rows,
        SailWorkbenchQueryInput input)
    {
        var keyword = (input.Keyword ?? "").Trim();
        return rows.Where(row =>
        {
            if (!MatchCategoryFilter(row, input))
                return false;
            if (input.ProcessState != null)
            {
                var st = DictInt(row, "ProcessState") ?? DictInt(row, "processState");
                if (st != input.ProcessState)
                    return false;
            }
            if (!string.IsNullOrWhiteSpace(keyword) && !MatchProcessKeyword(row, keyword))
                return false;
            return true;
        }).ToList();
    }

    static List<Dictionary<string, object?>> FilterCopytoRows(
        List<Dictionary<string, object?>> rows,
        SailWorkbenchQueryInput input)
    {
        var keyword = (input.Keyword ?? "").Trim();
        return rows.Where(row =>
        {
            if (!MatchCategoryFilter(row, input))
                return false;
            if (!string.IsNullOrWhiteSpace(keyword) && !MatchCopytoKeyword(row, keyword))
                return false;
            return true;
        }).ToList();
    }

    static bool MatchProcessKeyword(Dictionary<string, object?> row, string keyword)
    {
        foreach (var key in new[]
        {
            "Title", "title", "ProcessName", "processName", "BizChannel", "bizChannel",
            "BizPK", "bizPK", "BizCode", "bizCode", "CreatedUserName", "createdUserName",
            "StarterDisplayName", "starterDisplayName", "StartUnitName", "startUnitName"
        })
        {
            var value = DictStr(row, key);
            if (!string.IsNullOrWhiteSpace(value) &&
                value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    static bool MatchCopytoKeyword(Dictionary<string, object?> row, string keyword)
    {
        foreach (var key in new[]
        {
            "Title", "title", "ProcessName", "processName", "TaskName", "taskName",
            "BizPK", "bizPK", "CreatorName", "creatorName", "Reason", "reason",
            "StarterDisplayName", "starterDisplayName", "StartUnitName", "startUnitName"
        })
        {
            var value = DictStr(row, key);
            if (!string.IsNullOrWhiteSpace(value) &&
                value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    static bool MatchDoneKeyword(Dictionary<string, object?> row, string keyword)
    {
        foreach (var key in new[]
        {
            "Title", "title", "ProcessName", "processName", "BizChannel", "bizChannel",
            "BizPK", "bizPK", "BizCode", "bizCode", "ActivityName", "activityName",
            "EndText", "endText", "CreatedUserName", "createdUserName",
            "StarterDisplayName", "starterDisplayName", "StarterDeptName", "starterDeptName"
        })
        {
            var value = DictStr(row, key);
            if (!string.IsNullOrWhiteSpace(value) &&
                value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    static bool IsDoneCompleted(Dictionary<string, object?> row)
    {
        var st = DictInt(row, "ProcessState") ?? DictInt(row, "processState");
        return st is 4 or 6 or 7 or 8;
    }

    static bool IsDoneProcessing(Dictionary<string, object?> row)
    {
        var st = DictInt(row, "ProcessState") ?? DictInt(row, "processState");
        return st is 2 or 5 || (st != null && !IsDoneCompleted(row) && st != 0);
    }

    static bool IsDoneOverdue(Dictionary<string, object?> row)
    {
        var due = DictTime(row, "DueAt") ?? DictTime(row, "dueAt");
        var completed = DictTime(row, "CompletedAt") ?? DictTime(row, "completedAt");
        return due != null && completed != null && completed > due;
    }

    static bool IsDoneThisMonth(Dictionary<string, object?> row, DateTime monthStart, DateTime monthEnd)
    {
        var completed = DictTime(row, "CompletedAt") ?? DictTime(row, "completedAt");
        return completed != null && completed >= monthStart && completed < monthEnd;
    }

    static string NormalizeDoneFilter(string? doneFilter)
    {
        var v = (doneFilter ?? "").Trim().ToLowerInvariant();
        return v is "completed" or "processing" or "overdue" or "month" ? v : "all";
    }

    static int? DictInt(Dictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return null;
        try { return Convert.ToInt32(v); }
        catch { return null; }
    }

    static DateTime? DictTime(Dictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return null;
        if (v is DateTime dt) return NormalizeTime(dt);
        if (DateTime.TryParse(Convert.ToString(v), out var parsed))
            return NormalizeTime(parsed);
        return null;
    }

    List<TaskViewEntity> LoadAllReady(TaskQuery template, bool mine)
    {
        return LoadAllPages((page, size) =>
        {
            var query = CloneTaskQuery(template, page, size);
            return mine
                ? _query.QueryReadyTasksPaged(query)
                : _query.QueryReadyTasksMonitorPaged(query);
        });
    }

    List<TaskViewEntity> LoadAllCompleted(TaskQuery template)
    {
        return LoadAllPages((page, size) =>
        {
            var query = CloneTaskQuery(template, page, size);
            return _query.QueryCompletedTasksPaged(query);
        });
    }

    List<sailflow.data.ProcessInstanceEntity> LoadAllProcessInstances(ProcessInstanceQuery template)
    {
        return LoadAllPages((page, size) =>
        {
            var query = CloneProcessQuery(template, page, size);
            return _query.QueryProcessInstancesPaged(query);
        });
    }

    List<sailflow.data.SailProcessCopytoEntity> LoadAllCopyto(string userId)
    {
        return LoadAllPages((page, size) => _copyto.QueryMyPage(userId, page, size));
    }

    static List<T> LoadAllPages<T>(
        Func<int, int, (IList<T> Items, int Total)> fetch,
        int pageSize = 200,
        int maxRows = 5000)
    {
        var all = new List<T>();
        var page = 1;
        while (all.Count < maxRows)
        {
            var (items, total) = fetch(page, pageSize);
            if (items == null || items.Count == 0)
                break;
            all.AddRange(items);
            if (all.Count >= total || items.Count < pageSize)
                break;
            page++;
        }
        return all;
    }

    static TaskQuery CloneTaskQuery(TaskQuery src, int page, int size) => new()
    {
        BizChannel = src.BizChannel,
        BizPK = src.BizPK,
        ProcessId = src.ProcessId,
        Version = src.Version,
        UserId = src.UserId,
        UserName = src.UserName,
        EndedUserId = src.EndedUserId,
        EndedUserName = src.EndedUserName,
        PageIndex = page,
        PageSize = size
    };

    static ProcessInstanceQuery CloneProcessQuery(ProcessInstanceQuery src, int page, int size) => new()
    {
        ProcessId = src.ProcessId,
        BizPK = src.BizPK,
        BizChannel = src.BizChannel,
        CreatedUserId = src.CreatedUserId,
        ProcessState = src.ProcessState,
        PageIndex = page,
        PageSize = size
    };

    static List<TaskViewEntity> FilterByDue(List<TaskViewEntity> items, string dueFilter, DateTime now)
    {
        var soonUntil = now.AddHours(2);
        return dueFilter switch
        {
            "soon" => items.Where(t =>
            {
                var due = NormalizeTime(t.DueAt);
                return due != null && due.Value >= now && due.Value <= soonUntil;
            }).ToList(),
            "overdue" => items.Where(t =>
            {
                var due = NormalizeTime(t.DueAt);
                return due != null && due.Value < now;
            }).ToList(),
            _ => items
        };
    }

    static string NormalizeDueFilter(string? dueFilter)
    {
        var v = (dueFilter ?? "").Trim().ToLowerInvariant();
        return v is "soon" or "overdue" ? v : "all";
    }

    static DateTime? NormalizeTime(DateTime? value)
    {
        if (value == null) return null;
        return value.Value.Kind == DateTimeKind.Utc ? value.Value.ToLocalTime() : value.Value;
    }

    static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v))
                return v.Trim();
        }
        return null;
    }
}

/// <summary>办理台列表查询（Biz 分页 + Sail 过滤）。不继承 sealed BizQueryInput。</summary>
public sealed class SailWorkbenchQueryInput
{
    public int Page { get; set; } = 1;
    public int PageNum { get; set; }
    public int PageSize { get; set; } = 20;
    public string? Keyword { get; set; }

    /// <summary>true=当前登录人视角；false=管理端全量（待办/流程实例）。</summary>
    public bool Mine { get; set; }

    /// <summary>流程实例状态过滤（可选）。</summary>
    public short? ProcessState { get; set; }

    /// <summary>待办时限：all / soon（2 小时内到期）/ overdue（已超时）。</summary>
    public string? DueFilter { get; set; }

    /// <summary>已办状态：all / completed / processing / overdue / month。</summary>
    public string? DoneFilter { get; set; }

    /// <summary>已办流程名称（模糊）。</summary>
    public string? ProcessName { get; set; }

    /// <summary>已办完成时间起。</summary>
    public DateTime? CompletedFrom { get; set; }

    /// <summary>已办完成时间止。</summary>
    public DateTime? CompletedTo { get; set; }

    /// <summary>流程分类 Code；空串表示未分类。</summary>
    public string? CategoryCode { get; set; }

    /// <summary>逻辑流程 Id。</summary>
    public string? ProcessId { get; set; }

    public int ResolvePage()
    {
        if (PageNum > 0) return PageNum;
        return Page <= 0 ? 1 : Page;
    }

    public int ResolvePageSize() => PageSize <= 0 ? 20 : PageSize;
}

sealed class TodoTreeCategory
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public int SortOrder { get; set; }
    public List<TodoTreeProcess> Processes { get; set; } = [];
}

sealed class TodoTreeProcess
{
    public string ProcessId { get; set; } = "";
    public string ProcessName { get; set; } = "";
    public int Count { get; set; }
}
