using System;
using mooSQL.data;
using sailflow.AI;
using sailflow.hosting;
using sailflow.data;

namespace sailflow.AI.Runtime
{
    /// <summary>
    /// 宿主启动帮助：向引擎登记 AI 业务实现。
    /// </summary>
    public static class AiRuntime
    {
        /// <summary>
        /// 将 <see cref="DefaultAiNodeExecutor"/> 登记为引擎的 AI 节点执行器。
        /// 启用 AI 节点时在应用启动调用一次。
        /// </summary>
        public static void UseDefaultExecutor(SailClient client)
        {
            if (client == null)
                throw new ArgumentNullException(nameof(client));
            AiNodeExecutorLocator.Register(new DefaultAiNodeExecutor(client));
        }

        /// <summary>
        /// 登记自定义 <see cref="IAiNodeExecutor"/> 实现。
        /// </summary>
        public static void UseExecutor(IAiNodeExecutor executor)
        {
            AiNodeExecutorLocator.Register(executor);
        }

        /// <summary>
        /// 建表已迁出：请在业务宿主 createTable&lt;AiModelProviderEntity/AiActivityConfigEntity&gt;。
        /// </summary>
        [Obsolete("AI 建表归属业务宿主，不再在 sailflow.AI 内执行。EnsureTables 默认应为 false。")]
        public static string EnsureTables(SQLBuilder kit)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            return string.Empty;
        }
    }
}
