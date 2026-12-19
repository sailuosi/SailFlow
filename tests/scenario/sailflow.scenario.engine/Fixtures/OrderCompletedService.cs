using sailflow.plugin;
using sailflow.utils;

namespace sailflow.hub.External;

/// <summary>
/// S68 LocalService 场景夹具：与 demos/hooks 样例同名，源码落在场景 Host 内，随程序集加载，无需 Plugins 拷贝。
/// </summary>
public sealed class OrderCompletedService : ExternalServiceBase, IExternalService
{
    public override void Execute()
    {
        if (EventService != null)
        {
            _ = EventService.GetProcessInstanceId();
            EventService.SaveVariable(ProcessVariableScopeEnum.Process, "price", "1000");
        }
    }
}
