using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.AI.Entity
{
    /// <summary>
    /// AI 请求简易载体（用户消息）。
    /// </summary>
    public class AiRequestEntity
    {
        /// <summary>用户消息正文。</summary>
        public string Message { get; set; }
    }
}
