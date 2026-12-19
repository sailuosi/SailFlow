namespace sailflow.hosting
{
    /// <summary>
    /// Workflow Paramters Configuration
    /// 引擎环境变量配置（遗留静态入口）。
    /// 新代码请使用 <c>SailClient.Config</c>（<see cref="sailflow.hosting.SailConfig"/>）。
    /// </summary>
    internal class WfConfig
    {
        /// <summary>
        /// BPMN file cache expired days
        /// 缓存过期天数设置
        /// </summary>
        internal static readonly int EXPIRED_DAYS = 1;

        /// <summary>
        /// BPMN file cache enabled true/false
        /// 是否设置缓存选项
        /// </summary>
        internal static readonly bool EXPIRED_DAYS_ENABLED = false;
    }
}
