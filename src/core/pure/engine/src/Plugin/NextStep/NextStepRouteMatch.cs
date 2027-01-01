using System;
using System.Linq;
using System.Text.RegularExpressions;
using sailflow.hooks;

namespace sailflow.nextStep;
internal static class NextStepRouteMatch
{
    internal static bool Matches(
        NextStepRouteOptions options,
        string processCode,
        string processId,
        string activityCode,
        string bizChannel = null,
        string bizType = null,
        string groupCode = null,
        string appType = null)
    {
        if (options == null)
            return true;

        if (!MatchesProcess(options, processCode, processId))
            return false;

        // Match=All 不走流程白名单；非空 ProcessIds 仍按名单收窄，便于门面 SetScopeDefaults 继承。
        if (options.Match == NextStepMatch.All
            && !FlowCapabilityMatch.MatchesOptionalList(options.ProcessIds, processId))
            return false;

        if (!MatchesActivity(options.ActivityCodes, activityCode))
            return false;

        if (!FlowCapabilityMatch.MatchesOptionalList(options.BizChannels, bizChannel))
            return false;

        if (!FlowCapabilityMatch.MatchesOptionalList(options.BizTypes, bizType))
            return false;

        if (!FlowCapabilityMatch.MatchesOptionalList(options.GroupCodes, groupCode))
            return false;

        if (!FlowCapabilityMatch.MatchesOptionalList(options.AppTypes, appType))
            return false;

        return true;
    }

    static bool MatchesProcess(NextStepRouteOptions options, string processCode, string processId)
    {
        if (options.Match == NextStepMatch.All)
            return true;

        var hasCodes = options.ProcessCodes?.Length > 0;
        var hasIds = options.ProcessIds?.Length > 0;
        var hasPatterns = options.ProcessCodePatterns?.Length > 0;
        // 仅挂 Biz*/GroupCodes/AppTypes、无流程维时视同流程维放行
        var hasBizOrDef = FlowCapabilityMatch.HasBizOrDefinitionFilter(
            options.BizChannels, options.BizTypes, options.GroupCodes, options.AppTypes);
        if (!hasCodes && !hasIds && !hasPatterns)
            return hasBizOrDef;

        if (hasCodes
            && !string.IsNullOrEmpty(processCode)
            && options.ProcessCodes.Contains(processCode, StringComparer.OrdinalIgnoreCase))
            return true;

        if (hasIds
            && !string.IsNullOrEmpty(processId)
            && options.ProcessIds.Contains(processId, StringComparer.OrdinalIgnoreCase))
            return true;

        if (hasPatterns && !string.IsNullOrEmpty(processCode))
        {
            foreach (var pattern in options.ProcessCodePatterns)
            {
                if (string.IsNullOrEmpty(pattern))
                    continue;
                try
                {
                    if (Regex.IsMatch(processCode, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                        return true;
                }
                catch (ArgumentException)
                {
                    // 非法正则：不命中该 pattern
                }
            }
        }

        return false;
    }

    static bool MatchesActivity(string[] activityCodes, string activityCode)
    {
        if (activityCodes == null || activityCodes.Length == 0)
            return true;
        if (string.IsNullOrEmpty(activityCode))
            return false;
        return activityCodes.Contains(activityCode, StringComparer.OrdinalIgnoreCase);
    }
}
