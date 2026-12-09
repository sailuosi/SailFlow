using sailflow.events;
using sailflow.xml;
using ActionEntity = sailflow.xml.Action;

namespace sailflow.lanes
{
    /// <summary>
    /// BPMN Action 节点方法处理器：按 <see cref="ActionMethodEnum"/> 注册，节点进入时执行。
    /// </summary>
    public interface IActionMethodHandler
    {
        /// <summary>本处理器对应的 Action 方法枚举。</summary>
        ActionMethodEnum Method { get; }

        /// <summary>在事件上下文中执行 Action。</summary>
        void Execute(ActionEntity action, IEventService eventService);
    }
}
