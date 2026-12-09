using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// 流程业务数据访问异常类
    /// </summary>
    public class WorkflowException : ApplicationException
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="message"></param>
        public WorkflowException(string message)
            : base(message)
        {

        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="message"></param>
        /// <param name="ex"></param>
        public WorkflowException(string message, Exception ex)
            : base(message, ex)
        {

        }
    }
}
