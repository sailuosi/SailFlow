using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 变量范围类型
    /// </summary>
    public enum ProcessVariableScopeEnum
    {
        /// <summary>
        /// 系统
        /// </summary>
        System = 1,
        /// <summary>
        /// 流程
        /// </summary>
        Process = 4,

        /// <summary>
        /// 活动
        /// </summary>
        Activity = 6,
    }
}
