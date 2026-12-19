using System;
using sailflow.hosting;

namespace sailflow.hosting;

/// <summary>
/// 引擎运行参数形状（类比 mooSQL <c>DBPosition</c>）。
/// 仅定义字段与默认值；不负责从 IConfiguration / AppSettings 等加载——由业务侧注册填入。
/// 邮件 SMTP 不在此形状；见 <c>sailflow.msg.TaskMailOptions</c> + <c>UseDefaultTaskMail</c>。
/// </summary>
public class SailConfig
{
    private readonly SailClient _client;

    /// <summary>
    /// 初始化 SailConfig 的新实例。
    /// </summary>
    public SailConfig(SailClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        ExpiredDays = WfConfig.EXPIRED_DAYS;
        ExpiredDaysEnabled = WfConfig.EXPIRED_DAYS_ENABLED;
        ExternalServiceFilePath = string.Empty;
    }

    /// <summary>
    /// 获取或设置 Client。
    /// </summary>
    public SailClient Client => _client;

    /// <summary>BPMN 缓存过期天数。</summary>
    public int ExpiredDays { get; set; }

    /// <summary>是否启用 BPMN 流程模型缓存。</summary>
    public bool ExpiredDaysEnabled { get; set; }

    /// <summary>
    /// 遗留字段：LocalService 已改为在已加载程序集中按类型名解析，不再 LoadFrom 此路径。
    /// </summary>
    [Obsolete("LocalService resolves types from loaded assemblies; Plugins DLL path is unused.")]
    public string ExternalServiceFilePath { get; set; }

    /// <summary>
    /// 流程定义文件存储类型；为 <c>localfile</c> 时使用本地文件存储。
    /// </summary>
    public string WorkflowFileStorageType { get; set; }

    /// <summary>本地流程文件根目录（与 <see cref="WorkflowFileStorageType"/>=<c>localfile</c> 配合）。</summary>
    public string WorkflowFileServer { get; set; }

    /// <summary>
    /// 办结时是否双写 Task.<c>Msg</c>（与 Track.<c>Msg</c> 并存）。
    /// 批示权威以 Track 为准；默认 true 兼容现网任务列表/摘要读 Task.Msg。关断后仅写 Track。
    /// </summary>
    public bool DualWriteTaskMsg { get; set; } = true;

    /// <summary>用委托覆盖本实例字段（注册用）。</summary>
    public SailConfig Configure(Action<SailConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(this);
        return this;
    }

    /// <summary>从另一形状实例拷贝非空/有意义的值（业务侧装载后合并）。</summary>
    public SailConfig Apply(SailConfig source)
    {
        if (source == null)
            return this;

        ExpiredDays = source.ExpiredDays;
        ExpiredDaysEnabled = source.ExpiredDaysEnabled;
        if (source.ExternalServiceFilePath != null)
            ExternalServiceFilePath = source.ExternalServiceFilePath;
        if (source.WorkflowFileStorageType != null)
            WorkflowFileStorageType = source.WorkflowFileStorageType;
        if (source.WorkflowFileServer != null)
            WorkflowFileServer = source.WorkflowFileServer;
        DualWriteTaskMsg = source.DualWriteTaskMsg;
        return this;
    }
}
