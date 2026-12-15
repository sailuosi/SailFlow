using sailflow.hosting;
using sailflow.events;
using sailflow.hooks;
using SleveenAdmin.Sailflow.Service;

namespace SleveenAdmin.Sailflow.Hooks;

/// <summary>请假样例 Status Hook：完成/驳回/关闭回写（遗留；默认宿主改挂 UseApprovalBusiness）。</summary>
public static class SailLeaveStatusHookExtensions
{
    const string FeatureName = "sleveen.demo.leave.status";

    /// <summary>
    /// 构建期注册：PostBuild 时挂 <see cref="SailLeaveStatusHook"/>（Sync）。
    /// </summary>
    public static SailClientBuilder UseLeaveStatusHook(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureName,
            Phase = SailFeaturePhase.PostBuild,
            Order = 190,
            PostBuild = (client, _) => Register(client)
        });

        return builder;
    }

    /// <summary>已构建 Client 上补挂。</summary>
    public static SailClient useLeaveStatusHook(this SailClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        Register(client);
        return client;
    }

    static void Register(SailClient client)
    {
        var leave = new SailLeaveService(client);

        client.addHook(new SailLeaveStatusHook(leave), o =>
        {
            o.Match = HookMatch.All;
            o.Mode = HookMode.Sync;
            o.Events =
            [
                EventFireTypeEnum.OnProcessCompleted,
                EventFireTypeEnum.OnProcessRejected,
                EventFireTypeEnum.OnProcessClosed
            ];
        });
    }
}