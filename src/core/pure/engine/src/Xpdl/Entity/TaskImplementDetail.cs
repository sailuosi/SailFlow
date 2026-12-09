using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 任务实现明细
    /// </summary>
    public class TaskImplementDetail
    {
        /// <summary>
        /// 任务实现类型定义
        /// </summary>
        public ImplementationTypeEnum ImplementationType
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 Assembly。
        /// </summary>
        public string Assembly
        {
            get;
            set;
        }

        /// <summary>
        /// 定义 Interface 契约。
        /// </summary>
        public string Interface
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 Method。
        /// </summary>
        public string Method
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 Content。
        /// </summary>
        public string Content
        {
            get;
            set;
        }
    }
}
