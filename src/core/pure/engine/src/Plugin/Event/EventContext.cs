using System;
using System.Collections.Generic;
using System.Text;
using sailflow.utils;

namespace sailflow.events
{
    /// <summary>
    /// 事件执行上下文
    /// </summary>
    public class EventContext
    {
        /// <summary>
        /// 获取或设置 BizPK。
        /// </summary>
        public string BizPK { get; set; }
        /// <summary>
        /// 获取或设置 ProcessId。
        /// </summary>
        public string ProcessId { get; set; }
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityInstanceId。
        /// </summary>
        public string ActivityInstanceId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityId。
        /// </summary>
        public string ActivityId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityName。
        /// </summary>
        public string ActivityName { get; set; }
        /// <summary>
        /// 获取或设置 ActivityCode。
        /// </summary>
        public string ActivityCode { get; set; }
        /// <summary>
        /// 获取或设置 ActivityResource。
        /// </summary>
        public ActivityResource ActivityResource { get; set; }
    }
}
