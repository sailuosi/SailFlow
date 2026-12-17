using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.run;

namespace sailflow.result
{
    /// <summary>
    /// 活动节点执行结果
    /// </summary>
    public class WfNodeMediatedResult : WfExecutedResult
    {
        /// <summary>
        /// 返回内容
        /// </summary>
        public WfNodeMediatedFeedback Feedback { get; set; }

        /// <summary>
        /// 创建方法
        /// </summary>
        /// <param name="feedback"></param>
        /// <returns></returns>
        public static WfNodeMediatedResult CreateNodeMediatedResultWithException(WfNodeMediatedFeedback feedback)
        {
            var mediatedResult = new WfNodeMediatedResult();
            mediatedResult.Status = WfExecutedStatus.Exception;
            mediatedResult.Feedback = feedback;

            return mediatedResult;
        }

    }

    /// <summary>
    /// 执行反馈枚举
    /// </summary>
    public enum WfNodeMediatedFeedback
    {
        /// <summary>
        /// 串行会(加)签，设置下一个执行节点的任务进入运行状态
        /// </summary>
        ForwardToNextSequenceTask = 1,

        /// <summary>
        /// 并行会(加)签，等待节点到达足够多的完成比例
        /// </summary>
        WaitingForCompletedMore = 2,

        /// <summary>
        /// 会(加)签时，没有达到通过率要求
        /// </summary>
        NotEnoughApprovalBranchesCount = 3,

        /// <summary>会签 Leave NotPassed，已按节点驳回收口。</summary>
        LeaveVetoRejected = 4,

        /// <summary>
        /// 并行汇合需要其它分支
        /// </summary>
        NeedOtherGatewayBranchesToJoin = 13,

        /// <summary>
        /// OrJoin场景，第一个满足条件的分支完成，其后的被阻止
        /// </summary>
        OrJoinOneBranchHasBeenFinishedWaittingOthers = 14,

        /// <summary>
        /// 中间事件处理节点异常
        /// </summary>
        IntermediateEventFailed = 15,

        /// <summary>
        /// 汇聚已离开，迟到令牌明确拒绝（lateArrival=Reject）。
        /// </summary>
        JoinLateArrivalRejected = 18,

        /// <summary>
        /// EOrJoin 未配置 JoinPassType（Count/Forced）。
        /// </summary>
        EOrJoinPassTypeRequired = 19,

        /// <summary>
        /// Join 管道 Reject（非等待他人；含 BadThreshold 等）。
        /// </summary>
        JoinPolicyRejected = 20,

        /// <summary>
        /// 其它未知因素需调试
        /// </summary>
        OtherUnknownReasonToDebug = 16,

        /// <summary>
        /// 未知类型的节点需监视
        /// </summary>
        UnknownNodeTypeToWatch = 17
    }
}
