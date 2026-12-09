using System;
using System.Collections.Generic;
using System.Text;

namespace sailflow.xml
{
    /// <summary>
    /// 活动视图
    /// </summary>
    public class ActivityView
    {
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
        /// 获取或设置 ActivityType。
        /// </summary>
        public string ActivityType { get; set; }
        /// <summary>
        /// 获取或设置 TriggerType。
        /// </summary>
        public string TriggerType { get; set; }
        /// <summary>
        /// 获取或设置 MessageDirection。
        /// </summary>
        public string MessageDirection { get; set; }
        /// <summary>
        /// 获取或设置 Expression。
        /// </summary>
        public string Expression { get; set; }
    }
}
