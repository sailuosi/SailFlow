using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.signal
{
    /// <summary>
    /// 消息代理服务异常类
    /// </summary>
    public class WfMessageDelegationException : ApplicationException
    {
        /// <summary>
        /// 初始化 WfMessageDelegationException 的新实例。
        /// </summary>
        public WfMessageDelegationException(string message)
            : base(message)
        {

        }

        /// <summary>
        /// 初始化 WfMessageDelegationException 的新实例。
        /// </summary>
        public WfMessageDelegationException(string message, Exception ex)
            : base(message, ex)
        {

        }
    }
}
