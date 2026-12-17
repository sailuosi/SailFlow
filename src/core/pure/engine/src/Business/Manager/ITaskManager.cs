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
/// 人工待办（Task）业务门面：办理主体、状态/办结、转办/沟通等任务级操作。
/// 对应两层模型中的 Task 层（ActInstance : Task = 1 : N）；办理权以 <c>Task.SignId</c> 为准。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.ITaskStorage"/>。
/// </summary>
public interface ITaskManager
{
    /// <summary>按主键取办理待办视图（自开连接）。</summary>
    TaskViewEntity GetTaskView(string taskId);

    /// <summary>按主键取办理待办视图（共用事务 kit）。</summary>
    TaskViewEntity GetTaskView(SQLBuilder kit, string taskId);

    /// <summary>异步按主键取办理待办视图（共用事务 kit，可取消）。</summary>
    Task<TaskViewEntity> GetTaskViewAsync( SQLBuilder kit, string taskId, CancellationToken cancellationToken = default);

    /// <summary>按主键取办理待办（自开连接）。</summary>
    TaskEntity GetTask(string taskId);

    /// <summary>按主键取办理待办（共用事务 kit）。</summary>
    TaskEntity GetTask(SQLBuilder kit, string taskId);

    /// <summary>取节点令牌下全部办理待办（自开连接）。</summary>
    List<TaskEntity> GetTaskListByActivity(string processInstanceId, string activityInstanceId);

    /// <summary>取节点令牌下全部办理待办（共用事务 kit）。</summary>
    List<TaskEntity> GetTaskListByActivity(SQLBuilder kit, string processInstanceId, string activityInstanceId);

    /// <summary>按多个节点令牌批量取办理待办（共用事务 kit）。</summary>
    List<TaskEntity> GetTaskListByActivityIds( SQLBuilder kit, string processInstanceId, IEnumerable<string> activityInstanceIds);

    /// <summary>取节点令牌下第一条办理待办（自开连接）。</summary>
    TaskEntity GetTaskByActivity(string processInstanceId, string activityInstanceId);

    /// <summary>取节点令牌下第一条办理待办（共用事务 kit）。</summary>
    TaskEntity GetTaskByActivity(SQLBuilder kit, string processInstanceId, string activityInstanceId);

    /// <summary>取节点令牌下第一条办理待办视图（自开连接）。</summary>
    TaskViewEntity GetTaskViewByActivity(string processInstanceId, string activityInstanceId);

    /// <summary>取节点令牌下第一条办理待办视图（共用事务 kit）。</summary>
    TaskViewEntity GetTaskViewByActivity(SQLBuilder kit, string processInstanceId, string activityInstanceId);

    /// <summary>异步取节点令牌下第一条办理待办视图（共用事务 kit，可取消）。</summary>
    Task<TaskViewEntity> GetTaskViewByActivityAsync( SQLBuilder kit, string processInstanceId, string activityInstanceId, CancellationToken cancellationToken = default);

    /// <summary>取当前用户在该节点令牌上的打开办理待办（自开连接）。</summary>
    TaskViewEntity GetTaskOfMineByActivityInstance(string activityInstanceId, string userId);

    /// <summary>取当前用户在该节点令牌上的打开办理待办（共用事务 kit）。</summary>
    TaskViewEntity GetTaskOfMineByActivityInstance(SQLBuilder kit, string activityInstanceId, string userId);

    /// <summary>异步取当前用户在该节点令牌上的打开办理待办（共用事务 kit，可取消）。</summary>
    Task<TaskViewEntity> GetTaskOfMineByActivityInstanceAsync( SQLBuilder kit, string activityInstanceId, string userId, CancellationToken cancellationToken = default);

    /// <summary>按业务与流程取当前用户唯一打开办理待办（自开连接）。</summary>
    TaskViewEntity GetTaskOfMine(string bizPK, string processId, string userId);

    /// <summary>按业务与流程取当前用户唯一打开办理待办（共用事务 kit）。</summary>
    TaskViewEntity GetTaskOfMine(SQLBuilder kit, string bizPK, string processId, string userId);

    /// <summary>有待办主键则按其取视图，否则按业务与当前用户取（自开连接）。</summary>
    TaskViewEntity GetTaskOfMine(FlowCommandContext context);

    /// <summary>有待办主键则按其取视图，否则按业务与当前用户取（共用事务 kit）。</summary>
    TaskViewEntity GetTaskOfMine(SQLBuilder kit, FlowCommandContext context);

    /// <summary>办理权是否属于该用户（以办理待办 SignId 为准）。</summary>
    bool IsMine(TaskViewEntity entity, string userId);

    /// <summary>办理待办与所挂节点令牌是否都未完成。</summary>
    Boolean CheckTaskStateInRunningState(TaskViewEntity task);

    /// <summary>在节点令牌上按办理人列表各建一条办理待办（共用事务 kit）。</summary>
    void Insert(SQLBuilder kit, ActivityInstanceEntity activityInstance, PerformerList performers, FlowCommandContext context);

    /// <summary>在节点令牌上为一名办理人建办理待办，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, ActivityInstanceEntity activityInstance, Performer performer, FlowCommandContext context);

    /// <summary>按源会签子令牌的办理人，在新子令牌上重建办理待办（共用事务 kit）。</summary>
    void Renew(SQLBuilder kit, ActivityInstanceEntity sourceActivityInstance, ActivityInstanceEntity newInstance, FlowCommandContext context);

    /// <summary>更新办理待办（自开连接）。</summary>
    void Update(TaskEntity entity);

    /// <summary>更新办理待办（共用事务 kit）。</summary>
    void Update(SQLBuilder kit, TaskEntity entity);

    /// <summary>幂等标记办理待办已阅并落库（共用事务 kit）。</summary>
    void MarkRead(SQLBuilder kit, string taskId);

    /// <summary>设置任务类型（引擎内部）。</summary>
    internal void SetTaskType(SQLBuilder kit, string taskId, TaskTypeEnum taskType);

    /// <summary>标记办理待办已阅并进入阅读中，同时把节点令牌标为运行（自开连接）。</summary>
    void SetTaskRead(FlowCommandContext context);

    /// <summary>同事务：标记办理待办已阅并进入阅读中。</summary>
    void SetTaskRead(SQLBuilder kit, FlowCommandContext context);

    /// <summary>按指定结束态结束办理待办并落库（共用事务 kit）。</summary>
    void EndTaskState(SQLBuilder kit, string taskId, TaskStateEnum taskState, FlowCommandContext context, string endType = null);

    /// <summary>静态：写入任务结束态字段（不落库）。</summary>
    /// <param name="task">待写入结束态的办理待办。</param>
    /// <param name="taskState">结束状态。</param>
    /// <param name="context">办理命令上下文；可空。</param>
    /// <param name="endType">结束类型短码；可空。</param>
    /// <param name="dualWriteTaskMsg">是否双写 Task.Msg；默认 true。批示权威以 Track 为准。</param>
    static void ApplyTaskEnd(
        TaskEntity task,
        TaskStateEnum taskState,
        FlowCommandContext context,
        string endType = null,
        bool dualWriteTaskMsg = true)
    {
        if (task == null)
            return;
        task.TaskState = (byte)taskState;
        task.CompletedAt = DateTime.UtcNow;
        if (context != null)
        {
            task.EndedUserId = context.UserId;
            task.EndedUserName = context.UserName;
            if (dualWriteTaskMsg && string.IsNullOrWhiteSpace(task.Msg))
            {
                string comment = null;
                if (context.DynamicVariables != null
                    && context.DynamicVariables.TryGetValue("sail.comment", out var dynComment)
                    && !string.IsNullOrWhiteSpace(dynComment))
                    comment = dynComment;
                else if (context.Conditions != null
                         && context.Conditions.TryGetValue("comment", out var condComment)
                         && !string.IsNullOrWhiteSpace(condComment))
                    comment = condComment;
                if (!string.IsNullOrWhiteSpace(comment))
                    task.Msg = comment;
            }
        }
        if (!string.IsNullOrWhiteSpace(endType))
            task.EndType = endType;
    }

    /// <summary>办结办理待办，并旁关同代理链其余打开待办（共用事务 kit）。</summary>
    void Complete(SQLBuilder kit, string taskId, FlowCommandContext context);

    /// <summary>关闭同节点、同代理根的其余打开办理待办（共用事务 kit）。</summary>
    void CloseProxyChainOpenTasks( SQLBuilder kit, TaskEntity completed, FlowCommandContext context);

    /// <summary>委派受托待办办结后回转原责任人；成功时调用方不得完成节点令牌（共用事务 kit）。</summary>
    bool TryCompleteAsDelegationReturn(SQLBuilder kit, string taskId, FlowCommandContext context);

    /// <summary>委派：关闭原人待办并为受托人建待办，不刷新节点办理人汇总（共用事务 kit）。</summary>
    WfDataManagedResult Delegate( SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList targets);

    /// <summary>将办理待办结束为已撤销（共用事务 kit）。</summary>
    void Withdraw(SQLBuilder kit, string taskId, FlowCommandContext context);

    /// <summary>将办理待办结束为已退回（共用事务 kit）。</summary>
    void SendBack(SQLBuilder kit, string taskId, FlowCommandContext context);

    /// <summary>委托：为受托人建办理待办，默认可关闭原待办（自开连接）。</summary>
    WfDataManagedResult Entrust(TaskEntrustedEntity entity, bool cancelOriginalTask = true);

    /// <summary>委托：为受托人建办理待办，默认可关闭原待办（共用事务 kit）。</summary>
    WfDataManagedResult Entrust(SQLBuilder kit, TaskEntrustedEntity entity, bool cancelOriginalTask = true);

    /// <summary>转办：结束当前办理待办（不计入会签完成），为接收人建待办并刷新节点汇总，不推进（共用事务 kit）。</summary>
    WfDataManagedResult Transfer( SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList targets);

    /// <summary>催办打开中的办理待办，不改变待办状态（共用事务 kit）。</summary>
    WfDataManagedResult UrgeOpenTasks( SQLBuilder kit, string taskId, FlowCommandContext context, ISet<string> filterUserIds = null);

    /// <summary>改派未办办理人并刷新节点汇总，不推进（共用事务 kit）。</summary>
    WfDataManagedResult ChangeAssignees( SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList newAssignees);

    /// <summary>向扁节点追加普通办理待办；会签或加签拓扑拒绝，不推进（共用事务 kit）。</summary>
    WfDataManagedResult AddAssignees( SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList addTargets);

    /// <summary>
    /// 协办：向当前扁节点追加协办席待办（role=1，无 ConsultSrc）；同角色打开待办去重；不刷新 Sign；不推进。
    /// </summary>
    WfDataManagedResult AddAssists(SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList addTargets);

    /// <summary>
    /// 知会：向当前扁节点追加知会席待办（role=2）；同角色打开待办去重；不刷新 Sign；不推进。
    /// </summary>
    WfDataManagedResult AddInforms(SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList addTargets);

    /// <summary>减签：取消指定人未办待办并刷新节点汇总，至少保留一人，不推进（共用事务 kit）。</summary>
    WfDataManagedResult RemoveAssignees( SQLBuilder kit, string taskId, FlowCommandContext context, PerformerList removeTargets);

    /// <summary>
    /// 认领/承办：或签下关闭他人（或同组）打开办理人待办，只留认领人席；不推进。
    /// </summary>
    WfDataManagedResult TakeOnExclusive(SQLBuilder kit, string taskId, FlowCommandContext context);

    /// <summary>
    /// 办理台显隐：若当前 Task 可 TakeOn，返回将被旁关的同伴待办；否则空列表。
    /// <paramref name="leaveJudgeType"/> 为解析到的 Leave（可能为空）。
    /// </summary>
    IList<TaskEntity> ListTakeOnPeersToClose(SQLBuilder kit, string taskId, out string leaveJudgeType);

    /// <summary>用打开的常规办理待办重建节点令牌上的办理人汇总（共用事务 kit）。</summary>
    void RefreshActivitySignFromOpenTasks( SQLBuilder kit, ActivityInstanceEntity activityInstance);

    /// <summary>取节点上打开的常规办理待办，不含沟通参与者（共用事务 kit）。</summary>
    List<TaskEntity> GetOpenApproverTasks( SQLBuilder kit, string processInstanceId, string activityInstanceId);

    /// <summary>沟通源待办下是否还有打开的参与者待办（共用事务 kit）。</summary>
    bool HasOpenParticipants(SQLBuilder kit, string consultSrcTaskId);

    /// <summary>取沟通源下打开的参与者待办（共用事务 kit）。</summary>
    List<TaskEntity> GetOpenParticipantsBySrc(SQLBuilder kit, string consultSrcTaskId);

    /// <summary>沟通：为选中人建参与者待办，不刷新节点办理人汇总（共用事务 kit）。</summary>
    WfDataManagedResult Consult( SQLBuilder kit, string srcTaskId, FlowCommandContext context, PerformerList targets);

    /// <summary>阅办：参与者只办结自己的办理待办（共用事务 kit）。</summary>
    WfDataManagedResult Acknowledge( SQLBuilder kit, string taskId, FlowCommandContext context);

    /// <summary>收回沟通：取消源待办下仍打开的参与者待办（共用事务 kit）。</summary>
    WfDataManagedResult RecallConsult( SQLBuilder kit, string srcTaskId, FlowCommandContext context);

    /// <summary>
    /// 节点离开：按 <see cref="RoleLeavePolicy"/> 处置同活动打开的协办/知会（缺省协办 Cancel、知会 Keep）。
    /// </summary>
    void CancelOpenParticipantsOnActivity(
        SQLBuilder kit,
        ActivityInstanceEntity activityInstance,
        FlowCommandContext context,
        RoleLeavePolicy policy = null);

    /// <summary>节点离开或会签已达时，关闭同节点剩余打开办理待办（共用事务 kit）。</summary>
    void CloseOpenApproverTasksOnActivity( SQLBuilder kit, ActivityInstanceEntity activityInstance, FlowCommandContext context, string preferredEndType = null, string completedSignId = null, string completedProxySignId = null);

    /// <summary>按多个节点令牌关闭打开的办理待办（共用事务 kit）。</summary>
    void CloseOpenApproverTasksOnActivityIds( SQLBuilder kit, string processInstanceId, IEnumerable<string> activityInstanceIds, FlowCommandContext context, string endType = null);

    /// <summary>取消受托办理待办，并为原责任人重建待办（自开连接）。</summary>
    void CancelEntrustedTask(string taskId);

    /// <summary>取消受托办理待办，并为原责任人重建待办（共用事务 kit）。</summary>
    void CancelEntrustedTask(SQLBuilder kit, string taskId);

    /// <summary>替换节点令牌上的办理人：取消原待办并按新名单重建（自开连接）。</summary>
    Boolean Replace(string activityInstanceId, List<TaskReplacedEntity> replaced, FlowCommandContext context);

    /// <summary>替换节点令牌上的办理人：取消原待办并按新名单重建（共用事务 kit）。</summary>
    void Replace(SQLBuilder kit, string activityInstanceId, List<TaskReplacedEntity> replaced, FlowCommandContext context);

    /// <summary>删除办理待办（自开连接）。</summary>
    bool Delete(string taskId);

    /// <summary>删除办理待办（共用事务 kit）。</summary>
    bool Delete(SQLBuilder kit, string taskId);
}
