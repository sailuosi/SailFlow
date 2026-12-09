using System;
using System.Collections.Generic;
using System.Text.Json;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// Agent 执行上下文：桥接 Sailflow 流程变量与 ReAct 运行时。
    /// </summary>
    public interface IAgentContext
    {
        /// <summary>流程实例 Id。</summary>
        string ProcessInstanceId { get; }
        /// <summary>活动 Id。</summary>
        string ActivityId        { get; }

        /// <summary>
        /// 读取流程变量。T 为 string 时返回原值；其它类型按 JSON 反序列化。
        /// </summary>
        T? GetVariable<T>(string key);

        /// <summary>
        /// 写入变量；复杂对象序列化为 JSON。
        /// </summary>
        void SetVariable(string key, object value);

        /// <summary>全部变量（字符串字典）。</summary>
        IReadOnlyDictionary<string, string> Variables { get; }

        /// <summary>本执行的内存会话历史。</summary>
        IReadOnlyList<AgentMessage> History { get; }

        /// <summary>追加一条会话消息。</summary>
        void AppendMessage(AgentMessage message);
    }

    /// <summary>
    /// 默认实现：包装 <c>AutoExecutionContext.Variables</c>（与 WorkflowActivityExecutor 同一字典）。
    /// </summary>
    public sealed class AgentContext : IAgentContext
    {
        private readonly Dictionary<string, string> _variables;
        private readonly List<AgentMessage>         _history = new List<AgentMessage>();

        /// <inheritdoc />
        public string ProcessInstanceId { get; }
        /// <inheritdoc />
        public string ActivityId        { get; }

        /// <summary>用流程实例、活动与变量袋构造。</summary>
        public AgentContext(
            string processInstanceId,
            string activityId,
            Dictionary<string, string> variables)
        {
            ProcessInstanceId = processInstanceId ?? string.Empty;
            ActivityId        = activityId        ?? string.Empty;
            _variables        = variables         ?? new Dictionary<string, string>();
        }

        /// <inheritdoc />
        public T? GetVariable<T>(string key)
        {
            if (!_variables.TryGetValue(key, out var raw) || raw == null)
                return default;

            if (typeof(T) == typeof(string))
                return (T)(object)raw;

            try
            {
                return JsonSerializer.Deserialize<T>(raw, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch
            {
                return default;
            }
        }

        /// <inheritdoc />
        public void SetVariable(string key, object value)
        {
            if (value == null)
            {
                _variables[key] = string.Empty;
                return;
            }

            if (value is string s)
                _variables[key] = s;
            else
                _variables[key] = JsonSerializer.Serialize(value);
        }

        /// <inheritdoc />
        public IReadOnlyDictionary<string, string> Variables => _variables;

        /// <inheritdoc />
        public IReadOnlyList<AgentMessage> History => _history;

        /// <inheritdoc />
        public void AppendMessage(AgentMessage message)
        {
            if (message != null)
                _history.Add(message);
        }
    }
}
