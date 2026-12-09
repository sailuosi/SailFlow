using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 工作项类型
    /// </summary>
    public enum WorkItemTypeEnum
    {
        /// <summary>
        /// 非工作项（开始、结束、网关、中间事件节点）
        /// </summary>
        NonWorkItem = 0,

        /// <summary>
        /// 工作项（人工任务、多实例节点）
        /// </summary>
        IsWorkItem = 1
    }
}
