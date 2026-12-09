using System;
using System.Collections.Generic;
using System.Text;

namespace sailflow.xml
{
    /// <summary>
    /// 流程模板类型
    /// </summary>
    public enum ProcessTemplateType
    {
        /// <summary>
        /// 空白
        /// </summary>
        Blank = 0,

        /// <summary>
        /// 默认
        /// </summary>
        Default = 1,

        /// <summary>
        /// 简单
        /// </summary>
        STD_Simple = 2,

        /// <summary>
        /// 顺序
        /// </summary>
        Sequence = 3,

        /// <summary>
        /// 并行网关
        /// </summary>
        Parallel = 4,

        /// <summary>
        /// 多实例
        /// </summary>
        MultipleInstance = 5,

        /// <summary>
        /// 并行拆分多实例容器
        /// </summary>
        AndSplitMI = 6,

        /// <summary>
        /// 子流程
        /// </summary>
        SubProcess = 7,

        /// <summary>
        /// 复杂模式
        /// </summary>
        Complex = 11,

        /// <summary>
        /// 条件
        /// </summary>
        Conditional = 13,

        /// <summary>
        /// 流程修订
        /// </summary>
        ProcessModify = 15,

        /// <summary>
        /// 运行流程
        /// </summary>
        RunProcess = 17,
    }
}
