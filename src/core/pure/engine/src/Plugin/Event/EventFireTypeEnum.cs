using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.events
{
    /// <summary>
    ///  外部事件交互触发类型
    ///  1. 流程事件：
    ///  流程启动->流程运行->流程结束
    ///  2. 活动事件：
    ///  活动创建->活动执行->活动完成
    ///  3. 任务：
    ///  分配->完成
    /// </summary>
    public enum EventFireTypeEnum
    {
        /// <summary>
        /// None。
        /// </summary>
        None = 0,

        /// <summary>
        /// OnProcessStarting。
        /// </summary>
        OnProcessStarting = 1,

        /// <summary>
        /// OnProcessStarted。
        /// </summary>
        OnProcessStarted = 2,

        /// <summary>
        /// OnProcessRunning。
        /// </summary>
        OnProcessRunning = 3,

        /// <summary>
        /// OnProcessContinued。
        /// </summary>
        OnProcessContinued = 4,

        /// <summary>
        /// OnProcessCompleted。
        /// </summary>
        OnProcessCompleted = 5,

        /// <summary>
        /// OnProcessWithdrawing。
        /// </summary>
        OnProcessWithdrawing = 10,

        /// <summary>
        /// OnProcessWithdrawn。
        /// </summary>
        OnProcessWithdrawn = 11,

        /// <summary>
        /// OnProcessSendBacking。
        /// </summary>
        OnProcessSendBacking = 12,

        /// <summary>
        /// OnProcessSendBacked。
        /// </summary>
        OnProcessSendBacked = 13,

        /// <summary>
        /// OnProcessResending。
        /// </summary>
        OnProcessResending = 14,

        /// <summary>
        /// OnProcessResent。
        /// </summary>
        OnProcessResent = 15,

        /// <summary>
        /// OnProcessReversing。
        /// </summary>
        OnProcessReversing = 16,

        /// <summary>
        /// OnProcessReversed。
        /// </summary>
        OnProcessReversed = 17,

        /// <summary>
        /// OnProcessJumping。
        /// </summary>
        OnProcessJumping = 18,

        /// <summary>
        /// OnProcessJumped。
        /// </summary>
        OnProcessJumped = 19,

        /// <summary>
        /// OnProcessSignForwarding。
        /// </summary>
        OnProcessSignForwarding = 20,

        /// <summary>
        /// OnProcessSignForwarded。
        /// </summary>
        OnProcessSignForwarded = 21,

        /// <summary>
        /// OnProcessRevising。
        /// </summary>
        OnProcessRevising = 22,

        /// <summary>
        /// OnProcessRevised。
        /// </summary>
        OnProcessRevised = 23,

        /// <summary>
        /// OnProcessRejecting。
        /// </summary>
        OnProcessRejecting = 24,

        /// <summary>
        /// OnProcessRejected。
        /// </summary>
        OnProcessRejected = 25,

        /// <summary>
        /// OnProcessClosing。
        /// </summary>
        OnProcessClosing = 26,

        /// <summary>
        /// OnProcessClosed。
        /// </summary>
        OnProcessClosed = 27,

        /// <summary>
        /// OnProcessTransferring。
        /// </summary>
        OnProcessTransferring = 28,

        /// <summary>
        /// OnProcessTransferred。
        /// </summary>
        OnProcessTransferred = 29,

        /// <summary>
        /// OnProcessSuspending。
        /// </summary>
        OnProcessSuspending = 30,

        /// <summary>
        /// OnProcessSuspended。
        /// </summary>
        OnProcessSuspended = 31,

        /// <summary>
        /// OnProcessResuming。
        /// </summary>
        OnProcessResuming = 32,

        /// <summary>
        /// OnProcessResumed。
        /// </summary>
        OnProcessResumed = 33,

        /// <summary>
        /// OnProcessCanceling。
        /// </summary>
        OnProcessCanceling = 34,

        /// <summary>
        /// OnProcessCanceled。
        /// </summary>
        OnProcessCanceled = 35,

        /// <summary>
        /// OnProcessDiscarding。
        /// </summary>
        OnProcessDiscarding = 36,

        /// <summary>
        /// OnProcessDiscarded。
        /// </summary>
        OnProcessDiscarded = 37,

        /// <summary>
        /// OnProcessTerminating。
        /// </summary>
        OnProcessTerminating = 38,

        /// <summary>
        /// OnProcessTerminated。
        /// </summary>
        OnProcessTerminated = 39,

        /// <summary>
        /// OnAssigneeRemoving。
        /// </summary>
        OnAssigneeRemoving = 104,

        /// <summary>
        /// OnAssigneeRemoved。
        /// </summary>
        OnAssigneeRemoved = 105,

        /// <summary>
        /// OnAssigneeTakingOn。
        /// </summary>
        OnAssigneeTakingOn = 120,

        /// <summary>
        /// OnAssigneeTakeOn。
        /// </summary>
        OnAssigneeTakeOn = 121,

        /// <summary>
        /// OnAssigneeChanging。
        /// </summary>
        OnAssigneeChanging = 106,

        /// <summary>
        /// OnAssigneeChanged。
        /// </summary>
        OnAssigneeChanged = 107,

        /// <summary>
        /// OnAssigneeAdding。
        /// </summary>
        OnAssigneeAdding = 118,

        /// <summary>
        /// OnAssigneeAdded。
        /// </summary>
        OnAssigneeAdded = 119,

        /// <summary>办理中追加协办席成功。</summary>
        OnAssistAdded = 122,

        /// <summary>办理中追加知会席成功。</summary>
        OnInformAdded = 123,

        /// <summary>
        /// OnProcessUrging。
        /// </summary>
        OnProcessUrging = 108,

        /// <summary>
        /// OnProcessUrged。
        /// </summary>
        OnProcessUrged = 109,

        /// <summary>
        /// OnProcessDelegating。
        /// </summary>
        OnProcessDelegating = 110,

        /// <summary>
        /// OnProcessDelegated。
        /// </summary>
        OnProcessDelegated = 111,

        /// <summary>
        /// OnProcessConsulting。
        /// </summary>
        OnProcessConsulting = 112,

        /// <summary>
        /// OnProcessConsulted。
        /// </summary>
        OnProcessConsulted = 113,

        /// <summary>
        /// OnTaskAcknowledging。
        /// </summary>
        OnTaskAcknowledging = 114,

        /// <summary>
        /// OnTaskAcknowledged。
        /// </summary>
        OnTaskAcknowledged = 115,

        /// <summary>
        /// OnConsultRecalling。
        /// </summary>
        OnConsultRecalling = 116,

        /// <summary>
        /// OnConsultRecalled。
        /// </summary>
        OnConsultRecalled = 117,

        /// <summary>
        /// OnActivityCreated。
        /// </summary>
        OnActivityCreated = 40,

        /// <summary>
        /// OnActivityExecuting。
        /// </summary>
        OnActivityExecuting = 41,

        /// <summary>
        /// OnActivityExecuted。
        /// </summary>
        OnActivityExecuted = 42,

        /// <summary>
        /// OnActivityCompleted。
        /// </summary>
        OnActivityCompleted = 43,

        /// <summary>活动变为 Ready（可办）；串行会签下一人就绪时触发。</summary>
        OnActivityReady = 44,

        /// <summary>发送/Run 等推进落库前；仅 Gate。</summary>
        OnValidating = 50,

        /// <summary>
        /// OnTaskCreated。
        /// </summary>
        OnTaskCreated = 60,

        /// <summary>
        /// OnTaskCompleted。
        /// </summary>
        OnTaskCompleted = 61,

        /// <summary>
        /// OnTaskUrged。
        /// </summary>
        OnTaskUrged = 62,

        /// <summary>待办被取消 / 旁关 / 级联关闭。</summary>
        OnTaskCancelled = 63,

        /// <summary>待办转出（转办结束原办理人待办）。</summary>
        OnTaskEntrusted = 64,

        /// <summary>同一 TaskId 从 parked Closed 重开。不再映射 <see cref="OnTaskCreated"/>。</summary>
        OnTaskReopened = 65,

        /// <summary>抄送创建（产品通道；与待办 Notifier 分离）。</summary>
        OnCopytoCreated = 70,

        /// <summary>裂变拆群完成。同一办理事务内点火。</summary>
        OnFissionSplit = 72,
        OnItemConsent = 73,
        OnItemBackToModify = 74,
        OnItemRejected = 75,
        OnItemReleased = 76,


        /// <summary>
        /// Service 自管事务 <c>commit</c> 成功之后（AfterCommit）。
        /// 仅 Sync BestEffort；<c>ctx.Kit</c> 恒空；异常不改已返回的 Success。
        /// </summary>
        OnTransactionCommitted = 80,

        /// <summary>
        /// Service 自管事务未提交：异常，或 <c>Status != Success</c>（含 Gate Reject）。
        /// 仅 Sync BestEffort；不二次抛、不改原结果/异常。
        /// </summary>
        OnTransactionFailed = 81,

        /// <summary>
        /// OnSuccess。
        /// </summary>
        OnSuccess = 100,

        /// <summary>
        /// OnError。
        /// </summary>
        OnError = 101,

        /// <summary>
        /// OnWarning。
        /// </summary>
        OnWarning = 102
    }
}
