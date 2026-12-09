using System;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.result;
using sailflow.xml;

namespace sailflow.run{
    /// <summary>
    /// H · 无状态自动编排执行器：不持 Runner / 建造态；入口只吃参数。
    /// 链式建造见 <c>SailClient.CreateAutoRunBuilder</c>。
    /// </summary>
    public interface IWorkflowExecutor
    {
        /// <summary>
        /// 按命令上下文与流程模型执行自动编排；可选推送客户端会话回调。
        /// </summary>
        Task<WfExecutedResult> Run(
            FlowCommandContext context,
            IProcessModel processModel,
            AutoExecutionContext executionContext = null,
            string notifyClientSessionId = null,
            Action<string, object> notifyClientCallback = null);
    }
}
