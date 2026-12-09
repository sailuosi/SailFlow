using sailflow.events;
using sailflow.xml;

namespace sailflow.lanes
{
    /// <summary>
    /// BPMN Service 节点方法处理器：按 <see cref="ServiceMethodEnum"/> 注册，调用外部/本地服务。
    /// </summary>
    public interface IServiceMethodHandler
    {
        /// <summary>本处理器对应的 Service 方法枚举。</summary>
        ServiceMethodEnum Method { get; }

        /// <summary>在事件上下文中执行服务调用。</summary>
        void Execute(ServiceDetail service, IEventService eventService);
    }
}
