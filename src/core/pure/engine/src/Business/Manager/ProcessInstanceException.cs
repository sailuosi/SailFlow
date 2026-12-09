using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.data
{
    /// <summary>
    /// 流程实例相关异常。
    /// </summary>
    public class ProcessInstanceException : System.ApplicationException
    {
        /// <summary>使用消息构造。</summary>
        public ProcessInstanceException(string message)
            : base(message)
        {
        }

        /// <summary>使用消息与内部异常构造。</summary>
        public ProcessInstanceException(string message, Exception ex) : base(message, ex)
        {

        }
    }
}
