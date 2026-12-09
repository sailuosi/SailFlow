using sailflow.events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.plugin
{
    /// <summary>
    /// 外部服务基类：先注入 <see cref="IEventService"/>，再调用抽象 <see cref="Execute"/>。
    /// </summary>
    public abstract class ExternalServiceBase : IExecutable
    {
        #region Property and abstract method
        /// <summary>动态变量袋（节点扩展参数等）。</summary>
        public IDictionary<string, string> DynamicVariables { get; set; }
        /// <summary>当前事件/委托执行上下文。</summary>
        protected IEventService EventService { get; set; }
        /// <summary>子类实现的实际业务执行体。</summary>
        public abstract void Execute();
        #endregion

        /// <summary>
        /// 设置委托服务
        /// </summary>
        /// <param name="eventService">委托服务</param>
        public void Executable(IEventService eventService)
        {
            EventService = eventService;
            Execute();
        }

    }
}
