using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.events
{
    /// <summary>
    /// 事件作用域类型
    /// </summary>
    public enum EventScopeTypeEnum
    {
        /// <summary>
        /// 流程级别
        /// </summary>
        Process = 1,

        /// <summary>
        /// 活动级别
        /// </summary>
        Activity = 2
    }
}
