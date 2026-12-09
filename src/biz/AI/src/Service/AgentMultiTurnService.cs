using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using sailflow.AI.Agent;
using sailflow.AI.Configuration;
using sailflow.AI.Entity;
using sailflow.utils;
using sailflow.hosting;
using sailflow.data;

namespace sailflow.AI.Service
{
    /// <summary>
    /// Agent 类型 AI 节点：执行完整 ReAct 循环（推理 → 行动 → 观察）。
    /// 步骤：按 axConfig.ActivityId 从 AgentToolRegistry 解析工具；用流程变量（mediaFileList）构建 AgentContext；
    /// 按模型提供方配置创建 OpenAIToolCallLlmClient；经内联 AgentNode 跑 ReAct；返回最终文本。
    /// 活动未登记工具时，回落到 <see cref="LlmMultiTurnService"/> 的普通 LLM 调用。
    /// </summary>
    public class AgentMultiTurnService
    {
        private readonly SailClient Sail;
        private readonly LlmMultiTurnService _llmMultiTurn;

        public AgentMultiTurnService(SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            _llmMultiTurn = new LlmMultiTurnService(Sail);
        }

        /// <summary>
        /// Agent 节点主入口，由工作流活动执行器调用。
        /// </summary>
        public async Task<string> InvokeWithHistoryAsync(
            AiActivityConfigEntity   axConfig,
            IList<MultiMediaFile>    mediaFileList,
            IList<ChatHistoryMessage> historyChatMessageList,
            CancellationToken        ct = default)
        {
            if (axConfig == null)
                throw new ArgumentNullException(nameof(axConfig));

            // Check whether tools are registered for this activity
            if (!AgentToolRegistry.Global.TryGetTools(axConfig.ActivityId, out var tools)
                || tools == null || tools.Count == 0)
            {
                Console.WriteLine($"[AgentMultiTurnService] No tools registered for activity '{axConfig.ActivityId}'. Falling back to plain LLM.");
                return await _llmMultiTurn.InvokeWithHistoryAsync(axConfig, mediaFileList, historyChatMessageList);
            }

            // Resolve model provider
            if (!!string.IsNullOrWhiteSpace(axConfig.ModelProviderId))
                throw new InvalidOperationException($"ModelProviderId is not set for ActivityId={axConfig.ActivityId}");

            var modelProviderManager = new AiModelProviderManager(Sail);
            var modelProvider        = modelProviderManager.GetById(axConfig.ModelProviderId);

            if (modelProvider == null)
                throw new InvalidOperationException($"AIModelProvider not found for id={axConfig.ModelProviderId}");
            if (!modelProvider.IsActive)
                throw new InvalidOperationException($"AIModelProvider id={axConfig.ModelProviderId} is not active");
            if (string.IsNullOrWhiteSpace(modelProvider.BaseUrl) || string.IsNullOrWhiteSpace(modelProvider.ApiKey))
                throw new InvalidOperationException("BaseUrl and ApiKey are required in AIModelProvider");

            var baseUrl       = modelProvider.BaseUrl.TrimEnd('/');
            var decryptedKey  = ApiKeyCryptoHelper.Decrypt(modelProvider.ApiKey, modelProvider.ApiUUID);

            // Build AgentContext from mediaFileList (name → content string variables)
            var variables = BuildVariables(mediaFileList);
            var ctx = new AgentContext(
                processInstanceId: axConfig.ProcessId ?? string.Empty,
                activityId:        axConfig.ActivityId,
                variables:         variables);

            // Seed user_message into the context
            EnsureUserMessage(ctx, axConfig, mediaFileList);

            // Create the LLM client
            var llmClient = new OpenAIToolCallLlmClient(baseUrl, decryptedKey, axConfig);

            // Create an inline adapter node with the registered tools and system prompt
            var agentNode = new InlineAgentNode(
                systemPrompt:       axConfig.SystemPrompt ?? string.Empty,
                tools:              tools,
                inputVariableKey:   "user_message",
                outputVariableKey:  "agent_result",
                maxIterations:      axConfig.MemoryTurns.GetValueOrDefault() > 0 ? axConfig.MemoryTurns.Value : 10);

            Console.WriteLine($"[AgentMultiTurnService] Running ReAct for activity='{axConfig.ActivityId}' tools={tools.Count}");

            var result = await agentNode.ExecuteReActAsync(ctx, llmClient, ct);

            // Record output in shared memory so downstream agents can access it
            AgentConversationMemory.RecordOutput(
                processInstanceId: axConfig.ProcessId ?? string.Empty,
                activityId:        axConfig.ActivityId,
                variableName:      "agent_result",
                value:             result ?? string.Empty);

            return result ?? string.Empty;
        }

        // ─── Static helper: register tools for an activity ────────

        /// <summary>
        /// 为活动登记工具的便捷方法，转发到 AgentToolRegistry.Global.Register。
        /// </summary>
        public static void RegisterDefaultTools(string activityId, IReadOnlyList<IAgentTool> tools)
            => AgentToolRegistry.Global.Register(activityId, tools);

        // ─── Private helpers ──────────────────────────────────────

        private static Dictionary<string, string> BuildVariables(IList<MultiMediaFile> mediaFileList)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (mediaFileList == null) return dict;

            foreach (var f in mediaFileList)
            {
                if (!string.IsNullOrWhiteSpace(f?.Name))
                    dict[f.Name] = f.Content ?? string.Empty;
            }
            return dict;
        }

        private static void EnsureUserMessage(
            AgentContext           ctx,
            AiActivityConfigEntity axConfig,
            IList<MultiMediaFile>  mediaFileList)
        {
            // Priority: first mediaFile content → axConfig.UserMessage
            if (ctx.GetVariable<string>("user_message") == null
                || ctx.GetVariable<string>("user_message") == string.Empty)
            {
                string? userMsg = null;
                if (mediaFileList != null && mediaFileList.Count > 0)
                    userMsg = mediaFileList[0]?.Content;
                if (string.IsNullOrWhiteSpace(userMsg))
                    userMsg = axConfig.UserMessage;
                if (!string.IsNullOrWhiteSpace(userMsg))
                    ctx.SetVariable("user_message", userMsg);
            }
        }

        // ─── Inline agent node (no subclass required) ─────────────

        /// <summary>
        /// 构造时即配齐的 <see cref="AgentNodeBase"/>，调用方不必为每个活动再写子类。
        /// </summary>
        private sealed class InlineAgentNode : AgentNodeBase
        {
            private readonly string                   _systemPrompt;
            private readonly IReadOnlyList<IAgentTool> _tools;
            private readonly string                   _inputKey;
            private readonly string                   _outputKey;
            private readonly int                      _maxIter;

            protected override string                   SystemPrompt      => _systemPrompt;
            protected override IReadOnlyList<IAgentTool> Tools             => _tools;
            protected override string                   InputVariableKey  => _inputKey;
            protected override string                   OutputVariableKey => _outputKey;
            protected override int                      MaxIterations     => _maxIter;

            public InlineAgentNode(
                string                   systemPrompt,
                IReadOnlyList<IAgentTool> tools,
                string                   inputVariableKey,
                string                   outputVariableKey,
                int                      maxIterations = 10)
            {
                _systemPrompt = systemPrompt;
                _tools        = tools;
                _inputKey     = inputVariableKey;
                _outputKey    = outputVariableKey;
                _maxIter      = maxIterations > 0 ? maxIterations : 10;
            }
        }
    }
}
