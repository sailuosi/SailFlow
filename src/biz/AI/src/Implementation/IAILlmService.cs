using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.AI.Entity;
using sailflow.hosting;
using sailflow.data;

namespace sailflow.AI.Implementation
{
    /// <summary>
    /// LLM 调用服务：按活动配置/消息列表调用大模型，并支持连通性测试。
    /// </summary>
    public interface IAiLlmService
    {
        /// <summary>按多媒体列表与活动配置调用聊天服务。</summary>
        Task<ResponseResult<AIResponse>> InvokeAIChatServiceAsync(string baseUrl,
            string apiKey,
            IList<MultiMediaFile> mediaFileList,
            AiActivityConfigEntity axConfig,
            SailClient sail = null);

        /// <summary>
        /// 使用预构建消息列表调用 LLM（多轮 RAG 等场景）。
        /// </summary>
        Task<ResponseResult<AIResponse>> InvokeAIChatServiceWithMessagesAsync(string baseUrl,
            string apiKey,
            IList<CustomApiMessage> messages,
            AiActivityConfigEntity axConfig);

        /// <summary>测试模型连通性，返回诊断文本。</summary>
        Task<string> TestConnectionAsync(string baseUrl, string apiKey, string modelName);
    }
}
