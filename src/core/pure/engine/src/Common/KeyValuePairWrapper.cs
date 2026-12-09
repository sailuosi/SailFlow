using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// Web API 键值对包装
    /// </summary>
    public class KeyValuePairWrapper
    {
        /// <summary>
        /// 活动 Id
        /// </summary>
        public string ActivityId { get; set; }

        /// <summary>
        /// 执行者列表
        /// </summary>
        public PerformerList PerformerList { get; set; }

        /// <summary>
        /// 供绑定使用的默认构造函数。
        /// </summary>
        public KeyValuePairWrapper() { }

        /// <summary>
        /// 按活动 Id 与执行者列表构造的便捷构造函数。
        /// </summary>
        public KeyValuePairWrapper(string activityId, PerformerList performerList)
        {
            ActivityId = activityId;
            PerformerList = performerList;
        }
    }
}
