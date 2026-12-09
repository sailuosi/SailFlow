namespace sailflow.AI.Hosting;

/// <summary>业务侧 AI 挂载选项。</summary>
public sealed class BizAiOptions
{
    /// <summary>是否登记默认 <c>IAiNodeExecutor</c> 实现。</summary>
    public bool RegisterExecutor { get; set; } = true;

    /// <summary>
    /// 默认 false：建表归属业务宿主。若仍为 true，PostBuild 为空操作（AiRuntime.EnsureTables 已废弃）。
    /// </summary>
    public bool EnsureTables { get; set; } = false;
}
