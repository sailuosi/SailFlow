using sailflow.result;
using sailflow.xml;

namespace sailflow.run{
    /// <summary>
    /// 单活动自动执行器：服务、AI、脚本等节点及结束节点的推进实现。
    /// </summary>
    public interface IWorkflowActivityExecutor
    {
        /// <summary>执行单个活动（服务节点、AI 服务节点、脚本等）。</summary>
        void ExecuteActivity(Activity currentActivity, AutoExecutionContext context, WfExecutedResult result);

        /// <summary>执行结束节点。</summary>
        void ExecuteEndActivity(Activity endActivity, AutoExecutionContext context);
    }
}
