using sailflow.hosting;
using sailflow.utils;
using sailflow.xml;
using System.Collections.Generic;


namespace sailflow.run{
    /// <summary>
    /// 自动执行（非持久化）工作流的执行上下文。
    /// </summary>
    public class AutoExecutionContext
    {
        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        public SailClient Sail { get; set; }
        /// <summary>
        /// 获取或设置 ProcessModel。
        /// </summary>
        public IProcessModel ProcessModel { get; set; }
        /// <summary>
        /// 获取或设置 Variables。
        /// </summary>
        public IDictionary<string, string> Variables { get; set; }
        /// <summary>
        /// 获取或设置 Context。
        /// </summary>
        public FlowCommandContext Context { get; set; }

        /// <summary>
        /// 已执行活动ID集合，避免汇聚节点（如汇聚网关、结束节点）被多次执行
        /// </summary>
        public HashSet<string> ExecutedActivityIds { get; set; } = new HashSet<string>();

        /// <summary>
        /// 汇聚节点：记录已到达的分支数，等所有分支到达后再执行，保证 End 最后执行
        /// </summary>
        public Dictionary<string, int> JoinReachedCounts { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// LocalMethod 服务任务的委托注册表（BPMN2 ##DelegateExpression 语义）。
        /// 为 null 时使用 ServiceTaskDelegateRegistry.Global。
        /// </summary>
        public IServiceTaskDelegateRegistry DelegateRegistry { get; set; }

        /// <summary>
        /// 初始化 AutoExecutionContext 的新实例。
        /// </summary>
        public AutoExecutionContext()
        {
            Variables = new Dictionary<string, string>();
        }
    }
}
