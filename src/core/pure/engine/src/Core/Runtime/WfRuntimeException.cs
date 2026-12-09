using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// 流程运行时异常类
    /// </summary>
    public class WfRuntimeException : System.ApplicationException
    {
        /// <summary>
        /// 初始化 WfRuntimeException 的新实例。
        /// </summary>
        public WfRuntimeException(string message)
            : base(message)
        {

        }

        /// <summary>
        /// 初始化 WfRuntimeException 的新实例。
        /// </summary>
        public WfRuntimeException(string message, System.Exception ex)
            : base(message, ex)
        {

        }
    }
}
