using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// Agent 工具执行结果。
    /// </summary>
    public sealed class AgentToolResult
    {
        /// <summary>是否成功。</summary>
        public bool    Success      { get; }
        /// <summary>结果正文。</summary>
        public string  Content      { get; }
        /// <summary>失败时的错误消息。</summary>
        public string? ErrorMessage { get; }

        public AgentToolResult(bool success, string content, string? errorMessage = null)
        {
            Success      = success;
            Content      = content ?? string.Empty;
            ErrorMessage = errorMessage;
        }
    }

    /// <summary>
    /// ReAct 会话中的单条消息。Role：user / assistant / tool。
    /// </summary>
    public sealed class AgentMessage
    {
        /// <summary>角色。</summary>
        public string  Role       { get; }
        /// <summary>正文。</summary>
        public string  Content    { get; }
        /// <summary>工具调用 Id（tool 消息时）。</summary>
        public string? ToolCallId { get; }
        /// <summary>工具名（tool 消息时）。</summary>
        public string? ToolName   { get; }
        /// <summary>助手消息携带的并行工具调用列表（可空）。</summary>
        public IReadOnlyList<ToolCallRequest>? BatchToolCalls { get; }

        public AgentMessage(
            string  role,
            string  content,
            string? toolCallId = null,
            string? toolName   = null)
        {
            Role       = role;
            Content    = content ?? string.Empty;
            ToolCallId = toolCallId;
            ToolName   = toolName;
        }

        /// <summary>创建携带多个并行工具调用的助手消息。</summary>
        public AgentMessage(string role, IReadOnlyList<ToolCallRequest> batchToolCalls)
        {
            Role           = role;
            Content        = string.Empty;
            BatchToolCalls = batchToolCalls;
        }
    }

    /// <summary>
    /// LLM 返回的一次工具调用请求。
    /// </summary>
    public sealed class ToolCallRequest
    {
        /// <summary>调用 Id。</summary>
        public string     Id       { get; }
        /// <summary>工具名。</summary>
        public string     ToolName { get; }
        /// <summary>参数 JSON 对象。</summary>
        public JsonObject Args     { get; }

        public ToolCallRequest(string id, string toolName, JsonObject args)
        {
            Id       = id;
            ToolName = toolName;
            Args     = args;
        }
    }

    /// <summary>
    /// 一次 LLM 补全响应：最终文本，或一个/多个并行工具调用。
    /// </summary>
    public sealed class LlmToolResponse
    {
        /// <summary>是否为工具调用响应。</summary>
        public bool IsToolCall  { get; }
        /// <summary>最终文本（非工具调用时）。</summary>
        public string? TextContent { get; }
        /// <summary>本响应请求的全部工具调用（并行时可多于 1）。</summary>
        public IReadOnlyList<ToolCallRequest> ToolCalls { get; }
        /// <summary>首个工具调用（单调用场景便捷访问）。</summary>
        public ToolCallRequest? ToolCall => ToolCalls.Count > 0 ? ToolCalls[0] : null;

        /// <summary>单工具调用或无工具调用（兼容构造）。</summary>
        public LlmToolResponse(bool isToolCall, string? textContent, ToolCallRequest? toolCall = null)
        {
            IsToolCall  = isToolCall;
            TextContent = textContent;
            ToolCalls   = toolCall != null
                ? new[] { toolCall }
                : Array.Empty<ToolCallRequest>();
        }

        /// <summary>多个并行工具调用。</summary>
        public LlmToolResponse(bool isToolCall, string? textContent, IReadOnlyList<ToolCallRequest> toolCalls)
        {
            IsToolCall  = isToolCall;
            TextContent = textContent;
            ToolCalls   = toolCalls ?? Array.Empty<ToolCallRequest>();
        }
    }

    /// <summary>
    /// Agent 工具统一契约（FunctionCalling / MCP 等实现本接口）。
    /// </summary>
    public interface IAgentTool
    {
        /// <summary>工具唯一名（LLM 请求调用时使用）。</summary>
        string     Name        { get; }

        /// <summary>工具说明（供人/LLM 阅读）。</summary>
        string     Description { get; }

        /// <summary>入参 JSON Schema。</summary>
        JsonObject InputSchema { get; }

        /// <summary>按参数执行工具。</summary>
        Task<AgentToolResult> ExecuteAsync(JsonObject args, CancellationToken ct = default);
    }

    /// <summary>
    /// LLM 客户端契约：携带工具定义发送消息并取得补全。
    /// </summary>
    public interface ILlmClient
    {
        /// <summary>带工具定义的多轮补全。</summary>
        Task<LlmToolResponse> CompleteWithToolsAsync(
            IEnumerable<AgentMessage> messages,
            IEnumerable<IAgentTool>   tools,
            string?                   systemPrompt = null,
            CancellationToken         ct           = default);
    }
}
