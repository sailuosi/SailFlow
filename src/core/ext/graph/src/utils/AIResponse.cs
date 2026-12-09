using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// AI 调用简易响应：正文与状态码。
    /// </summary>
    public class AIResponse
    {
        /// <summary>响应正文。</summary>
        public string Content { get; set; }
        /// <summary>状态码。</summary>
        public string StatusCode { get; set; }
    }
}
