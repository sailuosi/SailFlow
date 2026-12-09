using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// XML 文件定义异常类
    /// </summary>
    public class XmlDefinitionException : System.ApplicationException
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="message"></param>
        public XmlDefinitionException(string message)
            : base(message)
        {

        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="message"></param>
        /// <param name="ex"></param>
        public XmlDefinitionException(string message, System.Exception ex)
            : base(message, ex)
        {

        }
    }
}
