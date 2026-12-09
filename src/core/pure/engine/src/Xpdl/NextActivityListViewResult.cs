using System;
using System.Collections.Generic;
using System.Text;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 下一步活动树结果
    /// </summary>
    public class NextActivityListViewResult
    {
        /// <summary>
        /// 获取或设置 Message。
        /// </summary>
        public string Message { get; set; }
        /// <summary>
        /// 获取或设置 StepList。
        /// </summary>
        public IList<NodeView> StepList { get; set; }
    }
}
