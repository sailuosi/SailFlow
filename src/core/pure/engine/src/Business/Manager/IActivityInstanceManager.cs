using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.assignee;
using sailflow.utils;
using sailflow.hooks;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.data;

/// <summary>
/// 活动/节点实例业务门面：令牌落点、并行汇聚 <c>TokensHad</c>、会签/加签主子树与退回等节点态。
/// 对应两层模型中的 ActInstance（表 <c>sf_act_instance</c>）；不含「谁来办」的 Task 层语义。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="IActivityInstanceStorage"/>。
/// </summary>
public interface IActivityInstanceManager
{
    /// <summary>是否为加签席位容器（发起人 AI，承载子规则 Leave）。</summary>
    static bool IsSignForwardContainer(ActivityInstanceEntity ai)
        => ai != null
           && ai.ComplexType == (short)ComplexTypeEnum.SignForward
           && !string.IsNullOrEmpty(ai.LeaveJudgeType);

    ActivityInstanceEntity GetById(string activityInstanceId);

    ActivityInstanceEntity GetById(SQLBuilder kit, string activityInstanceId);

    Task<ActivityInstanceEntity> GetByIdAsync( SQLBuilder kit, string activityInstanceId, CancellationToken cancellationToken = default);

    ActivityInstanceEntity GetRunningNode(FlowCommandContext context);

    ActivityInstanceEntity GetRunningNode(FlowCommandContext context, out TaskViewEntity taskView);

    ActivityInstanceEntity GetRunningNode(SQLBuilder kit, FlowCommandContext context, out TaskViewEntity taskView);

    Task<(ActivityInstanceEntity Node, TaskViewEntity TaskView)> GetRunningNodeAsync( SQLBuilder kit, FlowCommandContext context, CancellationToken cancellationToken = default);

    ActivityInstanceEntity GetBackSrcActivityInstance(string currentActivityInstanceId);

    bool IsMineTask(ActivityInstanceEntity entity, string userId);

    Boolean IncludeRunningState(ActivityInstanceEntity activityInstance);

    IList<ActivityInstanceEntity> GetActivityInstanceList(SQLBuilder kit, string processInstanceId);

    ActivityInstanceEntity GetActivityInstanceLatest(string processInstanceId, string activityId);

    ActivityInstanceEntity GetActivityInstanceLatest(SQLBuilder kit, string processInstanceId, string activityId);

    ActivityInstanceEntity GetActivityInstanceLatest(string bizPK, string processId, string activityId);

    ActivityInstanceEntity GetActivityInstanceLatest(SQLBuilder kit, string bizPK, string processId, string activityId);

    List<ActivityInstanceEntity> GetActivityInstanceList(string processId, string version, string activityId);

    ActivityInstanceEntity GetActivityRunning(SQLBuilder kit, string processInstanceId, string activityId);

    /// <summary>汇聚进行中实例：Running 或 Activated（Activate 过、Depart 未过）。</summary>
    ActivityInstanceEntity GetActivityJoinPending(SQLBuilder kit, string processInstanceId, string activityId);

    /// <summary>将汇聚 AI 标为 Activated（未 Completed，仍挡下游）。</summary>
    void SetActivated(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    ActivityInstanceEntity GetActivityByState(SQLBuilder kit, string processInstanceId, string activityId, ActivityStateEnum activityState);

    List<ActivityInstanceEntity> GetActivityInstanceListCompleted(string bizPK, string processId);

    ActivityInstanceEntity GetPreviousActivityInstanceSimple(ActivityInstanceEntity runningNode, string previousActivityId);

    ActivityInstanceEntity GetPreviousActivityInstanceSimple(SQLBuilder kit, ActivityInstanceEntity runningNode, string previousActivityId);

    IList<ActivityInstanceEntity> GetActivityInstanceListCompletedSimple(string processInstanceId, string activityId);

    IList<ActivityInstanceEntity> GetActivityInstanceListCompletedSimple(SQLBuilder kit, string processInstanceId, string activityId);

    ActivityInstanceEntity GetByTask(string taskId);

    ActivityInstanceEntity GetByTask(SQLBuilder kit, string taskId);

    IEnumerable<ActivityInstanceEntity> GetRunningActivityInstanceList(string bizPK, string processId, string version = null);

    IEnumerable<ActivityInstanceEntity> GetRunningActivityInstanceList(SQLBuilder kit, string bizPK, string processId, string version);

    Task<IEnumerable<ActivityInstanceEntity>> GetRunningActivityInstanceListAsync( SQLBuilder kit, string bizPK, string processId, string version, CancellationToken cancellationToken = default);

    List<ActivityInstanceEntity> GetMultipleInstanceListCompleted(string mainActivityInstanceId);

    List<ActivityInstanceEntity> GetMultipleInstanceListCompleted(SQLBuilder kit, string mainActivityInstanceId);

    List<ActivityInstanceEntity> GetPreviousParallelMultipleInstanceListCompleted(ActivityInstanceEntity runningNode, string previousActivityId);

    List<ActivityInstanceEntity> GetPreviousParallelMultipleInstanceListCompleted(SQLBuilder kit, ActivityInstanceEntity runningNode, string previousActivityId);

    Boolean IsMultipleInstanceChildren(ActivityInstanceEntity child);

    List<ActivityInstanceEntity> GetActivityMulitipleInstanceWithState(string mainActivityInstanceId, string processInstanceId, short? activityState = null);

    IList<ActivityInstanceEntity> GetActivityMulitipleInstanceWithStateBatch(SQLBuilder kit, string processInstanceId, string mainActivityInstanceId, short? activityState);

    List<ActivityInstanceEntity> GetActivityMulitipleInstanceWithState(SQLBuilder kit, string mainActivityInstanceId, string processInstanceId, short? activityState);

    int GetGatewayInstanceCountByTransition(SQLBuilder kit, string splitActivityId, string splitActivityInstanceId, string processInstanceId);

    List<ActivityInstanceEntity> GetValidSplitedActivityInstanceList(SQLBuilder kit, string processInstanceId, string splitGatewayInstanceId);

    List<ActivityInstanceEntity> GetValidActivityInstanceListOfMI(string mainActivityInstanceId, string processInstanceId);

    List<ActivityInstanceEntity> GetValidActivityInstanceListOfMI(SQLBuilder kit, string mainActivityInstanceId, string processInstanceId);

    ActivityInstanceEntity CreateActivityInstanceObject(string bizChannel, string bizPK, string bizCode, string processId, string processInstanceId, Activity activity, FlowCommandContext context);

    ActivityInstanceEntity CreateActivityInstanceObject(ActivityInstanceEntity main);

    ActivityInstanceEntity CreateBackwardActivityInstanceObject(string bizChannel, string bizPK, string bizCode, string processInstanceId, string processId, Activity activity, BackwardTypeEnum backwardType, string backSrcActivityInstanceId, string backOrgActivityInstanceId, FlowCommandContext context);

    void IncreaseTokensHad(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void Read(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void Withdraw(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void SendBack(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void Complete(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void Complete(SQLBuilder kit, ActivityInstanceEntity activityInstance, FlowCommandContext context);

    void SetApprovalStatus(SQLBuilder kit, string activityInstanceId);

    /// <summary>空态时写入显式席位（Agreed/Refused/Abstain）；已有非 Null 不覆盖。</summary>
    void SetApprovalStatus(SQLBuilder kit, string activityInstanceId, ApprovalStatusEnum status);

    void Abstain(string taskId);

    void Abstain(SQLBuilder kit, string taskId);

    void UpdateActivityInstanceBlockedBetweenSplitJoin(SQLBuilder kit, Activity gatewayActivity, ActivityInstanceEntity gatewayInstance, IProcessModel processModel);

    string Insert(ActivityInstanceEntity entity);

    string Insert(SQLBuilder kit, ActivityInstanceEntity entity);

    void Update(ActivityInstanceEntity entity);

    void Update(SQLBuilder kit, ActivityInstanceEntity entity);

    void Cancel(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void CancelUnCompletedMultipleInstance(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context);

    void CancelSignForwardSubtreeUnder(SQLBuilder kit, string rootActivityInstanceId, FlowCommandContext context);

    void WithdrawMainIncludedChildNodes(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context);

    void Resuspend(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void Rerun(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    void Delete(string activityInstanceId);

    void Delete(SQLBuilder kit, string activityInstanceId);

    void Agree(string taskId);

    void Agree(SQLBuilder kit, string taskId);

    void Refuse(string taskId);

    void Refuse(SQLBuilder kit, string taskId);

    NodePassedResult CheckActivityInstancePassedResult(SQLBuilder kit, string activityInstanceId);

    NodePassedTypeEnum CheckMIPassRateInfo(SQLBuilder kit, ActivityInstanceEntity currentActivityInstance, ActivityInstanceEntity mainActivityInstance);

    /// <param name="previewCurrentSeat">
    /// 非空时把当前席预览为该席位（Agreed/Refused/Abstain），用于「若我如此表态是否末席/可离开」。
    /// </param>
    NodePassedTypeEnum EvaluateLeaveOnActivity(
        SQLBuilder kit,
        ActivityInstanceEntity currentActivityInstance,
        ActivityInstanceEntity subjectActivityInstance,
        ApprovalStatusEnum? previewCurrentSeat = null);

    Boolean GetMiApprovalThresholdStatus(SQLBuilder kit, ActivityInstanceEntity currentActivityInstance, ActivityInstanceEntity mainActivityInstance);
}
