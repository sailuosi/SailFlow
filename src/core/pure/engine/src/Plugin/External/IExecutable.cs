using sailflow.events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.plugin
{
    /// <summary>
    /// 可注入事件上下文后执行的外部逻辑入口（Service/Action 等委托实现）。
    /// </summary>
    public interface IExecutable
    {
        /// <summary>注入 <paramref name="eventService"/> 后执行业务体。</summary>
        void Executable(IEventService eventService);
    }
}
