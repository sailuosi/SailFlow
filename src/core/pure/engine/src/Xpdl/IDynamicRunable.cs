using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 动态可运行
    /// </summary>
    internal interface IDynamicRunable
    {
        /// <summary>
        /// 调用方法
        /// </summary>
        object InvokeMethod(TaskImplementDetail implementation, object[] userParameters);
    }
}
