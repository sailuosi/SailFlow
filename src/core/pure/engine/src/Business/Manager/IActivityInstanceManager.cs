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
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IActivityInstanceStorage"/>。
/// </summary>
public interface IActivityInstanceManager
{
    /// <summary>是否为加签席位容器（发起人 AI，承载子规则 Leave）。</summary>
    static bool IsSignForwardContainer(ActivityInstanceEntity ai)
        => ai != null
           && ai.ComplexType == (short)ComplexTypeEnum.SignForward
           && !string.IsNullOrEmpty(ai.LeaveJudgeType);

    /// <summary>按主键取节点令牌（自开连接）。</summary>
    ActivityInstanceEntity GetById(string activityInstanceId);

    /// <summary>按主键取节点令牌（共用事务 kit）。</summary>
    ActivityInstanceEntity GetById(SQLBuilder kit, string activityInstanceId);

    /// <summary>异步按主键取节点令牌（共用事务 kit，可取消）。</summary>
    Task<ActivityInstanceEntity> GetByIdAsync( SQLBuilder kit, string activityInstanceId, CancellationToken cancellationToken = default);

    /// <summary>取当前运行节点令牌；多条时按本人打开办理待办挂靠（自开连接）。</summary>
    ActivityInstanceEntity GetRunningNode(FlowCommandContext context);

    /// <summary>取当前运行节点令牌，并带回本人办理待办视图（自开连接）。</summary>
    ActivityInstanceEntity GetRunningNode(FlowCommandContext context, out TaskViewEntity taskView);

    /// <summary>取当前运行节点令牌，并带回本人办理待办视图（共用事务 kit）。</summary>
    ActivityInstanceEntity GetRunningNode(SQLBuilder kit, FlowCommandContext context, out TaskViewEntity taskView);

    /// <summary>异步取当前运行节点令牌及本人办理待办（共用事务 kit，可取消）。</summary>
    Task<(ActivityInstanceEntity Node, TaskViewEntity TaskView)> GetRunningNodeAsync( SQLBuilder kit, FlowCommandContext context, CancellationToken cancellationToken = default);

    /// <summary>取退回源节点令牌（自开连接）。</summary>
    ActivityInstanceEntity GetBackSrcActivityInstance(string currentActivityInstanceId);

    /// <summary>指定用户在该节点令牌上是否有打开的办理待办（以待办 SignId 为准）。</summary>
    bool IsMineTask(ActivityInstanceEntity entity, string userId);

    /// <summary>节点令牌是否处于就绪、运行或挂起。</summary>
    Boolean IncludeRunningState(ActivityInstanceEntity activityInstance);

    /// <summary>取流程实例下全部节点令牌（共用事务 kit）。</summary>
    IList<ActivityInstanceEntity> GetActivityInstanceList(SQLBuilder kit, string processInstanceId);

    /// <summary>取流程实例某活动最近一条节点令牌（自开连接）。</summary>
    ActivityInstanceEntity GetActivityInstanceLatest(string processInstanceId, string activityId);

    /// <summary>取流程实例某活动最近一条节点令牌（共用事务 kit）。</summary>
    ActivityInstanceEntity GetActivityInstanceLatest(SQLBuilder kit, string processInstanceId, string activityId);

    /// <summary>取运行中流程某活动最近一条节点令牌（自开连接）。</summary>
    ActivityInstanceEntity GetActivityInstanceLatest(string bizPK, string processId, string activityId);

    /// <summary>取运行中流程某活动最近一条节点令牌（共用事务 kit）。</summary>
    ActivityInstanceEntity GetActivityInstanceLatest(SQLBuilder kit, string bizPK, string processId, string activityId);

    /// <summary>取某版本运行中流程上就绪或运行的节点令牌（自开连接）。</summary>
    List<ActivityInstanceEntity> GetActivityInstanceList(string processId, string version, string activityId);

    /// <summary>取流程实例某活动处于运行态的节点令牌（共用事务 kit）。</summary>
    ActivityInstanceEntity GetActivityRunning(SQLBuilder kit, string processInstanceId, string activityId);

    /// <summary>汇聚进行中实例：Running 或 Activated（Activate 过、Depart 未过）；多条时取最早创建。</summary>
    ActivityInstanceEntity GetActivityJoinPending(SQLBuilder kit, string processInstanceId, string activityId);

    /// <summary>
    /// 取或创建汇聚 pending：无则 <paramref name="createAndInsert"/>；再读保留最早，多余 CancelOpen。
    /// </summary>
    ActivityInstanceEntity GetOrCreateJoinPending(
        SQLBuilder kit,
        string processInstanceId,
        string activityId,
        Func<ActivityInstanceEntity> createAndInsert,
        FlowCommandContext context);

    /// <summary>将汇聚 AI 标为 Activated（未 Completed，仍挡下游）。</summary>
    void SetActivated(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>按状态取流程实例某活动的节点令牌，仅唯一命中时返回（共用事务 kit）。</summary>
    ActivityInstanceEntity GetActivityByState(SQLBuilder kit, string processInstanceId, string activityId, ActivityStateEnum activityState);

    /// <summary>取业务下已完成的节点令牌（自开连接）。</summary>
    List<ActivityInstanceEntity> GetActivityInstanceListCompleted(string bizPK, string processId);

    /// <summary>取上一步已完成节点令牌；当前为退回令牌时回溯原点（自开连接）。</summary>
    ActivityInstanceEntity GetPreviousActivityInstanceSimple(ActivityInstanceEntity runningNode, string previousActivityId);

    /// <summary>取上一步已完成节点令牌；当前为退回令牌时回溯原点（共用事务 kit）。</summary>
    ActivityInstanceEntity GetPreviousActivityInstanceSimple(SQLBuilder kit, ActivityInstanceEntity runningNode, string previousActivityId);

    /// <summary>取流程实例某活动已完成的节点令牌（自开连接）。</summary>
    IList<ActivityInstanceEntity> GetActivityInstanceListCompletedSimple(string processInstanceId, string activityId);

    /// <summary>取流程实例某活动已完成的节点令牌（共用事务 kit）。</summary>
    IList<ActivityInstanceEntity> GetActivityInstanceListCompletedSimple(SQLBuilder kit, string processInstanceId, string activityId);

    /// <summary>由办理待办主键取所挂节点令牌（自开连接）。</summary>
    ActivityInstanceEntity GetByTask(string taskId);

    /// <summary>由办理待办主键取所挂节点令牌（共用事务 kit）。</summary>
    ActivityInstanceEntity GetByTask(SQLBuilder kit, string taskId);

    /// <summary>取业务下就绪或运行的节点令牌（自开连接）。</summary>
    IEnumerable<ActivityInstanceEntity> GetRunningActivityInstanceList(string bizPK, string processId, string version = null);

    /// <summary>取业务下就绪或运行的节点令牌（共用事务 kit）。</summary>
    IEnumerable<ActivityInstanceEntity> GetRunningActivityInstanceList(SQLBuilder kit, string bizPK, string processId, string version);

    /// <summary>异步取业务下就绪或运行的节点令牌（共用事务 kit，可取消）。</summary>
    Task<IEnumerable<ActivityInstanceEntity>> GetRunningActivityInstanceListAsync( SQLBuilder kit, string bizPK, string processId, string version, CancellationToken cancellationToken = default);

    /// <summary>取会签主令牌下已完成的子令牌（自开连接）。</summary>
    List<ActivityInstanceEntity> GetMultipleInstanceListCompleted(string mainActivityInstanceId);

    /// <summary>取会签主令牌下已完成的子令牌（共用事务 kit）。</summary>
    List<ActivityInstanceEntity> GetMultipleInstanceListCompleted(SQLBuilder kit, string mainActivityInstanceId);

    /// <summary>取上一步已完成会签批次的子令牌（自开连接）。</summary>
    List<ActivityInstanceEntity> GetPreviousParallelMultipleInstanceListCompleted(ActivityInstanceEntity runningNode, string previousActivityId);

    /// <summary>取上一步已完成会签批次的子令牌（共用事务 kit）。</summary>
    List<ActivityInstanceEntity> GetPreviousParallelMultipleInstanceListCompleted(SQLBuilder kit, ActivityInstanceEntity runningNode, string previousActivityId);

    /// <summary>是否挂在会签或加签主令牌下的子令牌。</summary>
    Boolean IsMultipleInstanceChildren(ActivityInstanceEntity child);

    /// <summary>按状态取会签主下子令牌，状态空则不限（自开连接）。</summary>
    List<ActivityInstanceEntity> GetActivityMulitipleInstanceWithState(string mainActivityInstanceId, string processInstanceId, short? activityState = null);

    /// <summary>按状态取会签主下子令牌，并只留同一批退回标识（共用事务 kit）。</summary>
    IList<ActivityInstanceEntity> GetActivityMulitipleInstanceWithStateBatch(SQLBuilder kit, string processInstanceId, string mainActivityInstanceId, short? activityState);

    /// <summary>按状态取会签主下子令牌，状态空则不限（共用事务 kit）。</summary>
    List<ActivityInstanceEntity> GetActivityMulitipleInstanceWithState(SQLBuilder kit, string mainActivityInstanceId, string processInstanceId, short? activityState);

    /// <summary>统计从该分叉节点令牌走出的转移条数（共用事务 kit）。</summary>
    int GetGatewayInstanceCountByTransition(SQLBuilder kit, string splitActivityId, string splitActivityInstanceId, string processInstanceId);

    /// <summary>取分叉网关之后仍有效的节点令牌（共用事务 kit）。</summary>
    List<ActivityInstanceEntity> GetValidSplitedActivityInstanceList(SQLBuilder kit, string processInstanceId, string splitGatewayInstanceId);

    /// <summary>取会签主下有效子令牌，去掉作为退回源或原点的行（自开连接）。</summary>
    List<ActivityInstanceEntity> GetValidActivityInstanceListOfMI(string mainActivityInstanceId, string processInstanceId);

    /// <summary>取会签主下有效子令牌，去掉作为退回源或原点的行（共用事务 kit）。</summary>
    List<ActivityInstanceEntity> GetValidActivityInstanceListOfMI(SQLBuilder kit, string mainActivityInstanceId, string processInstanceId);

    /// <summary>按活动定义组装就绪节点令牌（已到达令牌数 TokensHad 为 1，不落库）。</summary>
    ActivityInstanceEntity CreateActivityInstanceObject(string bizChannel, string bizPK, string bizCode, string processId, string processInstanceId, Activity activity, FlowCommandContext context);

    /// <summary>按主节点令牌复制子令牌对象（不落库）。</summary>
    ActivityInstanceEntity CreateActivityInstanceObject(ActivityInstanceEntity main);

    /// <summary>组装退回产生的就绪节点令牌，记下退回类型、退回源与原点（不落库）。</summary>
    ActivityInstanceEntity CreateBackwardActivityInstanceObject(string bizChannel, string bizPK, string bizCode, string processInstanceId, string processId, Activity activity, BackwardTypeEnum backwardType, string backSrcActivityInstanceId, string backOrgActivityInstanceId, FlowCommandContext context);

    /// <summary>并行汇聚到达时，比较并交换自增节点令牌的已到达令牌数 TokensHad（共用事务 kit）。</summary>
    /// <summary>CAS 自增 TokensHad，返回库中成功后的值。</summary>
    int IncreaseTokensHad(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>节点令牌进入运行（共用事务 kit）。</summary>
    void Read(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>将节点令牌结束为已撤销（共用事务 kit）。</summary>
    void Withdraw(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>将节点令牌结束为已退回（共用事务 kit）。</summary>
    void SendBack(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>将节点令牌结束为已完成（共用事务 kit）。</summary>
    void Complete(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>将传入节点令牌结束为已完成（共用事务 kit）。</summary>
    void Complete(SQLBuilder kit, ActivityInstanceEntity activityInstance, FlowCommandContext context);

    /// <summary>空态时把节点令牌席位写成同意（共用事务 kit）。</summary>
    void SetApprovalStatus(SQLBuilder kit, string activityInstanceId);

    /// <summary>空态时写入显式席位（Agreed/Refused/Abstain）；已有非 Null 不覆盖。</summary>
    void SetApprovalStatus(SQLBuilder kit, string activityInstanceId, ApprovalStatusEnum status);

    /// <summary>按办理待办把所挂节点令牌席位写成弃权（自开连接）。</summary>
    void Abstain(string taskId);

    /// <summary>按办理待办把所挂节点令牌席位写成弃权（共用事务 kit）。</summary>
    void Abstain(SQLBuilder kit, string taskId);

    /// <summary>把分叉与汇聚之间的任务节点令牌标为阻止且不可重入（共用事务 kit）。</summary>
    void UpdateActivityInstanceBlockedBetweenSplitJoin(SQLBuilder kit, Activity gatewayActivity, ActivityInstanceEntity gatewayInstance, IProcessModel processModel);

    /// <summary>插入节点令牌，返回主键（自开连接）。</summary>
    string Insert(ActivityInstanceEntity entity);

    /// <summary>插入节点令牌，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, ActivityInstanceEntity entity);

    /// <summary>更新节点令牌（自开连接）。</summary>
    void Update(ActivityInstanceEntity entity);

    /// <summary>更新节点令牌（共用事务 kit）。</summary>
    void Update(SQLBuilder kit, ActivityInstanceEntity entity);

    /// <summary>取消仍打开的节点令牌（共用事务 kit）。</summary>
    void Cancel(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>递归取消会签或加签主下未完成子令牌（共用事务 kit）。</summary>
    void CancelUnCompletedMultipleInstance(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context);

    /// <summary>取消该节点下未完成的加签子树（共用事务 kit）。</summary>
    void CancelSignForwardSubtreeUnder(SQLBuilder kit, string rootActivityInstanceId, FlowCommandContext context);

    /// <summary>撤销会签主令牌及其未完成子令牌（共用事务 kit）。</summary>
    void WithdrawMainIncludedChildNodes(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context);

    /// <summary>将节点令牌重新挂起（共用事务 kit）。</summary>
    void Resuspend(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>将节点令牌重新置为运行（共用事务 kit）。</summary>
    void Rerun(SQLBuilder kit, string activityInstanceId, FlowCommandContext context);

    /// <summary>删除节点令牌（自开连接）。</summary>
    void Delete(string activityInstanceId);

    /// <summary>删除节点令牌（共用事务 kit）。</summary>
    void Delete(SQLBuilder kit, string activityInstanceId);

    /// <summary>按办理待办把所挂节点令牌席位写成同意（自开连接）。</summary>
    void Agree(string taskId);

    /// <summary>按办理待办把所挂节点令牌席位写成同意（共用事务 kit）。</summary>
    void Agree(SQLBuilder kit, string taskId);

    /// <summary>按办理待办把所挂节点令牌席位写成拒绝（自开连接）。</summary>
    void Refuse(string taskId);

    /// <summary>按办理待办把所挂节点令牌席位写成拒绝（共用事务 kit）。</summary>
    void Refuse(SQLBuilder kit, string taskId);

    /// <summary>判定节点令牌通过结果：子令牌走会签离开，否则按席位（共用事务 kit）。</summary>
    NodePassedResult CheckActivityInstancePassedResult(SQLBuilder kit, string activityInstanceId);

    /// <summary>检查会签主体是否满足离开条件（共用事务 kit）。</summary>
    NodePassedTypeEnum CheckMIPassRateInfo(SQLBuilder kit, ActivityInstanceEntity currentActivityInstance, ActivityInstanceEntity mainActivityInstance);

    /// <summary>对主体节点令牌做离开判定：直属办理待办与子令牌折合同席。</summary>
    /// <param name="kit">共用事务 SQL 构建器。</param>
    /// <param name="currentActivityInstance">当前节点令牌。</param>
    /// <param name="subjectActivityInstance">离开判定的主体节点令牌。</param>
    /// <param name="previewCurrentSeat">
    /// 非空时把当前席预览为该席位（Agreed/Refused/Abstain），用于「若我如此表态是否末席/可离开」。
    /// </param>
    NodePassedTypeEnum EvaluateLeaveOnActivity(
        SQLBuilder kit,
        ActivityInstanceEntity currentActivityInstance,
        ActivityInstanceEntity subjectActivityInstance,
        ApprovalStatusEnum? previewCurrentSeat = null);

    /// <summary>会签离开判定是否已通过（共用事务 kit）。</summary>
    Boolean GetMiApprovalThresholdStatus(SQLBuilder kit, ActivityInstanceEntity currentActivityInstance, ActivityInstanceEntity mainActivityInstance);
}
