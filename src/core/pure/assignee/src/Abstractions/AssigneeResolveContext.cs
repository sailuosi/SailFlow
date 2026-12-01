using sailflow.assignee;
using sailflow.utils;

namespace sailflow.assignee;

public class AssigneeResolveContext
{
    public AssigneeInvokeRequest Request { get; set; } = null!;
    public ConfigPair Config { get; set; } = null!;

    public string ActivityId => Request.ActivityId;
    public FlowCommandContext? Context => Request.Context;
    public IDictionary<string, PerformerList>? NextActivityPerformers => Request.NextActivityPerformers;
}
