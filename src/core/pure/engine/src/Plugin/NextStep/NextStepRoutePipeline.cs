using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.hooks;

namespace sailflow.nextStep;
/// <summary>下一跳节点计算管道实现。</summary>
public sealed class NextStepRoutePipeline : INextStepRoutePipeline
{
    readonly List<(INextStepPrepare Prep, NextStepRouteOptions Opts, int Seq)> _prepares = new();
    readonly List<(INextStepFilter Filter, NextStepRouteOptions Opts, int Seq)> _filters = new();
    readonly List<(IConditionEvaluator Evaluator, NextStepRouteOptions Opts, int Seq)> _evaluators = new();
    int _seq;

    /// <summary>
    /// Evaluators。
    /// </summary>
    public IReadOnlyList<(IConditionEvaluator Evaluator, NextStepRouteOptions Options)> Evaluators =>
        OrderedEvaluators().Select(x => (x.Evaluator, x.Opts)).ToList();

    /// <summary>
    /// AddPrepare。
    /// </summary>
    public void AddPrepare(INextStepPrepare prepare, NextStepRouteOptions options)
    {
        if (prepare == null)
            throw new ArgumentNullException(nameof(prepare));
        _prepares.Add((prepare, CloneOptions(options), _seq++));
    }

    /// <summary>
    /// AddFilter。
    /// </summary>
    public void AddFilter(INextStepFilter filter, NextStepRouteOptions options)
    {
        if (filter == null)
            throw new ArgumentNullException(nameof(filter));
        _filters.Add((filter, CloneOptions(options), _seq++));
    }

    /// <summary>
    /// AddConditionEvaluator。
    /// </summary>
    public void AddConditionEvaluator(IConditionEvaluator evaluator, NextStepRouteOptions options)
    {
        if (evaluator == null)
            throw new ArgumentNullException(nameof(evaluator));
        _evaluators.Add((evaluator, CloneOptions(options), _seq++));
    }

    /// <summary>
    /// Prepare。
    /// </summary>
    public void Prepare(NextStepRouteContext ctx)
    {
        if (ctx == null)
            return;
        EnsureDefinitionFacets(ctx);
        foreach (var item in OrderedPrepares())
        {
            var impl = item.Prep.GetType().Name;
            if (!NextStepRouteMatch.Matches(
                    item.Opts, ctx.ProcessCode, ctx.ProcessId, ctx.CurrentActivityCode,
                    ctx.BizChannel, ctx.BizType, ctx.GroupCode, ctx.AppType))
            {
                NextStepRouteDiagnostics.OptionsSkip("Prepare", impl, ctx.ProcessCode, ctx.CurrentActivityCode);
                continue;
            }
            if (!item.Prep.IsMatch(ctx))
            {
                NextStepRouteDiagnostics.IsMatchSkip("Prepare", impl);
                continue;
            }

            var before = SnapshotKeys(ctx.Conditions);
            item.Prep.Prepare(ctx);
            LogWroteKeys(impl, before, ctx.Conditions);
        }
    }

    /// <summary>
    /// Evaluate。
    /// </summary>
    public bool Evaluate(ConditionEvaluateContext ctx)
    {
        if (ctx == null)
            return false;
        if (string.IsNullOrWhiteSpace(ctx.Expression))
            return true;

        EnsureDefinitionFacets(ctx);

        var chain = OrderedEvaluators().ToList();
        if (chain.Count == 0)
            throw new InvalidOperationException(NextStepConditionRequire.ConfigureHint);

        var anyTried = false;
        foreach (var item in chain)
        {
            var impl = item.Evaluator.GetType().Name;
            if (!NextStepRouteMatch.Matches(
                    item.Opts, ctx.ProcessCode, ctx.ProcessId, ctx.CurrentActivityCode,
                    ctx.BizChannel, ctx.BizType, ctx.GroupCode, ctx.AppType))
            {
                NextStepRouteDiagnostics.OptionsSkip("Evaluator", impl, ctx.ProcessCode, ctx.CurrentActivityCode);
                continue;
            }
            if (!item.Evaluator.IsMatch(ctx))
            {
                NextStepRouteDiagnostics.IsMatchSkip("Evaluator", impl);
                continue;
            }

            anyTried = true;
            var result = item.Evaluator.TryEvaluate(ctx);
            if (result.HasValue)
                return result.Value;

            NextStepRouteDiagnostics.EvaluatorNull(impl);
        }

        if (anyTried || chain.Count > 0)
            NextStepRouteDiagnostics.EvaluatorAllNull();
        return false;
    }

    /// <summary>
    /// Filter。
    /// </summary>
    public void Filter(NextStepRouteContext ctx, NextStepCandidateList candidates)
    {
        if (ctx == null || candidates == null)
            return;
        EnsureDefinitionFacets(ctx);
        foreach (var item in OrderedFilters())
        {
            var impl = item.Filter.GetType().Name;
            if (!NextStepRouteMatch.Matches(
                    item.Opts, ctx.ProcessCode, ctx.ProcessId, ctx.CurrentActivityCode,
                    ctx.BizChannel, ctx.BizType, ctx.GroupCode, ctx.AppType))
            {
                NextStepRouteDiagnostics.OptionsSkip("Filter", impl, ctx.ProcessCode, ctx.CurrentActivityCode);
                continue;
            }
            if (!item.Filter.IsMatch(ctx))
            {
                NextStepRouteDiagnostics.IsMatchSkip("Filter", impl);
                continue;
            }
            item.Filter.Filter(ctx, candidates);
            NextStepRouteDiagnostics.FilterApplied(impl);
        }
    }

    /// <summary>
    /// 历史 API（no-op）。默认 LINQ 须 <c>UseSailRuntimeDefaults</c>；空 Evaluator 链求值将抛异常。
    /// </summary>
    public void EnsureDefaultLinqEvaluator()
    {
    }

    IEnumerable<(INextStepPrepare Prep, NextStepRouteOptions Opts, int Seq)> OrderedPrepares() =>
        _prepares.OrderBy(x => x.Opts.Order ?? x.Seq).ThenBy(x => x.Seq);

    IEnumerable<(INextStepFilter Filter, NextStepRouteOptions Opts, int Seq)> OrderedFilters() =>
        _filters.OrderBy(x => x.Opts.Order ?? x.Seq).ThenBy(x => x.Seq);

    IEnumerable<(IConditionEvaluator Evaluator, NextStepRouteOptions Opts, int Seq)> OrderedEvaluators() =>
        _evaluators.OrderBy(x => x.Opts.Order ?? x.Seq).ThenBy(x => x.Seq);

    static Dictionary<string, string> SnapshotKeys(IDictionary<string, string> bag)
    {
        if (bag == null || bag.Count == 0)
            return null;
        return new Dictionary<string, string>(bag, StringComparer.OrdinalIgnoreCase);
    }

    static void LogWroteKeys(string impl, Dictionary<string, string> before, IDictionary<string, string> after)
    {
        if (after == null)
            return;
        foreach (var kv in after)
        {
            if (before != null
                && before.TryGetValue(kv.Key, out var old)
                && string.Equals(old, kv.Value, StringComparison.Ordinal))
                continue;
            NextStepRouteDiagnostics.PrepareWrote(impl, kv.Key, kv.Value);
        }
    }

    static NextStepRouteOptions CloneOptions(NextStepRouteOptions source)
    {
        if (source == null)
            return new NextStepRouteOptions { Match = NextStepMatch.All };
        return new NextStepRouteOptions
        {
            Match = source.Match,
            ProcessCodes = source.ProcessCodes,
            ProcessIds = source.ProcessIds,
            ProcessCodePatterns = source.ProcessCodePatterns,
            ActivityCodes = source.ActivityCodes,
            BizChannels = source.BizChannels,
            BizTypes = source.BizTypes,
            GroupCodes = source.GroupCodes,
            AppTypes = source.AppTypes,
            Order = source.Order
        };
    }

    static void EnsureDefinitionFacets(NextStepRouteContext ctx)
    {
        if (ctx?.Sail == null || string.IsNullOrEmpty(ctx.ProcessId))
            return;
        if (ctx.AppType != null && ctx.GroupCode != null && !string.IsNullOrEmpty(ctx.ProcessCode))
            return;

        var facet = DefinitionMatchFacetCache.Resolve(ctx.Sail, null, ctx.ProcessId, ctx.Version);
        if (string.IsNullOrEmpty(ctx.ProcessCode))
            ctx.ProcessCode = facet.ProcessCode;
        if (ctx.AppType == null)
            ctx.AppType = facet.AppType ?? string.Empty;
        if (ctx.GroupCode == null)
            ctx.GroupCode = facet.GroupCode ?? string.Empty;
    }

    static void EnsureDefinitionFacets(ConditionEvaluateContext ctx)
    {
        if (ctx?.Sail == null || string.IsNullOrEmpty(ctx.ProcessId))
            return;
        if (ctx.AppType != null && ctx.GroupCode != null && !string.IsNullOrEmpty(ctx.ProcessCode))
            return;

        var facet = DefinitionMatchFacetCache.Resolve(ctx.Sail, null, ctx.ProcessId, ctx.Version);
        if (string.IsNullOrEmpty(ctx.ProcessCode))
            ctx.ProcessCode = facet.ProcessCode;
        if (ctx.AppType == null)
            ctx.AppType = facet.AppType ?? string.Empty;
        if (ctx.GroupCode == null)
            ctx.GroupCode = facet.GroupCode ?? string.Empty;
    }
}
