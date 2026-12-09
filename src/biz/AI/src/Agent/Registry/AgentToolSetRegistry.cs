using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using sailflow.AI.Agent;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// 按逻辑工具集名登记工具实现的全局注册表。
    /// BPMN 只存 toolSetName（如 SupplierSearch），不绑定具体程序集或类名。
    /// 启动时按名登记；运行时引擎读取 toolSetName，经 TryResolveToActivityRegistry 解析后交给 Agent。
    /// 流程定义里是属性面板上的 toolSetName；代码里是工具实现及名称到工厂的映射（不能写入 XML）。
    /// 名称是设计器与开发者的契约；对不上时 TryGetTools 返回 false，Agent 无工具运行。
    /// </summary>
    public sealed class AgentToolSetRegistry
    {
        /// <summary>进程内单例。</summary>
        public static readonly AgentToolSetRegistry Global = new AgentToolSetRegistry();

        // Factory functions so each call produces a fresh tool list (stateless tools are fine
        // as singletons, but stateful tools would need a new instance per run).
        private readonly ConcurrentDictionary<string, Func<IReadOnlyList<IAgentTool>>> _store
            = new ConcurrentDictionary<string, Func<IReadOnlyList<IAgentTool>>>(StringComparer.OrdinalIgnoreCase);

        private AgentToolSetRegistry() { }

        /// <summary>
        /// 从带 [AgentToolSet] 的服务类登记工具集。名称取自特性，无需另写字符串常量。
        /// 例：<c>AgentToolSetRegistry.Global.Register&lt;SupplierSearchService&gt;()</c>。
        /// </summary>
        public AgentToolSetRegistry Register<T>() where T : class, new()
        {
            var type = typeof(T);
            var attr = type.GetCustomAttributes(typeof(AgentToolSetAttribute), false);
            if (attr.Length == 0)
                throw new InvalidOperationException(
                    $"{type.Name} must be decorated with [AgentToolSet(\"name\")] to be registered this way.");

            var toolSetName = ((AgentToolSetAttribute)attr[0]).Name;
            var tools       = AgentToolReflector.BuildToolsFromType(type);
            _store[toolSetName] = () => tools;
            Console.WriteLine($"[AgentToolSetRegistry] Registered tool set '{toolSetName}' ({tools.Count} tool(s)) from {type.Name}");
            return this;
        }

        /// <summary>
        /// 用构建器工厂登记具名工具集。应在应用或测试启动、流程运行前调用。
        /// </summary>
        /// <param name="toolSetName">
        /// 逻辑名，须与 BPMN <c>sf:AiService</c> 的 toolSetName 一致。
        /// </param>
        /// <param name="builderFactory">
        /// 返回已配置 <see cref="AgentToolBuilder"/> 的工厂。每次登记调用一次，结果按该次登记缓存。
        /// </param>
        public AgentToolSetRegistry Register(string toolSetName, Func<AgentToolBuilder> builderFactory)
        {
            if (string.IsNullOrWhiteSpace(toolSetName)) throw new ArgumentNullException(nameof(toolSetName));
            if (builderFactory == null)                 throw new ArgumentNullException(nameof(builderFactory));

            // Build once and cache so the tools are ready without rebuilding on every lookup.
            var tools = builderFactory().Build();
            _store[toolSetName] = () => tools;
            Console.WriteLine($"[AgentToolSetRegistry] Registered tool set '{toolSetName}' ({tools.Count} tool(s))");
            return this;
        }

        /// <summary>
        /// 按 toolSetName 取工具列表；未登记时返回空列表。
        /// </summary>
        public bool TryGetTools(string toolSetName, out IReadOnlyList<IAgentTool> tools)
        {
            if (string.IsNullOrWhiteSpace(toolSetName))
            {
                tools = Array.Empty<IAgentTool>();
                return false;
            }
            if (_store.TryGetValue(toolSetName, out var factory))
            {
                tools = factory();
                return true;
            }
            tools = Array.Empty<IAgentTool>();
            return false;
        }

        /// <summary>
        /// 将 toolSetName 解析为工具，并按 activityId 转发登记到 <see cref="AgentToolRegistry"/>。
        /// 连接按名称的工具集注册表与引擎按活动 Id 使用的活动注册表。
        /// </summary>
        /// <returns>找到并完成登记时为 true。</returns>
        public bool TryResolveToActivityRegistry(string toolSetName, string activityId)
        {
            if (!TryGetTools(toolSetName, out var tools)) return false;
            AgentToolRegistry.Global.Register(activityId, tools);
            return true;
        }

        /// <summary>清空全部登记。</summary>
        public void ClearAll() => _store.Clear();
    }
}
