using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using sailflow.AI.Agent;
using sailflow.data;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// 按活动 Id 登记工具列表的全局注册表，单例用法同 ServiceTaskDelegateRegistry.Global。
    /// 例：<c>AgentToolRegistry.Global.Register("AGENT_001", tools)</c>。
    /// </summary>
    public sealed class AgentToolRegistry
    {
        /// <summary>进程内单例。</summary>
        public static readonly AgentToolRegistry Global = new AgentToolRegistry();

        private readonly ConcurrentDictionary<string, IReadOnlyList<IAgentTool>> _store
            = new ConcurrentDictionary<string, IReadOnlyList<IAgentTool>>(StringComparer.OrdinalIgnoreCase);

        // Prevent external construction — use Global
        private AgentToolRegistry() { }

        /// <summary>
        /// 登记或替换某活动的工具列表。
        /// </summary>
        /// <param name="activityId"><see cref="AiActivityConfigEntity"/> 的活动 Id。</param>
        /// <param name="tools">工具列表，通常由 AgentToolBuilder 构建。</param>
        public void Register(string activityId, IReadOnlyList<IAgentTool> tools)
        {
            if (string.IsNullOrWhiteSpace(activityId))
                throw new ArgumentNullException(nameof(activityId));
            if (tools == null)
                throw new ArgumentNullException(nameof(tools));

            _store[activityId] = tools;
            Console.WriteLine($"[AgentToolRegistry] Registered {tools.Count} tool(s) for activity '{activityId}'");
        }

        /// <summary>
        /// 尝试取得某活动的工具列表；找到返回 true。
        /// </summary>
        public bool TryGetTools(string activityId, out IReadOnlyList<IAgentTool> tools)
        {
            if (string.IsNullOrWhiteSpace(activityId))
            {
                tools = Array.Empty<IAgentTool>();
                return false;
            }
            return _store.TryGetValue(activityId, out tools);
        }

        /// <summary>
        /// 移除某活动已登记的全部工具。
        /// </summary>
        public void Clear(string activityId)
        {
            if (string.IsNullOrWhiteSpace(activityId)) return;
            _store.TryRemove(activityId, out _);
        }

        /// <summary>清空全部登记。</summary>
        public void ClearAll() => _store.Clear();
    }
}
