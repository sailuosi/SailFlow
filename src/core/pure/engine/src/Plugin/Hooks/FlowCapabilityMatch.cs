using System;
using System.Linq;

namespace sailflow.hooks
{
    internal static class FlowCapabilityMatch
    {
        internal static bool MatchesProcess(
            HookMatch match,
            string[] processCodes,
            string[] processIds,
            string processCode,
            string processId,
            bool allowProcessPassWhenNoProcessFilter = false)
        {
            if (match == HookMatch.All)
                return true;

            var hasFilter = (processCodes?.Length ?? 0) > 0 || (processIds?.Length ?? 0) > 0;
            if (!hasFilter)
                return allowProcessPassWhenNoProcessFilter;

            if (processCodes?.Length > 0
                && !string.IsNullOrEmpty(processCode)
                && processCodes.Contains(processCode, StringComparer.OrdinalIgnoreCase))
                return true;

            if (processIds?.Length > 0
                && !string.IsNullOrEmpty(processId)
                && processIds.Contains(processId, StringComparer.OrdinalIgnoreCase))
                return true;

            return false;
        }

        /// <summary>仅挂 Biz*/GroupCodes/AppTypes、无流程维时流程维放行。</summary>
        internal static bool HasBizOrDefinitionFilter(
            string[] bizChannels,
            string[] bizTypes,
            string[] groupCodes = null,
            string[] appTypes = null) =>
            (bizChannels?.Length > 0)
            || (bizTypes?.Length > 0)
            || (groupCodes?.Length > 0)
            || (appTypes?.Length > 0);

        internal static bool MatchesActivity(string[] activityCodes, string activityCode)
        {
            if (activityCodes == null || activityCodes.Length == 0)
                return true;
            if (string.IsNullOrEmpty(activityCode))
                return false;
            return activityCodes.Contains(activityCode, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>空名单=不限；有名单则值须非空且命中。</summary>
        internal static bool MatchesOptionalList(string[] allowed, string value)
        {
            if (allowed == null || allowed.Length == 0)
                return true;
            if (string.IsNullOrEmpty(value))
                return false;
            return allowed.Contains(value, StringComparer.OrdinalIgnoreCase);
        }
    }
}
