using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

        if (input.Mine && dueFilter != "all")
        {
            var filtered = FilterByDue(LoadAllReady(query, mine: true), dueFilter, DateTime.Now);
            var slice = filtered.Skip((page - 1) * size).Take(size).ToList();
            var filteredRows = SailWorkbenchListEnricher.EnrichEntities(slice, _sail);
            return Ok(PagedResult<Dictionary<string, object?>>.Create(filteredRows, page, size, filtered.Count));
        }

        query.PageIndex = page;
        query.PageSize = size;
        var (items, total) = input.Mine
            ? _query.QueryReadyTasksPaged(query)
            : _query.QueryReadyTasksMonitorPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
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
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var query = BuildDoneQuery(input);
        query.PageIndex = page;
        query.PageSize = size;

        var (items, total) = _query.QueryCompletedTasksPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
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
        var query = new ProcessInstanceQuery
        {
            BizChannel = string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim(),
            ProcessState = input.ProcessState,
            PageIndex = page,
            PageSize = size
        };
        if (input.Mine)
            query.CreatedUserId = SailAuthIdentity.RequireAccount(User);
        SailAuthIdentity.BindProcessInstanceMine(User, query);

        var (items, total) = _query.QueryProcessInstancesPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>抄送我的。</summary>
    [HttpPost("copyto/qlist")]
    public IActionResult CopytoQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var userId = SailAuthIdentity.RequireAccount(User);
        var (items, total) = _copyto.QueryMyPage(userId, page, size);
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
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    static string? DictStr(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var v) && v != null ? Convert.ToString(v) : null;

    TaskQuery BuildReadyQuery(SailWorkbenchQueryInput input)
    {
        var query = new TaskQuery
        {
            BizChannel = string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim()
        };
        if (input.Mine)
            query.UserId = SailAuthIdentity.RequireAccount(User);
        SailAuthIdentity.BindTaskQueryMine(User, query);
        return query;
    }

    TaskQuery BuildDoneQuery(SailWorkbenchQueryInput input)
    {
        var account = SailAuthIdentity.RequireAccount(User);
        var query = new TaskQuery
        {
            BizChannel = string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim(),
            UserId = account,
            EndedUserId = account
        };
        SailAuthIdentity.BindTaskQueryMine(User, query);
        return query;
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

    static List<TaskViewEntity> LoadAllPages(
        Func<int, int, (IList<TaskViewEntity> Items, int Total)> fetch,
        int pageSize = 200,
        int maxRows = 5000)
    {
        var all = new List<TaskViewEntity>();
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

    public int ResolvePage()
    {
        if (PageNum > 0) return PageNum;
        return Page <= 0 ? 1 : Page;
    }

    public int ResolvePageSize() => PageSize <= 0 ? 20 : PageSize;
}
