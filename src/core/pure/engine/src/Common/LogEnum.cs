using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// 日志事件类型
    /// </summary>
    public enum LogEventType
    {
        /// <summary>
        /// 警告
        /// </summary>
        Warnning = 0,

        /// <summary>
        /// 异常
        /// </summary>
        Exception = 1,

        /// <summary>
        /// 错误
        /// </summary>
        Error = 2,
    }

    /// <summary>
    /// 日志优先级
    /// </summary>
    public enum LogPriority
    {
        /// <summary>
        /// 紧急
        /// </summary>
        Emergency = 0,

        /// <summary>
        /// 高
        /// </summary>
        High = 1,

        /// <summary>
        /// 普通
        /// </summary>
        Normal = 2,

        /// <summary>
        /// 低
        /// </summary>
        Low = 3
    }
}
