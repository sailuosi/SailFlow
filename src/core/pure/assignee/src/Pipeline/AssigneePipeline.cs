using System.Diagnostics;
using sailflow.assignee.Adapt;
using sailflow.assignee.Builtin;
using sailflow.assignee.Job;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.utils;
using sailflow.run;

namespace sailflow.assignee;

/// <summary>
/// 办理人管道：ConfigPair.Type 分发 +（R10）Filter / EmptyAction / 自动审批锚点入队。
/// </summary>
public class AssigneePipeline : IAssigneePipeline
{
    readonly List<(int Order, int Seq, IAssigneeResolveFilter Filter)> _filters = new();
    readonly Dictionary<string, IAssigneeEmptyAction> _emptyActions =
        new(StringComparer.OrdinalIgnoreCase);
    int _filterSeq;

    /// <summary>
    /// 空集选型键：优先匹配 <see cref="IAssigneeEmptyAction.Key"/>；
    /// 未注册 EmptyAction 时再按同名（或产品码映射）<see cref="IAssigneeResolver.Type"/> 调 Resolver；
    /// 仍无结果则默认 <see cref="EmptyActionKeys.Reject"/>。
    /// </summary>
    public Func<AssigneeFilterContext, string?>? EmptyActionSelector { get; set; }

    /// <summary>
    /// 可选：空人/Filter 策略袋（如 NodePolicy → userIds）。在 Empty / Filter 前写入 <see cref="AssigneeFilterContext.PolicyBag"/>。
    /// </summary>
    public Func<AssigneeFilterContext, IDictionary<string, object?>?>? PolicyBagReader { get; set; }

    public IAutoApproveAnchorStore? AnchorStore { get; set; }

    /// <summary>
    /// Pick+persistPick 落库仓；未挂时用 <see cref="NoopPickedAssigneeStore"/>（不落库）。
    /// </summary>
    public IPickedAssigneeStore? PickedStore { get; set; }

    public AssigneeCapabilityRegistry Registry { get; }

    /// <summary>业务回调（BusinessCallback Type）；宿主/biz 可往里 Register。</summary>
    public AssigneeBusinessCallbackRegistry Callbacks { get; } = new();

    public SailClient? Sail { get; set; }

    /// <summary>可选：显式 BPMN ConfigPair 读取（优先于 Legacy 推断）。</summary>
    public Func<AssigneeInvokeRequest, ConfigPair?>? ResolveConfigReader { get; set; }

    public Func<LeaveInvokeRequest, ConfigPair?>? LeaveConfigReader { get; set; }

    public AssigneePipeline(AssigneeCapabilityRegistry registry)
    {
        Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        RegisterEmptyAction(new RejectEmptyAction());
    }

    public void AddFilter(IAssigneeResolveFilter filter, int? order = null)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var o = order ?? _filterSeq;
        _filters.Add((o, _filterSeq++, filter));
    }

    public void RegisterEmptyAction(IAssigneeEmptyAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (string.IsNullOrWhiteSpace(action.Key))
            throw new ArgumentException("IAssigneeEmptyAction.Key is required.", nameof(action));
        _emptyActions[action.Key.Trim()] = action;
    }

    public virtual bool TryResolveForTaskCreate(AssigneeInvokeRequest request, out PerformerList performers)
    {
        performers = new PerformerList();
        if (request == null || string.IsNullOrEmpty(request.ActivityId))
            return false;

        var config = ResolveConfigReader?.Invoke(request)
                     ?? LegacyAssigneeConfigInfer.InferResolve(request);

        if (config == null)
            return false;

        return TryResolveByConfig(config, request, out performers);
    }

    /// <inheritdoc />
    public virtual bool TryResolveBySpec(
        string type,
        string selectModel,
        string paramsJson,
        AssigneeInvokeRequest request,
        out PerformerList performers)
    {
        var config = ConfigPair.Create(
            type ?? "",
            selectModel,
            ConfigPairJson.ParseParams(paramsJson));
        return TryResolveByConfig(config, request, out performers);
    }

    /// <summary>
    /// 按显式 ConfigPair（含 selectModel）取人；发送与转办/加签等动词共用。
    /// </summary>
    public virtual bool TryResolveByConfig(
        ConfigPair config,
        AssigneeInvokeRequest request,
        out PerformerList performers)
    {
        performers = new PerformerList();
        if (config == null || request == null || string.IsNullOrEmpty(request.ActivityId))
            return false;

        if (!AssigneeSelectModelCodes.TryNormalize(config.SelectModel, out var selectModel))
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.AssigneeSelectModelInvalid,
                "Assignee selectModel missing or invalid (Fixed|Pick|Preselect). ReasonCode="
                + AssigneeReasonCodes.AssigneeSelectModelInvalid);
        }

        config.SelectModel = selectModel;

        var resolveCtx = new AssigneeResolveContext
        {
            Request = request,
            Config = config,
            Sail = Sail
        };

        PerformerList resolved;
        string source;

        if (string.Equals(selectModel, AssigneeSelectModelCodes.Pick, StringComparison.OrdinalIgnoreCase))
        {
            // 发送人自选：优先当次入参；persistPick 且入参空 → LoadPicked；默认不落库
            resolved = PickInputPerformers.FromRequest(resolveCtx) ?? new PerformerList();
            source = PerformerSources.Specific;
            if (resolved.Count == 0 && AssigneeSelectConstraints.IsPersistPick(config))
            {
                var picked = LoadPickedOrEmpty(request);
                if (picked.Count > 0)
                {
                    resolved = picked;
                    source = PerformerSources.Resolver;
                }
            }

            AssigneeSelectConstraints.EnsureSelectCount(config, resolved.Count, "Pick");
        }
        else if (string.Equals(selectModel, AssigneeSelectModelCodes.Preselect, StringComparison.OrdinalIgnoreCase))
        {
            if (!Registry.TryGetResolver(AssigneeResolveTypeCodes.Preselect, request.TargetRole, out var preResolver)
                || preResolver == null)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.PreselectStoreMissing,
                    "selectModel=Preselect but Preselect resolver is not registered (UsePreselectAssignees). ReasonCode="
                    + AssigneeReasonCodes.PreselectStoreMissing);
            }

            WireSail(preResolver);
            if (preResolver is PreselectAssigneeResolver pre
                && pre.Store == null)
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.PreselectStoreMissing,
                    "selectModel=Preselect requires IPreselectAssigneeStore. ReasonCode="
                    + AssigneeReasonCodes.PreselectStoreMissing);
            }

            resolved = preResolver.Resolve(resolveCtx) ?? new PerformerList();
            source = PerformerSources.Resolver;

            if (resolved.Count == 0)
            {
                // A3：空仓默认 Reject；显式 preselectFallback=Input 才回落入参
                if (AssigneeSelectConstraints.IsPreselectFallbackInput(config))
                {
                    resolved = PickInputPerformers.FromRequest(resolveCtx) ?? new PerformerList();
                    source = PerformerSources.Specific;
                }
                else
                {
                    throw new WfAssigneeException(
                        AssigneeReasonCodes.PreselectEmpty,
                        "selectModel=Preselect Load empty; set params.preselectFallback=Input to use request performers. ReasonCode="
                        + AssigneeReasonCodes.PreselectEmpty);
                }
            }

            // 人数越界应在 Store 写入期拦；Load / 回落入参后再兜底
            if (resolved.Count > 0)
                AssigneeSelectConstraints.EnsureSelectCount(config, resolved.Count, "Preselect.Load");
        }
        else
        {
            // Fixed：按 Scope Type 展开
            var scopeType = config.Type?.Trim() ?? "";
            if (string.IsNullOrEmpty(scopeType))
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.AssigneeScopeTypeMissing,
                    "selectModel=Fixed requires Scope type. ReasonCode="
                    + AssigneeReasonCodes.AssigneeScopeTypeMissing);
            }

            if (string.Equals(scopeType, AssigneeResolveTypeCodes.AnyMan, StringComparison.OrdinalIgnoreCase))
            {
                resolved = new PerformerList();
                source = PerformerSources.Resolver;
            }
            else
            {
                if (!Registry.TryGetResolver(scopeType, request.TargetRole, out var resolver) || resolver == null)
                {
                    throw new WfAssigneeException(
                        AssigneeReasonCodes.AssigneeTypeUnregistered,
                        "Assignee Resolve Type '"
                        + scopeType
                        + "' is not registered for role "
                        + (request.TargetRole ?? 0)
                        + ". ReasonCode="
                        + AssigneeReasonCodes.AssigneeTypeUnregistered);
                }

                if (Registry.IsResolverOverridden(scopeType))
                {
                    Trace.TraceInformation(
                        "[Assignee] Resolve using overridden Type '{0}' impl={1}",
                        scopeType,
                        Registry.GetResolverImplementationName(scopeType));
                }

                WireSail(resolver);
                resolved = resolver.Resolve(resolveCtx) ?? new PerformerList();
                source = string.Equals(scopeType, AssigneeResolveTypeCodes.Specific, StringComparison.OrdinalIgnoreCase)
                    ? PerformerSources.Specific
                    : PerformerSources.Resolver;
            }
        }

        var filterCtx = new AssigneeFilterContext
        {
            Request = request,
            Source = source,
            ResolveType = config.Type,
            Performers = resolved
        };
        filterCtx.PolicyBag = PolicyBagReader?.Invoke(filterCtx) ?? filterCtx.PolicyBag;

        if (filterCtx.Performers.Count == 0)
        {
            if (!TryApplyEmptyAction(filterCtx))
                return false;
        }
        else
        {
            ApplyFilters(filterCtx);
            if (filterCtx.Performers.Count == 0 && filterCtx.Anchors.Count == 0)
            {
                // Filter 后变空且未打锚点：再走 EmptyAction（§11.2）
                if (!TryApplyEmptyAction(filterCtx))
                    return false;
            }
            // Filter 清空并已打锚点（如同人跳过）→ 零 Performer 自动审批，勿再 Reject
        }

        if (filterCtx.RewroteSpecific)
        {
            Trace.TraceInformation(
                "[Assignee] RewroteSpecific=true Activity={0} ResolveType={1}",
                request.ActivityId, config.Type);
        }

        FlushAnchors(filterCtx);
        performers = filterCtx.Performers ?? new PerformerList();
        // R10：仅锚点无办理人 → 仍算已处理，供 Mediator 跳过建待办
        request.ResultAutoApprovePending =
            performers.Count == 0 && filterCtx.Anchors.Count > 0;
        return performers.Count > 0 || request.ResultAutoApprovePending;
    }

    /// <inheritdoc />
    public virtual bool TryLoadScopeCandidates(
        string scopeType,
        IDictionary<string, object> scopeParams,
        AssigneeInvokeRequest request,
        out PerformerList performers,
        out ScopeLoadMeta meta)
    {
        performers = new PerformerList();
        meta = new ScopeLoadMeta();

        var type = (scopeType ?? "").Trim();
        meta.ScopeType = type;

        if (string.IsNullOrEmpty(type)
            || string.Equals(type, AssigneeResolveTypeCodes.AnyMan, StringComparison.OrdinalIgnoreCase))
        {
            meta.Unconstrained = true;
            return true;
        }

        var invoke = request ?? new AssigneeInvokeRequest();
        if (!Registry.TryGetResolver(type, invoke.TargetRole, out var resolver) || resolver == null)
        {
            meta.UnregisteredType = true;
            meta.ReasonCode = AssigneeReasonCodes.AssigneeTypeUnregistered;
            return false;
        }

        if (string.IsNullOrEmpty(invoke.ActivityId))
            invoke.ActivityId = "_scope_preview_";

        IDictionary<string, object?>? paramBag = null;
        if (scopeParams != null)
        {
            paramBag = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in scopeParams)
                paramBag[kv.Key] = kv.Value;
        }

        var fixedConfig = ConfigPair.Create(type, AssigneeSelectModelCodes.Fixed, paramBag);
        var resolveCtx = new AssigneeResolveContext
        {
            Request = invoke,
            Config = fixedConfig,
            Sail = Sail
        };

        if (Registry.IsResolverOverridden(type))
        {
            Trace.TraceInformation(
                "[Assignee] ScopePreview using overridden Type '{0}' impl={1}",
                type,
                Registry.GetResolverImplementationName(type));
        }

        WireSail(resolver);
        performers = resolver.Resolve(resolveCtx) ?? new PerformerList();
        return true;
    }

    /// <summary>ConfigPair 重载：宿主已持有按钮/节点配置对时使用。</summary>
    public virtual bool TryLoadScopeCandidates(
        ConfigPair config,
        AssigneeInvokeRequest request,
        out PerformerList performers,
        out ScopeLoadMeta meta)
    {
        if (config == null)
        {
            performers = new PerformerList();
            meta = new ScopeLoadMeta();
            return false;
        }

        IDictionary<string, object> bag = null;
        if (config.Params != null)
        {
            bag = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in config.Params)
            {
                if (kv.Value != null)
                    bag[kv.Key] = kv.Value;
            }
        }

        return TryLoadScopeCandidates(config.Type, bag, request, out performers, out meta);
    }

    public virtual bool TryCanLeave(LeaveInvokeRequest request, out LeaveJudgeResult result)
    {
        result = null!;
        if (request == null)
            return false;

        var config = LeaveConfigReader?.Invoke(request)
                     ?? LegacyAssigneeConfigInfer.InferLeave(request);

        if (config == null || string.IsNullOrWhiteSpace(config.Type))
            return false;

        if (!Registry.TryGetLeaveJudge(config.Type, out var judge) || judge == null)
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.LeaveTypeUnregistered,
                "LeaveJudge Type '"
                + config.Type
                + "' is not registered. ReasonCode="
                + AssigneeReasonCodes.LeaveTypeUnregistered);
        }

        if (Registry.IsLeaveJudgeOverridden(config.Type))
        {
            Trace.TraceInformation(
                "[Assignee] Leave using overridden Type '{0}' impl={1}",
                config.Type,
                Registry.GetLeaveJudgeImplementationName(config.Type));
        }

        result = judge.CanLeave(new LeaveJudgeContext
        {
            Request = request,
            Config = config
        });
        return result != null;
    }

    void ApplyFilters(AssigneeFilterContext ctx)
    {
        // 注册时已按 Order/Seq 插入；仅在乱序时再排（避免热路径每次 LINQ OrderBy）
        IEnumerable<(int Order, int Seq, IAssigneeResolveFilter Filter)> ordered = _filters;
        if (_filters.Count > 1)
        {
            var needSort = false;
            for (var i = 1; i < _filters.Count; i++)
            {
                var prev = _filters[i - 1];
                var cur = _filters[i];
                if (cur.Order < prev.Order || (cur.Order == prev.Order && cur.Seq < prev.Seq))
                {
                    needSort = true;
                    break;
                }
            }

            if (needSort)
                ordered = _filters.OrderBy(x => x.Order).ThenBy(x => x.Seq);
        }

        foreach (var (_, _, filter) in ordered)
        {
            filter.Apply(ctx);
            ctx.Performers ??= new PerformerList();
        }
    }

    bool TryApplyEmptyAction(AssigneeFilterContext ctx)
    {
        var key = EmptyActionSelector?.Invoke(ctx)?.Trim();
        if (string.IsNullOrEmpty(key))
            key = EmptyActionKeys.Reject;

        // 1) 注册的 EmptyAction（含产品码别名）
        if (TryGetEmptyAction(key, out var action) && action != null)
            return ApplyEmptyResult(ctx, action.Handle(ctx));

        // 2) 无 EmptyAction → 调对应 Resolver（同名 Type，或 3/users→FixedUsers）；有人则采用
        var resolverType = MapEmptyKeyToResolverType(key);
        if (resolverType != null
            && TryResolveAsEmptyFallback(ctx, resolverType, out var fromResolver)
            && fromResolver.Count > 0)
        {
            ctx.Performers = fromResolver;
            ctx.Source = PerformerSources.EmptyAction;
            Trace.TraceInformation(
                "[Assignee] Empty key '{0}' → Resolver '{1}' yielded {2} performer(s)",
                key, resolverType, fromResolver.Count);
            return true;
        }

        if (!string.Equals(key, EmptyActionKeys.Reject, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(key, EmptyActionKeys.RejectProductCode, StringComparison.Ordinal))
        {
            Trace.TraceInformation(
                "[Assignee] Empty key '{0}' has no EmptyAction/Resolver (or resolver empty); default Reject",
                key);
        }

        // 3) 默认 RejectEmptyAction
        if (!TryGetEmptyAction(EmptyActionKeys.Reject, out var reject) || reject == null)
            reject = new RejectEmptyAction();
        return ApplyEmptyResult(ctx, reject.Handle(ctx));
    }

    /// <summary>
    /// 空人选型键 → 要调的 Resolver.Type；reject/skip 等纯 EmptyAction 键返回 null。
    /// </summary>
    static string? MapEmptyKeyToResolverType(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        // 纯处置键：不走 Resolver
        if (string.Equals(key, EmptyActionKeys.Reject, StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, EmptyActionKeys.RejectProductCode, StringComparison.Ordinal)
            || string.Equals(key, EmptyActionKeys.Skip, StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, EmptyActionKeys.SkipProductCode, StringComparison.Ordinal))
            return null;

        // 产品「指定人员」→ 内置 FixedUsers（Params 来自 PolicyBag）
        if (string.Equals(key, EmptyActionKeys.Users, StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, EmptyActionKeys.UsersProductCode, StringComparison.Ordinal))
            return AssigneeResolveTypeCodes.FixedUsers;

        // admin/4：无内置 ProcessAdmin Resolver 时不映射；靠注册 EmptyAction 或自定义 Type
        if (string.Equals(key, EmptyActionKeys.Admin, StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, EmptyActionKeys.AdminProductCode, StringComparison.Ordinal))
            return null;

        // 其它：按同名 Resolver Type（如 RoleGroup / JobRelative / 业务 Type）
        return key.Trim();
    }

    bool TryGetEmptyAction(string key, out IAssigneeEmptyAction? action)
    {
        action = null;
        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (_emptyActions.TryGetValue(key, out action) && action != null)
            return true;

        // 产品码别名：1/2/3/4 → skip/reject/users/admin
        var alias = key switch
        {
            EmptyActionKeys.RejectProductCode => EmptyActionKeys.Reject,
            EmptyActionKeys.SkipProductCode => EmptyActionKeys.Skip,
            EmptyActionKeys.UsersProductCode => EmptyActionKeys.Users,
            EmptyActionKeys.AdminProductCode => EmptyActionKeys.Admin,
            _ => null
        };
        if (alias != null && _emptyActions.TryGetValue(alias, out action) && action != null)
            return true;

        action = null;
        return false;
    }

    bool TryResolveAsEmptyFallback(AssigneeFilterContext ctx, string resolverType, out PerformerList performers)
    {
        performers = new PerformerList();
        if (string.IsNullOrWhiteSpace(resolverType))
            return false;
        if (!Registry.TryGetResolver(resolverType, out var resolver) || resolver == null)
            return false;
        if (string.Equals(resolver.Type, AssigneeResolveTypeCodes.Fallback, StringComparison.OrdinalIgnoreCase))
            return false; // 空人路径不再套 Fallback，防递归

        WireSail(resolver);
        var config = BuildEmptyResolverConfig(ctx, resolverType);
        try
        {
            performers = resolver.Resolve(new AssigneeResolveContext
            {
                Request = ctx.Request,
                Config = config,
                Sail = Sail
            }) ?? new PerformerList();
            return true;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning(
                "[Assignee] Empty → Resolver '{0}' threw: {1}; will default Reject",
                resolverType, ex.Message);
            performers = new PerformerList();
            return false;
        }
    }

    /// <summary>
    /// 空人调 Resolver 的 ConfigPair：优先 PolicyBag.emptyResolveParams / params，否则透传 PolicyBag。
    /// </summary>
    static ConfigPair BuildEmptyResolverConfig(AssigneeFilterContext ctx, string resolverType)
    {
        var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        var bag = ctx.PolicyBag;
        if (bag != null)
        {
            if (TryCoerceParamsDict(bag, "emptyResolveParams", out var nested)
                || TryCoerceParamsDict(bag, "params", out nested))
            {
                foreach (var kv in nested!)
                    parameters[kv.Key] = kv.Value;
            }
            else
            {
                foreach (var kv in bag)
                    parameters[kv.Key] = kv.Value;
            }
        }

        return ConfigPair.Create(resolverType, parameters);
    }

    static bool TryCoerceParamsDict(
        IDictionary<string, object?> bag,
        string key,
        out IDictionary<string, object?>? dict)
    {
        dict = null;
        if (!bag.TryGetValue(key, out var raw) || raw == null)
            return false;
        if (raw is IDictionary<string, object?> d1)
        {
            dict = new Dictionary<string, object?>(d1, StringComparer.OrdinalIgnoreCase);
            return true;
        }

        if (raw is IDictionary<string, object> d2)
        {
            dict = d2.ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase);
            return true;
        }

        return false;
    }

    bool ApplyEmptyResult(AssigneeFilterContext ctx, EmptyActionResult result)
    {
        if (result.IsReject)
        {
            throw new WfAssigneeException(
                result.ReasonCode ?? AssigneeReasonCodes.AssigneeEmpty,
                result.Message ?? "Assignee empty rejected by EmptyAction.");
        }

        ctx.Performers = result.Performers ?? new PerformerList();
        ctx.Source = PerformerSources.EmptyAction;
        // 有人，或已打自动审批锚点（零 Performer）均可继续
        return ctx.Performers.Count > 0 || ctx.Anchors.Count > 0;
    }

    void FlushAnchors(AssigneeFilterContext ctx)
    {
        if (ctx.Anchors.Count == 0)
            return;

        if (AnchorStore == null || Sail == null)
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.AutoApproveAnchorStoreMissing,
                "AutoApprove anchors present but AnchorStore/Sail is not configured. "
                + "Call UseSleveenNodePolicyAssignee / UseAutoApproveJob / UseAnchorStore. ReasonCode="
                + AssigneeReasonCodes.AutoApproveAnchorStoreMissing);
        }

        var processId = ctx.Request.ProcessId ?? ctx.Request.Context?.ProcessId;
        var version = ctx.Request.Version ?? ctx.Request.Context?.Version ?? "1";
        var fromActivityId = ctx.Request.ActivityId;

        // 选人/多出口是否可过交由后续 RunProcess 主路径校验，此处不再预判 nextPerformersIncomplete。
        var enriched = ctx.Anchors.Select(a => new AutoApproveAnchor
        {
            StrategyCode = a.StrategyCode,
            Reason = a.Reason,
            ProcessId = a.ProcessId ?? processId,
            Version = a.Version ?? version,
            ProcessInstanceId = a.ProcessInstanceId ?? ctx.Request.ProcessInstanceId,
            ActivityId = a.ActivityId ?? fromActivityId,
            ActivityCode = a.ActivityCode ?? ctx.Request.ActivityCode,
            ActivityInstanceId = a.ActivityInstanceId,
            TaskId = a.TaskId,
            PreferUserId = a.PreferUserId,
            PreferUserName = a.PreferUserName,
            Extra = a.Extra
        }).ToList();

        try
        {
            // 优先与发送主路径同事务（AssigneeInvokeRequest.Kit）；无 kit 时 Store 自开事务
            AnchorStore.Enqueue(Sail, enriched, ctx.Request?.Kit);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("[Assignee] AnchorStore.Enqueue failed: {0}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Pick+persistPick 写入路径：校验人数后 <see cref="IPickedAssigneeStore.StorePicked"/>。
    /// Fixed / 未开 persist → false；默认 Noop 不落库但仍返回 true（契约可调用）。
    /// </summary>
    public virtual bool TryStorePicked(
        ConfigPair config,
        AssigneeInvokeRequest request,
        PerformerList performers)
    {
        if (config == null || request == null)
            return false;
        if (!AssigneeSelectConstraints.IsPersistPick(config))
            return false;

        var list = performers ?? new PerformerList();
        AssigneeSelectConstraints.EnsureSelectCount(config, list.Count, "StorePicked");

        var pi = request.ProcessInstanceId?.Trim();
        var activityId = request.ActivityId?.Trim();
        if (string.IsNullOrEmpty(pi) || string.IsNullOrEmpty(activityId))
            return false;

        var role = request.TargetRole ?? (int)AssigneeRoleEnum.Host;
        var store = PickedStore ?? NoopPickedAssigneeStore.Instance;
        store.StorePicked(pi, activityId, list, role);
        return true;
    }

    PerformerList LoadPickedOrEmpty(AssigneeInvokeRequest request)
    {
        var pi = request.ProcessInstanceId?.Trim();
        var activityId = request.ActivityId?.Trim();
        if (string.IsNullOrEmpty(pi) || string.IsNullOrEmpty(activityId))
            return new PerformerList();

        var role = request.TargetRole ?? (int)AssigneeRoleEnum.Host;
        var store = PickedStore ?? NoopPickedAssigneeStore.Instance;
        return store.LoadPicked(pi, activityId, role) ?? new PerformerList();
    }

    /// <summary>
    /// 供 Filter / 宿主旁路复用：注入 Sail / Callbacks / Fallback.WireNested。
    /// </summary>
    public void WireResolver(IAssigneeResolver resolver) => WireSail(resolver);

    protected virtual void WireSail(IAssigneeResolver resolver)
    {
        if (resolver is IAssigneeResolverWire wire)
        {
            wire.Wire(this);
            return;
        }

        // 兼容未实现 IAssigneeResolverWire 的旧宿主 Resolver
        if (resolver is Builtin.RoleGroupAssigneeResolver rg && Sail != null)
            rg.Sail = Sail;
        if (resolver is Builtin.ProcessRelativeAssigneeResolver pr && Sail != null)
            pr.Sail = Sail;
        if (resolver is Builtin.BusinessCallbackAssigneeResolver bc)
            bc.Callbacks = Callbacks;
        if (resolver is Builtin.FallbackAssigneeResolver fb)
        {
            fb.Registry = Registry;
            fb.WireNested = WireSail;
        }
    }
}
