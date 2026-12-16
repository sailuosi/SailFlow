namespace sailflow.service
{
    /// <summary>办理统一壳并行选项（C27）。</summary>
    public sealed class BulkExecuteOptions
    {
        /// <summary>
        /// 跨实例（不同 ProcessInstanceId）最大并行度；默认 1（D2 稳妥）。
        /// 同 PI 恒串行，不受本值影响。
        /// </summary>
        public int MaxDegree { get; set; } = 1;

        /// <summary>
        /// 可选收紧：同流程定义（优先 ProcessCode，否则 ProcessId）也串行；默认 false。
        /// 缺 ProcessCode/ProcessId 时回退按 ProcessInstanceId 分组（与默认路径一致）。
        /// </summary>
        public bool SerializeByProcessCode { get; set; }
    }
}
