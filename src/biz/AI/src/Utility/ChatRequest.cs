using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>聊天模型类型：对话或推理。</summary>
    public enum ChatModelType
    {
        /// <summary>普通对话。</summary>
        Chat = 1,
        /// <summary>推理模型。</summary>
        Reasoner = 2
    }

    /// <summary>聊天补全请求体。</summary>
    public class ChatRequest
    {
        /// <summary>模型名。</summary>
        public string Model { get; set; }
        /// <summary>消息列表。</summary>
        public ChatMessage[] Messages { get; set; }
        /// <summary>采样温度。</summary>
        public double temperature { get; set; }
        /// <summary>最大 token 数。</summary>
        public int max_tokens { get; set; }
    }

    /// <summary>单条聊天消息。</summary>
    public class ChatMessage
    {
        /// <summary>角色（user/assistant/system）。</summary>
        public string Role { get; set; }
        /// <summary>正文。</summary>
        public string Content { get; set; }
    }
}
