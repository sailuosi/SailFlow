using System.Security.Claims;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Biz.Crm;
using SleveenAdmin.Sailflow.Biz.Erp;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.Biz.PermRequest;
using SleveenAdmin.Sailflow.Biz.TimeOff;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>业务发起绑定：配置端 CRUD + 业务侧 List/Resolve/Start。</summary>
[Scoped]
public class SailStartBindService
{
    private readonly SailClient _sail;
    private readonly IWorkflowService _wf;
    private readonly SailProcessMetaService _meta;
    private readonly CrmSaDocStore _crmDocs;
    private readonly TimeOffService _timeOff;
    private readonly PermRequestService _permRequests;
    private readonly ErpDocStore _erpDocs;

    public SailStartBindService(
        SailClient sail,
        IWorkflowService wf,
        SailProcessMetaService meta,
        CrmSaDocStore crmDocs,
        TimeOffService timeOff,
        PermRequestService permRequests,
        ErpDocStore erpDocs)
    {
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));
        _wf = wf ?? throw new ArgumentNullException(nameof(wf));
        _meta = meta ?? throw new ArgumentNullException(nameof(meta));
        _crmDocs = crmDocs ?? throw new ArgumentNullException(nameof(crmDocs));
        _timeOff = timeOff ?? throw new ArgumentNullException(nameof(timeOff));
        _permRequests = permRequests ?? throw new ArgumentNullException(nameof(permRequests));
        _erpDocs = erpDocs ?? throw new ArgumentNullException(nameof(erpDocs));
    }

    #region 配置端 CRUD

    public List<SailStartBindEntity> List(string? bizKey = null, string? orgId = null, bool? enabledOnly = null)
    {
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailStartBindEntity>(out var e);
        if (!string.IsNullOrWhiteSpace(bizKey))
            clip.where(() => e.BizKey, bizKey.Trim());
        if (orgId != null)
            clip.where(() => e.OrgId, orgId.Trim());
        if (enabledOnly == true)
            clip.where(() => e.Enabled, 1);
        clip.orderBy(() => e.SortNo);
        clip.orderBy(() => e.BizKey);
        return clip.select(e).queryList()?.ToList() ?? new List<SailStartBindEntity>();
    }

    public SailStartBindEntity? Get(Guid id)
    {
        return _sail.UseRunSQL().useRepo<SailStartBindEntity>().GetById(id);
    }

    public SailStartBindEntity Save(SailStartBindEntity body)
    {
        if (body == null) throw new ArgumentNullException(nameof(body));

        var bizKey = (body.BizKey ?? "").Trim();
        var processKey = (body.ProcessKey ?? "").Trim();
        if (string.IsNullOrWhiteSpace(bizKey))
            throw new InvalidOperationException("BizKey 必填");
        if (string.IsNullOrWhiteSpace(processKey))
            throw new InvalidOperationException("ProcessKey 必填");

        body.BizKey = bizKey;
        body.ProcessKey = processKey;
        body.OrgId = (body.OrgId ?? "").Trim();
        body.MatchQuery = NormalizeQuery(body.MatchQuery);
        body.Alias = (body.Alias ?? "").Trim();
        body.DefaultStartParams = NormalizeQuery(body.DefaultStartParams);
        body.Tip = (body.Tip ?? "").Trim();
        body.Description = body.Description ?? "";
        body.Remark = (body.Remark ?? "").Trim();
        body.Enabled = body.Enabled == 0 ? 0 : 1;
        body.UpdatedAt = DateTime.Now;

        AssertUnique(body);

        var repo = _sail.UseRunSQL().useRepo<SailStartBindEntity>();
        if (body.Id == null || body.Id == Guid.Empty)
        {
            body.Id = SailId.New();
            repo.Insert(body);
            return body;
        }

        var existing = repo.GetById(body.Id.Value);
        if (existing == null)
            throw new InvalidOperationException("记录不存在");
        repo.Update(body);
        return body;
    }

    public int DeleteByIds(IEnumerable<Guid> ids)
    {
        var repo = _sail.UseRunSQL().useRepo<SailStartBindEntity>();
        var n = 0;
        foreach (var id in ids.Distinct())
        {
            if (id == Guid.Empty) continue;
            var row = repo.GetById(id);
            if (row == null) continue;
            repo.Delete(row);
            n++;
        }
        return n;
    }

    #endregion

    #region 业务侧 List / Resolve / Start

    /// <summary>启用边 → Org 精确/公共 → MatchQuery 子集 → SortNo；附带 ProcessCode 解析。</summary>
    public List<SailStartBindCandidate> ListForBiz(SailStartBindBizQuery query)
    {
        if (query == null || string.IsNullOrWhiteSpace(query.BizKey))
            throw new InvalidOperationException("BizKey 必填");

        var bizKey = query.BizKey.Trim();
        var ctx = SailStartBindMatch.NormalizeContext(query.ContextQuery, query.Context);
        SailProductSeed.EnsureBizStartBinds(_sail.UseRunSQL());
        var enabled = List(bizKey, orgId: null, enabledOnly: true);
        var byOrg = SailStartBindMatch.FilterByOrg(enabled, query.OrgId, e => e.OrgId);
        var matched = byOrg
            .Where(e => SailStartBindMatch.MatchQuerySubset(e.MatchQuery, ctx))
            .OrderBy(e => e.SortNo)
            .ThenBy(e => e.BizKey, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.ProcessKey, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return matched.Select(Enrich).ToList();
    }

    /// <summary>0 条 Error；1 条返回；多条仍返回第一条供「要唯一」场景，调用方可用 Count。</summary>
    public (SailStartBindCandidate Edge, int CandidateCount) Resolve(SailStartBindBizQuery query)
    {
        var list = ListForBiz(query);
        if (list.Count == 0)
            throw new InvalidOperationException("未配置可发起流程");

        SailStartBindCandidate? picked = null;
        if (query.BindId is { } bid && bid != Guid.Empty)
            picked = list.FirstOrDefault(x => x.Id == bid);
        else if (!string.IsNullOrWhiteSpace(query.ProcessKey))
        {
            var pk = query.ProcessKey.Trim();
            picked = list.FirstOrDefault(x =>
                string.Equals(x.ProcessKey, pk, StringComparison.OrdinalIgnoreCase));
        }
        else if (list.Count == 1)
            picked = list[0];
        else
            throw new InvalidOperationException("存在多条可发起流程，请指定 ProcessKey 或 BindId");

        if (picked == null)
            throw new InvalidOperationException("指定的绑定边不在当前可发起列表中");
        return (picked, list.Count);
    }

    /// <summary>
    /// 选边 → 合并 DefaultStartParams → StartProcess。
    /// 不校验 EffectiveSource；FormType=CUSTOM 时必须已有业务主键。
    /// </summary>
    public async Task<object> StartAsync(
        SailStartBindBizQuery query,
        ClaimsPrincipal user,
        CancellationToken ct = default)
    {
        if (query == null || string.IsNullOrWhiteSpace(query.BizKey))
            throw new InvalidOperationException("BizKey 必填");

        var (edge, _) = Resolve(query);
        if (!edge.Resolvable
            || string.IsNullOrWhiteSpace(edge.ProcessId)
            || string.IsNullOrWhiteSpace(edge.Version))
            throw new InvalidOperationException($"流程键「{edge.ProcessKey}」无法解析到启用定义");

        var bizPk = FirstNonEmpty(query.BizPk, query.AppInstanceCode);
        AssertCrmDealCanStart(query.BizKey, bizPk);
        AssertCrmReceiptCanStart(query.BizKey, bizPk);
        AssertTimeOffCanStart(query.BizKey, bizPk);
        AssertPermRequestCanStart(query.BizKey, bizPk);
        AssertErpCanStart(query.BizKey, bizPk);
        var meta = _meta.GetMeta(edge.ProcessId!, edge.Version!);
        var isCustom = meta != null
                       && (meta.FormType == 20
                           || !string.IsNullOrWhiteSpace(meta.FormCustomCreatePath));
        if (isCustom && string.IsNullOrWhiteSpace(bizPk))
            throw new InvalidOperationException(
                "业务表单（FormType=CUSTOM）须已有业务主键，禁止空发起");

        var conditions = SailStartBindMatch.MergeConditions(edge.DefaultStartParams, query.Conditions);
        var context = new FlowCommandContext
        {
            ProcessId = edge.ProcessId,
            Version = edge.Version,
            ProcessCode = edge.ProcessKey,
            BizChannel = query.BizKey.Trim(),
            BizType = query.BizKey.Trim(),
            BizPK = bizPk ?? "",
            BizCode = bizPk ?? "",
            Conditions = conditions,
            Hurry = query.Hurry,
            Tips = query.Tips ?? "",
            RowPara = query.RowPara ?? ""
        };
        SailAuthIdentity.BindContext(user, context);

        var unit = FirstNonEmpty(query.StartUnitId, query.OrgId);
        if (!string.IsNullOrWhiteSpace(unit))
        {
            context.StartUnitId = unit;
            context.CompanyId = unit;
        }
        if (!string.IsNullOrWhiteSpace(query.StartUnitCode))
            context.StartUnitCode = query.StartUnitCode.Trim();
        if (!string.IsNullOrWhiteSpace(query.StartUnitName))
            context.StartUnitName = query.StartUnitName.Trim();

        if (query.NextActivityPerformers is { Count: > 0 })
        {
            var map = new Dictionary<string, PerformerList>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in query.NextActivityPerformers)
            {
                if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null || kv.Value.Count == 0)
                    continue;
                var list = new PerformerList();
                foreach (var p in kv.Value)
                {
                    if (string.IsNullOrWhiteSpace(p.UserId)) continue;
                    var perf = new Performer(p.UserId.Trim(), string.IsNullOrWhiteSpace(p.UserName) ? p.UserId.Trim() : p.UserName.Trim());
                    if (p.Weight is > 0) perf.Weight = p.Weight.Value;
                    if (!string.IsNullOrWhiteSpace(p.GroupId)) perf.GroupId = p.GroupId.Trim();
                    if (!string.IsNullOrWhiteSpace(p.GroupRole)) perf.GroupRole = p.GroupRole.Trim();
                    if (!string.IsNullOrWhiteSpace(p.UnitId)) perf.UnitId = p.UnitId.Trim();
                    if (!string.IsNullOrWhiteSpace(p.UnitCode)) perf.UnitCode = p.UnitCode.Trim();
                    if (!string.IsNullOrWhiteSpace(p.UnitName)) perf.UnitName = p.UnitName.Trim();
                    list.Add(perf);
                }
                if (list.Count > 0) map[kv.Key.Trim()] = list;
            }
            if (map.Count > 0)
            {
                context.NextActivityPerformers = map;
                context.NextPerformerType = query.NextPerformerType.HasValue
                    ? (NextPerformerIntTypeEnum)query.NextPerformerType.Value
                    : NextPerformerIntTypeEnum.Specific;
            }
        }

        var exec = await _wf.StartProcessAsync(context, ct).ConfigureAwait(false);
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            throw new InvalidOperationException(exec?.Message ?? "StartProcess failed");

        return new
        {
            bind = edge,
            processInstanceId = exec.ProcessInstanceIdStarted,
            message = exec.Message
        };
    }

    SailStartBindCandidate Enrich(SailStartBindEntity e)
    {
        var c = SailStartBindCandidate.From(e);
        var def = ResolveProcessByCode(e.ProcessKey);
        if (def == null)
        {
            c.Resolvable = false;
            return c;
        }
        c.ProcessId = def.ProcessId;
        c.Version = string.IsNullOrWhiteSpace(def.Version) ? "1" : def.Version;
        c.ProcessName = def.ProcessName ?? "";
        c.Resolvable = true;
        return c;
    }

    /// <summary>按 ProcessCode 取启用定义；多版本取 Status=1 且更新时间最新。</summary>
    ProcessEntity? ResolveProcessByCode(string? processKey)
    {
        var code = (processKey ?? "").Trim();
        if (string.IsNullOrEmpty(code)) return null;

        var clip = _sail.UseRunSQL().useClip();
        clip.from<ProcessEntity>(out var p);
        clip.where(() => p.ProcessCode, code);
        clip.where(() => p.Deleted, 0);
        clip.where(() => p.Status, (byte)1);
        var rows = clip.select(p).queryList()?.ToList() ?? new List<ProcessEntity>();
        if (rows.Count == 0) return null;
        return rows
            .OrderByDescending(x => x.UpdatedDateTime ?? DateTime.MinValue)
            .ThenByDescending(x => x.Version, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    #endregion

    void AssertUnique(SailStartBindEntity body)
    {
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailStartBindEntity>(out var e);
        clip.where(() => e.BizKey, body.BizKey);
        clip.where(() => e.ProcessKey, body.ProcessKey);
        clip.where(() => e.OrgId, body.OrgId);
        clip.where(() => e.MatchQuery, body.MatchQuery ?? "");
        var hits = clip.select(e).queryList()?.ToList() ?? new List<SailStartBindEntity>();
        if (hits.Any(x => x.Id != body.Id))
            throw new InvalidOperationException("已存在相同 BizKey/ProcessKey/OrgId/MatchQuery 的绑定边");
    }

    static string NormalizeQuery(string? raw)
    {
        var s = (raw ?? "").Trim();
        if (s.StartsWith('?')) s = s[1..];
        return s;
    }

    static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        }
        return null;
    }

    /// <summary>合同 StartBind 启流前校验单据态与在途实例，避免同一合同重复发起。</summary>
    void AssertCrmDealCanStart(string? bizKey, string? bizPk)
    {
        if (!string.Equals((bizKey ?? "").Trim(), CrmDealCodes.FormCode, StringComparison.OrdinalIgnoreCase))
            return;
        var deny = _crmDocs.CheckDealCanStart(bizPk);
        if (deny != null)
            throw new InvalidOperationException(deny);
        if (HasRunningBizInstance(CrmDealCodes.FormCode, bizPk))
            throw new InvalidOperationException("合同审批进行中，不能再次发起");
    }

    /// <summary>回款 StartBind 启流前校验单据态与在途实例，避免同一回款重复发起。</summary>
    void AssertCrmReceiptCanStart(string? bizKey, string? bizPk)
    {
        if (!string.Equals((bizKey ?? "").Trim(), CrmReceiptCodes.FormCode, StringComparison.OrdinalIgnoreCase))
            return;
        var deny = _crmDocs.CheckReceiptCanStart(bizPk);
        if (deny != null)
            throw new InvalidOperationException(deny);
        if (HasRunningBizInstance(CrmReceiptCodes.FormCode, bizPk))
            throw new InvalidOperationException("回款审批进行中，不能再次发起");
    }

    void AssertTimeOffCanStart(string? bizKey, string? bizPk)
    {
        if (!string.Equals((bizKey ?? "").Trim(), TimeOffStatus.FormCode, StringComparison.OrdinalIgnoreCase))
            return;
        var deny = _timeOff.CheckCanStart(bizPk);
        if (deny != null)
            throw new InvalidOperationException(deny);
        if (HasRunningBizInstance(TimeOffStatus.FormCode, bizPk))
            throw new InvalidOperationException("请假审批进行中，不能再次发起");
    }

    void AssertPermRequestCanStart(string? bizKey, string? bizPk)
    {
        if (!string.Equals((bizKey ?? "").Trim(), PermRequestStatus.FormCode, StringComparison.OrdinalIgnoreCase))
            return;
        var deny = _permRequests.CheckCanStart(bizPk);
        if (deny != null)
            throw new InvalidOperationException(deny);
        if (HasRunningBizInstance(PermRequestStatus.FormCode, bizPk))
            throw new InvalidOperationException("授权申请审批进行中，不能再次发起");
    }

    void AssertErpCanStart(string? bizKey, string? bizPk)
    {
        var meta = ErpDocCatalog.ByFormCode(bizKey);
        if (meta == null) return;
        var deny = _erpDocs.CheckCanStart(meta, bizPk);
        if (deny != null)
            throw new InvalidOperationException(deny);
        if (HasRunningBizInstance(meta.FormCode, bizPk))
            throw new InvalidOperationException($"{meta.Title}审批进行中，不能再次发起");
    }

    bool HasRunningBizInstance(string bizChannel, string? bizPk)
    {
        if (!Guid.TryParse(bizPk, out var id) || id == Guid.Empty)
            return false;
        using var kit = _sail.UseRunSQL();
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi);
        clip.where(() => pi.BizChannel, bizChannel);
        clip.where(() => pi.ProcessState, (short)ProcessStateEnum.Running);
        var rows = clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
        return rows.Any(x => Guid.TryParse(x.BizPK, out var pk) && pk == id);
    }
}
