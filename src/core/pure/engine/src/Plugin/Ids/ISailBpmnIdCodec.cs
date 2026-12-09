namespace sailflow.ids
{
    /// <summary>流程设计键 ProcessId ↔ BPMN process@id / Plane 互转（与发号正交）。</summary>
    public interface ISailBpmnIdCodec
    {
        /// <summary>设计键转为 BPMN <c>process@id</c>（Guid 加 <c>Process_</c> 前缀）。</summary>
        string ToBpmnElementId(string processId);

        /// <summary>从 BPMN id 或设计键还原；无法还原时发新设计键，<paramref name="generatedNew"/> 为 true。</summary>
        string FromBpmnElementId(string bpmnOrProcessId, out bool generatedNew);

        /// <summary>同上一重载，不返回是否新发。</summary>
        string FromBpmnElementId(string bpmnOrProcessId);

        /// <summary>改写 XML 中 <c>process@id</c>，并同步 BPMNPlane 的 <c>bpmnElement</c>。</summary>
        string RewriteProcessElementId(string xmlContent, string oldId, string newBpmnId);

        /// <summary>将编码截断到最大长度，默认 64。</summary>
        string TruncateCode(string code, int maxLen = 64);
    }
}
