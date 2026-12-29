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
/// 流程实例业务门面：按业务主键/定义键取实例、父子子流程判定，以及挂起/恢复/终止等生命周期。
/// 表 <c>sf_proc_instance</c>；热点状态列更新应走 Storage 专属 API，勿热路径整行 Update。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IProcessInstanceStorage"/>。
/// </summary>
public interface IProcessInstanceManager
{
    /// <summary>取业务当前有效流程实例（自开连接）。</summary>
    ProcessInstanceEntity GetProcessInstanceLatest(string bizPK, string processId, string version);

    /// <summary>取业务当前有效流程实例（共用事务 kit）。</summary>
    ProcessInstanceEntity GetProcessInstanceLatest( SQLBuilder kit, string bizPK, string processId, string version);

    /// <summary>按主键取流程实例（自开连接）。</summary>
    ProcessInstanceEntity GetById(string processInstanceId);

    /// <summary>按主键取流程实例（共用事务 kit）。</summary>
    ProcessInstanceEntity GetById(SQLBuilder kit, string processInstanceId);

    /// <summary>异步按主键取流程实例（共用事务 kit，可取消）。</summary>
    Task<ProcessInstanceEntity> GetByIdAsync( SQLBuilder kit, string processInstanceId, CancellationToken cancellationToken = default);

    /// <summary>由节点令牌主键取所属流程实例（自开连接）。</summary>
    ProcessInstanceEntity GetByActivity(string activityInstanceId);

    /// <summary>由节点令牌主键取所属流程实例（共用事务 kit）。</summary>
    ProcessInstanceEntity GetByActivity(SQLBuilder kit, string activityInstanceId);

    /// <summary>是否由节点令牌调起的子流程实例。</summary>
    bool IsSubProcess(ProcessInstanceEntity entity);

    /// <summary>取流程发起人（自开连接）。</summary>
    User GetProcessInitiator(string processInstanceId);

    /// <summary>取流程发起人（共用事务 kit）。</summary>
    User GetProcessInitiator(SQLBuilder kit, string processInstanceId);

    /// <summary>取业务当前有效流程实例（自开连接）。</summary>
    ProcessInstanceEntity GetProcessInstanceCurrent(string bizPK, string processId, string version);

    /// <summary>取业务当前有效流程实例（共用事务 kit）。</summary>
    ProcessInstanceEntity GetProcessInstanceCurrent( SQLBuilder kit, string bizPK, string processId, string version);

    /// <summary>取业务下全部有效流程实例（自开连接）。</summary>
    IEnumerable<ProcessInstanceEntity> GetProcessInstance(string bizPK);

    /// <summary>按业务、流程与版本取有效实例（共用事务 kit）。</summary>
    IEnumerable<ProcessInstanceEntity> GetProcessInstance( SQLBuilder kit, string bizPK, string processId, string version);

    /// <summary>取唯一有效子流程实例；没有则空，多条则失败（共用事务 kit）。</summary>
    ProcessInstanceEntity GetSubProcessInstance( SQLBuilder kit, string bizPK, string processId, string subProcessId);

    /// <summary>按唤起活动定义取唯一有效嵌套子流程；没有则空，多条则失败（共用事务 kit）。</summary>
    ProcessInstanceEntity GetSubProcessInstanceByInvokedActivity(
        SQLBuilder kit, string bizPK, string processId, string invokedActivityId);

    /// <summary>按被调活动实例取当前非终态子流程；没有则空，多条则失败。</summary>
    ProcessInstanceEntity GetOpenSubProcessByInvoked(SQLBuilder kit, string invokedActivityInstanceId);

    /// <summary>取业务下就绪或运行中的流程实例（自开连接）。</summary>
    ProcessInstanceEntity GetRunningProcessInstance(string bizPK, string processId);

    /// <summary>该调用节点下是否已有完成的子流程（共用事务 kit）。</summary>
    bool CheckSubProcessInstanceCompleted(SQLBuilder kit, string activityInstanceId, string activityId);

    /// <summary>插入流程实例，返回主键（自开连接）。</summary>
    string Insert(ProcessInstanceEntity entity);

    /// <summary>插入流程实例，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, ProcessInstanceEntity entity);

    /// <summary>Insert 后跑创建 Hook；<paramref name="context"/> 为发起命令袋。</summary>
    string Insert(SQLBuilder kit, ProcessInstanceEntity entity, FlowCommandContext context);

    /// <summary>更新流程实例（自开连接）。</summary>
    void Update(ProcessInstanceEntity entity);

    /// <summary>更新流程实例（共用事务 kit）。</summary>
    void Update(SQLBuilder kit, ProcessInstanceEntity entity);

    /// <summary>组装运行中流程实例（不落库）；子流程节点时写入调用节点令牌。kit 可空，供创建钩子参加同一事务。</summary>
    ProcessInstanceEntity CreateNewProcessInstanceObject( FlowCommandContext context, ProcessEntity processEntity, SubProcessNode subProcessNode = null, SQLBuilder kit = null);

    /// <summary>将运行中流程实例办结为已完成（自开连接）。</summary>
    ProcessInstanceEntity Complete(string processInstanceId, FlowCommandContext context);

    /// <summary>将运行中流程实例办结为已完成（共用事务 kit）。</summary>
    ProcessInstanceEntity Complete(SQLBuilder kit, string processInstanceId, FlowCommandContext context);

    /// <summary>挂起运行中流程实例（自开连接）。</summary>
    void Suspend(string processInstanceId, FlowCommandContext context);

    /// <summary>挂起运行中流程实例（共用事务 kit）。</summary>
    void Suspend(SQLBuilder kit, string processInstanceId, FlowCommandContext context);

    /// <summary>将挂起的流程实例恢复为运行（自开连接）。</summary>
    void Resume(string processInstanceId, FlowCommandContext context);

    /// <summary>将挂起的流程实例恢复为运行（共用事务 kit）。</summary>
    void Resume(SQLBuilder kit, string processInstanceId, FlowCommandContext context);

    /// <summary>把调用节点下挂起的子流程拉回运行（共用事务 kit）。</summary>
    void RecallSubProcess(SQLBuilder kit, string invokedActivityInstanceId, FlowCommandContext context);

    /// <summary>把已完成流程实例恢复为运行（共用事务 kit）。</summary>
    void Reverse(SQLBuilder kit, string processInstanceId, FlowCommandContext currentUser);

    /// <summary>独立取消命令，要求 ProcessInstanceId。委托 WorkflowService.CancelProcess，成功返回 true，失败抛出异常。</summary>
    bool Cancel(FlowCommandContext context);

    /// <summary>取消运行中流程实例并标记录无效（命令内部共用事务 kit）。</summary>
    bool Cancel(SQLBuilder kit, FlowCommandContext context);

    /// <summary>独立作废命令，要求 ProcessInstanceId。委托 WorkflowService.DiscardProcess，成功返回 true，失败抛出异常。</summary>
    bool Discard(FlowCommandContext context);

    /// <summary>按实例 ID 作废实例（命令内部共用事务 kit）。</summary>
    void Discard(SQLBuilder kit, FlowCommandContext context);

    /// <summary>独立终止命令，要求 ProcessInstanceId。委托 WorkflowService.TerminateProcess，成功返回 true，失败抛出异常。</summary>
    bool Terminate(FlowCommandContext context);

    /// <summary>终止未结束流程实例，并收口其节点令牌与办理待办；办理人取传入用户（共用事务 kit）。</summary>
    bool Terminate(SQLBuilder kit, ProcessInstanceEntity entity, string userId, string userName);

    /// <summary>终止未结束流程实例，并收口其节点令牌与办理待办（共用事务 kit）。</summary>
    bool Terminate(SQLBuilder kit, ProcessInstanceEntity entity, FlowCommandContext context);

    /// <summary>为未结束流程实例写入到期时间（自开连接）。</summary>
    bool SetOverdue(string processInstanceId, DateTime overdueDateTime, FlowCommandContext context);

    /// <summary>为未结束流程实例写入到期时间（共用事务 kit）。</summary>
    bool SetOverdue(SQLBuilder kit, string processInstanceId, DateTime overdueDateTime, FlowCommandContext context);

    /// <summary>删除已作废流程实例及其节点令牌、办理待办、轨迹与变量；强制时不限状态（自开连接）。</summary>
    bool Delete(string processInstanceId, bool isForced = false);

    /// <summary>删除已作废流程实例及其节点令牌、办理待办、轨迹与变量；强制时不限状态（共用事务 kit）。</summary>
    bool Delete(SQLBuilder kit, string processInstanceId, bool isForced = false);

    /// <summary>按流程与版本强制删除对应实例（自开连接）。</summary>
    bool Delete(string processId, string version);
}
