using System;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// 将类标记为 Agent 节点的具名工具集。
    /// Name 须与 BPMN 设计器中的 toolSetName 一致。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AgentToolSetAttribute : Attribute
    {
        /// <summary>工具集逻辑名。</summary>
        public string Name { get; }
        public AgentToolSetAttribute(string name) => Name = name;
    }

    /// <summary>
    /// 将公开方法标记为暴露给 LLM 函数调用的 Agent 工具。
    /// 工具名默认取方法名的 snake_case。
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class AgentToolAttribute : Attribute
    {
        /// <summary>给模型看的工具说明。</summary>
        public string  Description { get; }

        /// <summary>
        /// 可选的工具名覆盖。缺省为方法名的 snake_case（如 SearchSuppliers → search_suppliers）。
        /// </summary>
        public string? Name { get; init; }

        public AgentToolAttribute(string description) => Description = description;
    }
}
