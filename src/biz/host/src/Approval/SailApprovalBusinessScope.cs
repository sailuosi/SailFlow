using System;
using System.Linq;
using sailflow.hooks;

namespace sailflow.biz.Approval;

/// <summary>Handler 自声明范围：空名单=不限；有名单则值须非空且命中。</summary>
internal static class SailApprovalBusinessScope
{
    public static string? ResolveBizChannel(ISailApprovalBusiness handler)
    {
        if (handler == null)
            return null;
        if (!string.IsNullOrWhiteSpace(handler.BizChannel))
            return handler.BizChannel.Trim();
#pragma warning disable CS0618
        if (!string.IsNullOrWhiteSpace(handler.FormCode))
            return handler.FormCode.Trim();
#pragma warning restore CS0618
        return null;
    }

    public static bool Matches(ISailApprovalBusiness handler, FlowHookContext ctx)
    {
        if (handler == null || ctx == null)
            return false;
        return MatchesOptionalList(handler.GroupCodes, ctx.GroupCode)
            && MatchesOptionalList(handler.AppTypes, ctx.AppType)
            && MatchesOptionalList(handler.ProcessIds, ctx.ProcessId);
    }

    public static bool MatchesOptionalList(string[]? allowed, string? value)
    {
        if (allowed == null || allowed.Length == 0)
            return true;
        if (string.IsNullOrEmpty(value))
            return false;
        return allowed.Contains(value, StringComparer.OrdinalIgnoreCase);
    }
}
