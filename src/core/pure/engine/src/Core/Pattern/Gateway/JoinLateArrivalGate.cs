using System;
using System.Text.Json;
using mooSQL.data;
using sailflow.data;
using sailflow.xml;

namespace sailflow.run;

/// <summary>
/// 汇聚已离开后迟到令牌门闸：无 Pending 且已有 Completed Join AI 时按
/// <c>sf:joinLeave@params.lateArrival</c> 决定 Reenter / Ignore / Reject。
/// </summary>
internal static class JoinLateArrivalGate
{
    public const string PolicyReenter = "Reenter";
    public const string PolicyIgnore = "Ignore";
    public const string PolicyReject = "Reject";
    public const string ReasonJoinAlreadyLeft = "JoinAlreadyLeft";
    public const string ReasonBadLateArrival = "BadLateArrival";

    internal enum LateArrivalAction
    {
        AllowCreate = 0,
        Ignore = 1,
        Reject = 2
    }

    /// <summary>
    /// 纯判定：无 Pending 场景下，结合是否已有 Completed 与 lateArrival 策略。
    /// </summary>
    internal static LateArrivalAction ResolveAction(string joinLeaveParamsJson, bool hasCompletedJoin)
    {
        if (!hasCompletedJoin)
            return LateArrivalAction.AllowCreate;

        var policy = ParsePolicy(joinLeaveParamsJson);
        if (string.Equals(policy, PolicyIgnore, StringComparison.OrdinalIgnoreCase))
            return LateArrivalAction.Ignore;
        if (string.Equals(policy, PolicyReject, StringComparison.OrdinalIgnoreCase))
            return LateArrivalAction.Reject;
        return LateArrivalAction.AllowCreate;
    }

    /// <summary>
    /// 无 Pending、准备新建 Join AI 时调用。
    /// 返回 null = 允许创建（首波或 Reenter）；Ignore 返回 FallBehind；
    /// Reject 返回 Failed（Message 含 ReasonJoinAlreadyLeft），由 Mediator 映射 Feedback 后抛 <c>WfRuntimeException</c>。
    /// </summary>
    internal static NodeAutoExecutedResult TryBlockCreate(
        Activity joinActivity,
        IActivityInstanceManager activityInstanceManager,
        SQLBuilder kit,
        string processInstanceId,
        ActivityInstanceEntity fromActivityInstance)
    {
        if (activityInstanceManager == null)
            throw new ArgumentNullException(nameof(activityInstanceManager));
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            throw new ArgumentException("processInstanceId is required.", nameof(processInstanceId));
        if (joinActivity == null || string.IsNullOrWhiteSpace(joinActivity.ActivityId))
            return null;

        var hasCompleted = HasCompletedJoin(
            activityInstanceManager, kit, processInstanceId, joinActivity.ActivityId);
        var action = ResolveAction(joinActivity.JoinLeaveParams, hasCompleted);
        return ApplyAction(action, () =>
            MarkBranchCannotRenew(activityInstanceManager, kit, fromActivityInstance));
    }

    /// <summary>
    /// 执行迟到策略副作用判定：Allow→null；Ignore→FallBehind；Reject→Failed（含 ReasonJoinAlreadyLeft）。
    /// </summary>
    internal static NodeAutoExecutedResult ApplyAction(LateArrivalAction action, System.Action onIgnore)
    {
        if (action == LateArrivalAction.AllowCreate)
            return null;

        if (action == LateArrivalAction.Ignore)
        {
            onIgnore?.Invoke();
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(
                NodeAutoExecutedStatus.FallBehindOfXOrJoin);
        }

        var failed = NodeAutoExecutedResult.CreateGatewayExecutedResult(
            NodeAutoExecutedStatus.Failed);
        failed.Message = "汇聚节点已离开，不能再提交本分支。 ReasonCode=" + ReasonJoinAlreadyLeft;
        return failed;
    }

    /// <summary>解析 lateArrival；空/省略 = Reenter；非法值抛配置错误。</summary>
    internal static string ParsePolicy(string joinLeaveParamsJson)
    {
        var raw = ReadLateArrivalRaw(joinLeaveParamsJson);
        if (string.IsNullOrWhiteSpace(raw))
            return PolicyReenter;

        var trimmed = raw.Trim();
        if (string.Equals(trimmed, PolicyReenter, StringComparison.OrdinalIgnoreCase))
            return PolicyReenter;
        if (string.Equals(trimmed, PolicyIgnore, StringComparison.OrdinalIgnoreCase))
            return PolicyIgnore;
        if (string.Equals(trimmed, PolicyReject, StringComparison.OrdinalIgnoreCase))
            return PolicyReject;

        throw new WfRuntimeException(
            "Invalid lateArrival '" + trimmed + "'. Use Reenter|Ignore|Reject. ReasonCode="
            + ReasonBadLateArrival);
    }

    internal static bool HasCompletedJoin(
        IActivityInstanceManager activityInstanceManager,
        SQLBuilder kit,
        string processInstanceId,
        string activityId)
    {
        var list = activityInstanceManager.GetActivityInstanceListCompletedSimple(
            kit, processInstanceId, activityId);
        return list != null && list.Count > 0;
    }

    static string ReadLateArrivalRaw(string joinLeaveParamsJson)
    {
        if (string.IsNullOrWhiteSpace(joinLeaveParamsJson))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(joinLeaveParamsJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return null;
            if (!doc.RootElement.TryGetProperty("lateArrival", out var el)
                && !TryGetPropertyIgnoreCase(doc.RootElement, "lateArrival", out el))
                return null;
            return el.ValueKind switch
            {
                JsonValueKind.String => el.GetString(),
                JsonValueKind.Null => null,
                _ => el.ToString()
            };
        }
        catch (JsonException ex)
        {
            throw new WfRuntimeException(
                "Invalid joinLeave params JSON. ReasonCode=" + ReasonBadLateArrival,
                ex);
        }
    }

    static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    static void MarkBranchCannotRenew(
        IActivityInstanceManager activityInstanceManager,
        SQLBuilder kit,
        ActivityInstanceEntity fromActivityInstance)
    {
        if (fromActivityInstance == null
            || string.IsNullOrWhiteSpace(fromActivityInstance.ActivityInstanceId))
            return;

        fromActivityInstance.CanNotRenewInstance = 1;
        activityInstanceManager.Update(kit, new ActivityInstanceEntity
        {
            ActivityInstanceId = fromActivityInstance.ActivityInstanceId,
            CanNotRenewInstance = (byte)1
        });
    }
}
