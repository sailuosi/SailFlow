using System;

namespace sailflow.AI.Entity
{
    /// <summary>
    /// 多轮 RAG 上下文中的单条历史消息（角色 + 正文）。
    /// </summary>
    public class ChatHistoryMessage
    {
        /// <summary>角色。</summary>
        public string Role { get; set; }
        /// <summary>正文。</summary>
        public string Content { get; set; }
    }
}
