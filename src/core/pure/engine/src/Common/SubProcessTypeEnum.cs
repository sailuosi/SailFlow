using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 子流程类型
    /// </summary>
    public enum SubProcessTypeEnum
    {
        /// <summary>
        /// 无
        /// </summary>
        None = 0,

        /// <summary>
        /// 嵌入式类型
        /// </summary>
        Nested = 1,

        /// <summary>
        /// 外部引用类型
        /// </summary>
        Referenced = 2
    }
}
