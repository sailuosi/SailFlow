using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using sailflow.AI;
using sailflow.AI.Configuration;
using sailflow.AI.Entity;
using sailflow.AI.Implementation;
using sailflow.utils;
using sailflow.hosting;
using sailflow.data;

namespace sailflow.AI.Service
{
    /// <summary>
    /// 多轮 RAG 节点服务：封装 memory_turns 与历史消息列表，
    /// 与通用 AI 服务分离；组装带上下文的请求并调用模型。
    /// </summary>
    public class RagMultiTurnService
    {
        public RagMultiTurnService(SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
        }

        private readonly SailClient Sail;

        /// <summary>
        /// 调用模型：使用 axConfig 的 memory_turns，把历史与当前轮合并后发送。
        /// </summary>
        /// <param name="axConfig">AI 节点配置（含 memory_turns，默认 10）</param>
        /// <param name="mediaFileList">当前轮输入（如 user_message 及其它变量）</param>
        /// <param name="history">历史消息（每条含角色与正文，由调用方从 chat_history 等反序列化）</param>
        /// <returns>模型回复文本</returns>
        public async Task<string> InvokeWithHistoryAsync(
            AiActivityConfigEntity axConfig,
            IList<MultiMediaFile> mediaFileList,
            IList<ChatHistoryMessage> historyChatMessageList)
        {
            if (axConfig == null)
                throw new ArgumentNullException(nameof(axConfig));
            if (string.IsNullOrWhiteSpace(axConfig.ProcessId) || string.IsNullOrWhiteSpace(axConfig.Version) || string.IsNullOrWhiteSpace(axConfig.ActivityId))
                throw new InvalidOperationException("ProcessId, Version, and ActivityId are required in AxConfig");
            if (!!string.IsNullOrWhiteSpace(axConfig.ModelProviderId))
                throw new InvalidOperationException("ModelProviderId is not set in AxConfig");

            var modelProviderManager = new AiModelProviderManager(Sail);
            var modelProvider = modelProviderManager.GetById(axConfig.ModelProviderId);
            if (modelProvider == null)
                throw new InvalidOperationException($"AIModelProvider not found for ModelProviderId: {axConfig.ModelProviderId}");
            if (!modelProvider.IsActive)
                throw new InvalidOperationException("AIModelProvider is not active");
            if (string.IsNullOrWhiteSpace(modelProvider.BaseUrl) || string.IsNullOrWhiteSpace(modelProvider.ApiKey))
                throw new InvalidOperationException("BaseUrl and ApiKey are required in AIModelProvider");
            if (string.IsNullOrWhiteSpace(axConfig.ModelName))
                throw new InvalidOperationException("ModelName is not set in AxConfig");

            var baseUrl = modelProvider.BaseUrl.TrimEnd('/');
            var decryptedApiKey = ApiKeyCryptoHelper.Decrypt(modelProvider.ApiKey, modelProvider.ApiUUID);
            var serviceType = EnumHelper.TryParseEnum<AiServiceTypeEnum>(axConfig.ServiceType);
            var systemPrompt = axConfig.SystemPrompt;
            var userMessage = axConfig.UserMessage ?? string.Empty;
            var memoryTurns = axConfig.MemoryTurns > 0 ? axConfig.MemoryTurns : 10;

            var messages = await LlmChatMessageBuilder.BuildChatMessageContentAsync(
                serviceType,
                mediaFileList,
                systemPrompt,
                userMessage,
                axConfig,
                historyChatMessageList,
                memoryTurns,
                Sail);

            var aiLlmService = AiLlmServiceFactory.CreateLargeModelServcie(modelProvider.ModelProvider);
            var response = await aiLlmService.InvokeAIChatServiceWithMessagesAsync(baseUrl, decryptedApiKey, messages, axConfig);

            if (response?.Status == 1 && response.Entity != null)
                return response.Entity.Content ?? string.Empty;
            return string.Empty;
        }
    }
}
