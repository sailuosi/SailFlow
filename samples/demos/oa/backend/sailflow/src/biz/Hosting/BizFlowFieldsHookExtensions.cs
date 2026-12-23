using sailflow.events;
using sailflow.hooks;
using sailflow.hosting;

namespace SleveenAdmin.Sailflow.Biz.Hosting;

public static class BizFlowFieldsHookExtensions
{
    const string FeatureName = "oa.biz.flow.fields";

    public static SailClientBuilder UseBizFlowFieldsHook(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureName,
            Phase = SailFeaturePhase.PostBuild,
            Order = 195,
            PostBuild = (client, _) => Register(client)
        });
        return builder;
    }

    static void Register(SailClient client)
    {
        client.addHook(new BizFlowFieldsHook(client), o =>
        {
            o.Match = HookMatch.All;
            o.Mode = HookMode.Sync;
            o.Events =
            [
                EventFireTypeEnum.OnTaskCreated,
                EventFireTypeEnum.OnTaskReopened,
                EventFireTypeEnum.OnTaskCancelled,
                EventFireTypeEnum.OnTaskEntrusted,
                EventFireTypeEnum.OnActivityReady,
                EventFireTypeEnum.OnProcessContinued,
                EventFireTypeEnum.OnProcessCompleted,
                EventFireTypeEnum.OnProcessRejected,
                EventFireTypeEnum.OnProcessClosed,
                EventFireTypeEnum.OnProcessCanceled,
                EventFireTypeEnum.OnProcessDiscarded,
                EventFireTypeEnum.OnProcessTerminated,
                EventFireTypeEnum.OnProcessReversed,
                EventFireTypeEnum.OnProcessJumped,
                EventFireTypeEnum.OnProcessResent
            ];
        });
    }
}
