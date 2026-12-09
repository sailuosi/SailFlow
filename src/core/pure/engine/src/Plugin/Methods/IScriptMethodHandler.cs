using sailflow.events;
using sailflow.xml;

namespace sailflow.lanes
{
    /// <summary>
    /// BPMN Script 节点方法处理器：按 <see cref="ScriptMethodEnum"/> 注册（与连线条件 <see cref="sailflow.nextStep.IConditionEvaluator"/> 分轨）。
    /// </summary>
    public interface IScriptMethodHandler
    {
        /// <summary>本处理器对应的 Script 方法枚举。</summary>
        ScriptMethodEnum Method { get; }

        /// <summary>在事件上下文中执行脚本。</summary>
        void Execute(ScriptDetail script, IEventService eventService);
    }
}
