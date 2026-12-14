using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Service;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>业务发起绑定：配置 CRUD（W-S1）+ ListForBiz/Resolve/Start（W-S2）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfStartBindController : ControllerBase
{
    private readonly SailStartBindService _svc;

    public WfStartBindController(SailStartBindService svc) => _svc = svc;

    public sealed class StartBindListQuery
    {
        public string? BizKey { get; set; }
        public string? OrgId { get; set; }
        public bool? EnabledOnly { get; set; }
    }

    public sealed class StartBindDeleteBody
    {
        public List<Guid>? Ids { get; set; }
    }

    /// <summary>POST api/WfStartBind/List · 配置端</summary>
    [HttpPost]
    public ResponseResult<List<SailStartBindEntity>> List([FromBody] StartBindListQuery? query)
    {
        try
        {
            query ??= new StartBindListQuery();
            var list = _svc.List(query.BizKey, query.OrgId, query.EnabledOnly);
            return ResponseResult<List<SailStartBindEntity>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailStartBindEntity>>.Error(ex.Message);
        }
    }

    /// <summary>GET api/WfStartBind/Get/{id}</summary>
    [HttpGet]
    public ResponseResult<SailStartBindEntity> Get(Guid id)
    {
        try
        {
            var row = _svc.Get(id);
            if (row == null) return ResponseResult<SailStartBindEntity>.Error("不存在");
            return ResponseResult<SailStartBindEntity>.Success(row);
        }
        catch (Exception ex)
        {
            return ResponseResult<SailStartBindEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfStartBind/Save</summary>
    [HttpPost]
    public ResponseResult<SailStartBindEntity> Save([FromBody] SailStartBindEntity? body)
    {
        try
        {
            if (body == null) return ResponseResult<SailStartBindEntity>.Error("body required");
            return ResponseResult<SailStartBindEntity>.Success(_svc.Save(body), "saved");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailStartBindEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfStartBind/Delete · { Ids }</summary>
    [HttpPost]
    public ResponseResult<object> Delete([FromBody] StartBindDeleteBody? body)
    {
        try
        {
            var ids = body?.Ids ?? new List<Guid>();
            var n = _svc.DeleteByIds(ids);
            return ResponseResult<object>.Success(new { Deleted = n }, "deleted");
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfStartBind/ListForBiz · 业务侧候选边（Org/Match/SortNo + 解析）</summary>
    [HttpPost]
    public ResponseResult<List<SailStartBindCandidate>> ListForBiz([FromBody] SailStartBindBizQuery? query)
    {
        try
        {
            if (query == null || string.IsNullOrWhiteSpace(query.BizKey))
                return ResponseResult<List<SailStartBindCandidate>>.Error("BizKey required");
            return ResponseResult<List<SailStartBindCandidate>>.Success(_svc.ListForBiz(query));
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailStartBindCandidate>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfStartBind/Resolve · 0 条 Error；多条须指定 ProcessKey/BindId</summary>
    [HttpPost]
    public ResponseResult<object> Resolve([FromBody] SailStartBindBizQuery? query)
    {
        try
        {
            if (query == null || string.IsNullOrWhiteSpace(query.BizKey))
                return ResponseResult<object>.Error("BizKey required");
            var (edge, count) = _svc.Resolve(query);
            return ResponseResult<object>.Success(new { edge, candidateCount = count });
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfStartBind/Start · 合并 DefaultStartParams 后启流；不校验 EffectiveSource</summary>
    [HttpPost]
    public async Task<ResponseResult<object>> Start([FromBody] SailStartBindBizQuery? query, CancellationToken ct)
    {
        try
        {
            if (query == null || string.IsNullOrWhiteSpace(query.BizKey))
                return ResponseResult<object>.Error("BizKey required");
            var result = await _svc.StartAsync(query, User, ct).ConfigureAwait(false);
            return ResponseResult<object>.Success(result, "started");
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }
}
