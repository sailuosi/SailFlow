using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace sailflow.AI
{
    /// <summary>
    /// AI 流程节点执行契约：引擎只调度；具体 LLM/RAG/Agent 逻辑在业务实现（如 sailflow.biz.AI）。
    /// </summary>
    public interface IAiNodeExecutor
    {
        /// <summary>异步执行 AI 节点，返回写回变量与可选客户端通知载荷。</summary>
        Task<AiNodeExecutionResult> ExecuteAsync(AiNodeExecutionRequest request, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// 引擎为 AIServiceNode 组装的执行入参。
    /// </summary>
    public sealed class AiNodeExecutionRequest
    {
        /// <summary>逻辑类型：LLM / RAG / Agent（见 <see cref="AiServiceTypeEnum"/> 名称）。</summary>
        public string ServiceType { get; set; } = string.Empty;

        /// <summary>流程设计键。</summary>
        public string ProcessId { get; set; } = string.Empty;
        /// <summary>流程版本。</summary>
        public string Version { get; set; } = string.Empty;
        /// <summary>活动 Id。</summary>
        public string ActivityId { get; set; } = string.Empty;

        /// <summary>BPMN Agent 节点配置的工具集名（可选）。</summary>
        public string? ToolSetName { get; set; }

        /// <summary>当前流程/活动变量（名 → 字符串内容）。</summary>
        public IDictionary<string, string> Variables { get; set; }
            = new Dictionary<string, string>();

        /// <summary>设计器是否启用本节点客户端通知。</summary>
        public bool NotifyClientEnabled { get; set; }
    }

    /// <summary>
    /// 返回给引擎的结果：变量写回与可选客户端通知。
    /// </summary>
    public sealed class AiNodeExecutionResult
    {
        /// <summary>主响应文本。</summary>
        public string ResponseText { get; set; } = string.Empty;

        /// <summary>
        /// 额外变量更新（如 chat_history、ai_response）；由引擎合并写入流程变量。
        /// </summary>
        public IDictionary<string, string> VariableUpdates { get; set; }
            = new Dictionary<string, string>();

        /// <summary>可选客户端通知载荷；有值时引擎透传给宿主回调。</summary>
        public object? NotifyClientPayload { get; set; }
    }
}
