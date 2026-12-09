using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// 同一流程实例内 Agent 输出的共享内存。
    /// 下游 Agent 只需流程实例 Id 与变量名即可读取上游输出。
    /// 基于 ConcurrentDictionary，按实例隔离，随流程存活。
    /// </summary>
    public static class AgentConversationMemory
    {
        // Key: processInstanceId  →  Value: { variableName → value }
        private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _store
            = new ConcurrentDictionary<string, ConcurrentDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        // Tracks which activity wrote which variable (for diagnostics / ordering)
        private static readonly ConcurrentDictionary<string, List<string>> _writtenByProcess
            = new ConcurrentDictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 将某 Agent 活动的输出写入共享内存。
        /// </summary>
        /// <param name="processInstanceId">流程实例 Id。</param>
        /// <param name="activityId">Agent 活动 Id（审计用）。</param>
        /// <param name="variableName">变量名。</param>
        /// <param name="value">已序列化的字符串值。</param>
        public static void RecordOutput(
            string processInstanceId,
            string activityId,
            string variableName,
            string value)
        {
            if (string.IsNullOrWhiteSpace(processInstanceId)) throw new ArgumentNullException(nameof(processInstanceId));
            if (string.IsNullOrWhiteSpace(variableName))      throw new ArgumentNullException(nameof(variableName));

            var processStore = _store.GetOrAdd(
                processInstanceId,
                _ => new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase));

            processStore[variableName] = value ?? string.Empty;

            // Track variable names written for this process
            var written = _writtenByProcess.GetOrAdd(processInstanceId, _ => new List<string>());
            lock (written)
            {
                if (!written.Contains(variableName))
                    written.Add(variableName);
            }

            Console.WriteLine($"[AgentMemory] Recorded '{variableName}' for process '{processInstanceId}' (activity='{activityId}')");
        }

        /// <summary>
        /// 从共享内存读取输出变量；不存在时返回 null。
        /// </summary>
        public static string? GetOutput(string processInstanceId, string variableName)
        {
            if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(variableName))
                return null;

            if (_store.TryGetValue(processInstanceId, out var processStore)
                && processStore.TryGetValue(variableName, out var value))
                return value;

            return null;
        }

        /// <summary>
        /// 取得某流程实例已写入的全部变量名。
        /// </summary>
        public static IReadOnlyList<string> GetWrittenVariables(string processInstanceId)
        {
            if (_writtenByProcess.TryGetValue(processInstanceId, out var list))
            {
                lock (list) { return list.ToArray(); }
            }
            return Array.Empty<string>();
        }

        /// <summary>
        /// 清除某流程实例的全部内存（流程结束后调用）。
        /// </summary>
        public static void Evict(string processInstanceId)
        {
            _store.TryRemove(processInstanceId, out _);
            _writtenByProcess.TryRemove(processInstanceId, out _);
        }
    }
}
