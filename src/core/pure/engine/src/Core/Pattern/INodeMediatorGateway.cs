using sailflow.data;
using sailflow.xml;

namespace sailflow.run;
/// <summary>
/// B · 网关 Mediator 执行表面（工厂 Create 产物）：Split/Join 等网关节点的设计活动与运行实例袋。
/// </summary>
public interface INodeMediatorGateway
{
    /// <summary>网关设计活动。</summary>
    Activity GatewayActivity { get; }

    /// <summary>当前网关活动实例（Join 等待期间可复用同一 Running 实例）。</summary>
    ActivityInstanceEntity GatewayActivityInstance { get; set; }
}
