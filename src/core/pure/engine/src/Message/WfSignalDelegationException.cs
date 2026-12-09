using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.signal
{
    /// <summary>
    /// 信号委托异常
    /// </summary>
    public class WfSignalDelegationException : ApplicationException
    {
        /// <summary>
        /// 初始化 WfSignalDelegationException 的新实例。
        /// </summary>
        public WfSignalDelegationException(string message)
            : base(message)
        {

        }

        /// <summary>
        /// 初始化 WfSignalDelegationException 的新实例。
        /// </summary>
        public WfSignalDelegationException(string message, Exception ex)
            : base(message, ex)
        {

        }
    }
}
