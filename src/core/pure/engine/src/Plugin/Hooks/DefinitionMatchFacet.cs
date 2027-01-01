using System;
using mooSQL.data;
using sailflow.data;
using sailflow.factory;
using sailflow.hosting;
using sailflow.xml;

namespace sailflow.hooks;

/// <summary>
/// 定义级 Match 面（ProcessCode / AppType / GroupCode），经 <see cref="SailClient.Cache"/> 缓存；不落实例表。
/// </summary>
public sealed class DefinitionMatchFacet
{
    /// <summary>流程定义编码。</summary>
    public string ProcessCode { get; set; }

    /// <summary>定义表 <c>ProcessEntity.AppType</c>。</summary>
    public string AppType { get; set; }

    /// <summary>BPMN <c>sf:groupCode</c>。</summary>
    public string GroupCode { get; set; }
}

/// <summary>定义面解析与缓存（Match 前 Ensure 使用）。</summary>
public static class DefinitionMatchFacetCache
{
    public const string FacetPrefix = "wf:defFacet:";
    public const string ProcessCodePrefix = "wf:processCode:";
    const int TtlSeconds = 3600;

    public static string FacetKey(string processId, string version) =>
        FacetPrefix + processId + ":" + (version ?? string.Empty);

    public static string ProcessCodeKey(string processId, string version) =>
        ProcessCodePrefix + processId + ":" + (version ?? string.Empty);

    /// <summary>按 processId+version 解析定义面；结果写入 Cache。</summary>
    public static DefinitionMatchFacet Resolve(SailClient sail, SQLBuilder kit, string processId, string version)
    {
        if (sail == null || string.IsNullOrEmpty(processId))
            return new DefinitionMatchFacet();

        version ??= string.Empty;
        var key = FacetKey(processId, version);
        var cached = sail.Cache?.Get<DefinitionMatchFacet>(key);
        if (cached != null)
            return cached;

        ProcessEntity entity = null;
        if (kit != null)
            entity = sail.ManagerFactory.Processes.GetByVersion(kit, processId, version, throwException: false);
        else
        {
            using var own = sail.UseRunSQL();
            entity = sail.ManagerFactory.Processes.GetByVersion(own, processId, version, throwException: false);
        }

        var facet = new DefinitionMatchFacet
        {
            ProcessCode = entity?.ProcessCode,
            AppType = entity?.AppType,
            GroupCode = ResolveGroupCode(sail, entity, processId, version)
        };

        // 空 ProcessCode 不写旧键（对齐原 ResolveProcessCode）；facet 仍缓存以减少反复查库。
        if (sail.Cache != null)
        {
            sail.Cache.Add(key, facet, TtlSeconds);
            if (!string.IsNullOrEmpty(facet.ProcessCode))
                sail.Cache.Add(ProcessCodeKey(processId, version), facet.ProcessCode, TtlSeconds);
        }

        return facet;
    }

    /// <summary>已有 <see cref="ProcessEntity"/> 时解析（CreateHook）；仍走 Cache。</summary>
    public static DefinitionMatchFacet ResolveFromEntity(SailClient sail, ProcessEntity entity)
    {
        if (sail == null || entity == null || string.IsNullOrEmpty(entity.ProcessId))
            return new DefinitionMatchFacet
            {
                ProcessCode = entity?.ProcessCode,
                AppType = entity?.AppType
            };

        var version = entity.Version ?? string.Empty;
        var key = FacetKey(entity.ProcessId, version);
        var cached = sail.Cache?.Get<DefinitionMatchFacet>(key);
        if (cached != null)
            return cached;

        var facet = new DefinitionMatchFacet
        {
            ProcessCode = entity.ProcessCode,
            AppType = entity.AppType,
            GroupCode = ResolveGroupCode(sail, entity, entity.ProcessId, version)
        };

        if (sail.Cache != null)
        {
            sail.Cache.Add(key, facet, TtlSeconds);
            if (!string.IsNullOrEmpty(facet.ProcessCode))
                sail.Cache.Add(ProcessCodeKey(entity.ProcessId, version), facet.ProcessCode, TtlSeconds);
        }

        return facet;
    }

    /// <summary>定义更新后失效 facet 与 ProcessCode 键。</summary>
    public static void Invalidate(ISooCache cache, string processId, string version)
    {
        if (cache == null || string.IsNullOrEmpty(processId) || string.IsNullOrEmpty(version))
            return;
        cache.Remove(FacetKey(processId, version));
        cache.Remove(ProcessCodeKey(processId, version));
    }

    static string ResolveGroupCode(SailClient sail, ProcessEntity entity, string processId, string version)
    {
        if (sail?.Cache != null)
        {
            var xpdl = XPDLMemoryCachedHelper.GetXpdlCache(sail.Cache, processId, version);
            if (xpdl != null)
                return xpdl.GroupCode;
        }

        if (entity == null || string.IsNullOrWhiteSpace(entity.XmlContent))
            return null;

        try
        {
            // CreateByProcess(entity) 不走工厂 ConcurrentDictionary，但会触发 Process 解析并写入 XPDL Cache。
            var model = sail.ProcessModelFactory.CreateByProcess(entity);
            return model?.Process?.GroupCode;
        }
        catch
        {
            return null;
        }
    }
}
