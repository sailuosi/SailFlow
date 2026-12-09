using sailflow.AI;

namespace sailflow.xml
{
    /// <summary>
    /// AI 服务节点明细（BPMN 扩展）：服务类型、配置 UUID 与 Agent 工具集名。
    /// </summary>
    public class AiServiceDetail
    {
        /// <summary>AI 服务类型。</summary>
        public AiServiceTypeEnum AIServiceType { get; set; }
        /// <summary>宿主侧 AI 配置标识。</summary>
        public string ConfigUUID { get; set; }

        /// <summary>
        /// 作为 Agent 执行时使用的工具集逻辑名；对应 AgentToolSetRegistry 注册键；由设计器写入。
        /// </summary>
        public string ToolSetName { get; set; }
    }
}
