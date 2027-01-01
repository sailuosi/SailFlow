using sailflow.hosting;
using sailflow.nextStep;

namespace SleveenAdmin.Sailflow.ConditionVars;

public static class SailConditionVarsHostingExtensions
{
    /// <summary>挂宿主级 NextStep Prepare（联调种子）。业务 Prepare 由审批 Handler 的 OnNextStepPrepare 登记。</summary>
    public static SailClient UseSailBizConditionPrepares(this SailClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        client.UseNextStepRoute(r =>
        {
            r.IfCondition(new DemoComplexCondPrepare(), o =>
            {
                o.Match = NextStepMatch.All;
                o.Order = 41;
            });
        });
        return client;
    }
}
