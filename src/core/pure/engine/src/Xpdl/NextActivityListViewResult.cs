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
        public string Message { get; set; }
        public IList<NodeView> StepList { get; set; }
    }
}
