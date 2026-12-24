using sailflow.assignee;
using sailflow.nextStep;
using sailflow.utils;

namespace sailflow.scenario.engine;

/// <summary>S120：按流程码把高管岗标 Disabled，预览仍可见，发送应裁掉。</summary>
sealed class ScenarioHideCeoFilter : INextStepFilter
{
    public bool IsMatch(NextStepRouteContext ctx) => true;

    public void Filter(NextStepRouteContext ctx, NextStepCandidateList candidates)
    {
        if (candidates?.Items == null)
            return;
        foreach (var c in candidates.Items)
        {
            if (!string.Equals(c.ActivityId, "UserTask_Ceo", StringComparison.OrdinalIgnoreCase))
                continue;
            c.Disabled = true;
            if (string.IsNullOrEmpty(c.ReasonCode))
                c.ReasonCode = "ScenarioHideCeo";
        }
    }
}

/// <summary>S128：仅 S128 流程去掉 u-drop，保留其余办理人。</summary>
sealed class ScenarioDropUserFilter : IAssigneeResolveFilter
{
    public const string ProcessId = "b1e0e001-5eed-4000-8000-000000000128";

    public void Apply(AssigneeFilterContext ctx)
    {
        var processId = ctx.Request?.ProcessId ?? ctx.Request?.Context?.ProcessId;
        if (!ProcessIdEquals(processId, ProcessId))
            return;
        if (ctx.Performers == null || ctx.Performers.Count == 0)
            return;

        var next = new PerformerList();
        foreach (var p in ctx.Performers)
        {
            if (p == null)
                continue;
            if (string.Equals(p.UserId, "u-drop", StringComparison.OrdinalIgnoreCase))
                continue;
            next.Add(p);
        }

        ctx.Performers = next;
        if (string.Equals(ctx.Source, PerformerSources.Specific, StringComparison.OrdinalIgnoreCase))
            ctx.RewroteSpecific = true;
    }

    static bool ProcessIdEquals(string? actual, string expected)
    {
        if (string.IsNullOrWhiteSpace(actual))
            return false;
        if (string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            return true;
        var a = actual.Replace("-", "", StringComparison.Ordinal);
        var b = expected.Replace("-", "", StringComparison.Ordinal);
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
