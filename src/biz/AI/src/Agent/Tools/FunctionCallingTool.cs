using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using sailflow.AI.Agent;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// 将本地 C# 函数包装为供 LLM 函数调用的 <see cref="IAgentTool"/>。
    /// </summary>
    public sealed class FunctionCallingTool : IAgentTool
    {
        private readonly Func<JsonObject, CancellationToken, Task<AgentToolResult>> _handler;

        /// <summary>工具名。</summary>
        public string     Name        { get; }
        /// <summary>工具说明。</summary>
        public string     Description { get; }
        /// <summary>入参 JSON Schema。</summary>
        public JsonObject InputSchema { get; }

        public FunctionCallingTool(
            string     name,
            string     description,
            JsonObject inputSchema,
            Func<JsonObject, CancellationToken, Task<AgentToolResult>> handler)
        {
            Name        = name        ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? string.Empty;
            InputSchema = inputSchema ?? new JsonObject();
            _handler    = handler     ?? throw new ArgumentNullException(nameof(handler));
        }

        public Task<AgentToolResult> ExecuteAsync(JsonObject args, CancellationToken ct)
            => _handler(args, ct);

        /// <summary>
        /// 由同步处理函数创建工具（自动包成异步）。
        /// </summary>
        public static FunctionCallingTool FromSync(
            string     name,
            string     description,
            JsonObject schema,
            Func<JsonObject, AgentToolResult> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            return new FunctionCallingTool(
                name, description, schema,
                (args, _) => Task.FromResult(handler(args)));
        }
    }

    /// <summary>
    /// 组装 <see cref="IAgentTool"/> 列表的流畅构建器，遵循 Sailflow 注册表用法。
    /// </summary>
    public sealed class AgentToolBuilder
    {
        private readonly List<IAgentTool> _tools = new List<IAgentTool>();

        /// <summary>登记异步工具。</summary>
        public AgentToolBuilder Register(
            string     name,
            string     description,
            JsonObject schema,
            Func<JsonObject, CancellationToken, Task<AgentToolResult>> handler)
        {
            _tools.Add(new FunctionCallingTool(name, description, schema, handler));
            return this;
        }

        /// <summary>登记同步工具（自动包成异步）。</summary>
        public AgentToolBuilder Register(
            string     name,
            string     description,
            JsonObject schema,
            Func<JsonObject, AgentToolResult> handler)
        {
            _tools.Add(FunctionCallingTool.FromSync(name, description, schema, handler));
            return this;
        }

        /// <summary>生成最终只读工具列表。</summary>
        public IReadOnlyList<IAgentTool> Build() => _tools.AsReadOnly();
    }
}
