using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using sailflow.hub.Form;
using sailflow.hub.Resource;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.data;
using sailflow.result;
using sailflow.xml;

namespace sailflow.service
{
    /// <summary>
    /// H · 工作流服务表面：定义查询、下一跳/办理树、启动与流转等对外命令入口。
    /// 无状态薄转发；实际编排经 Runtime/Mediator 工厂与 Manager，不在此持 Runner 建造态。
    /// </summary>
    public interface IWorkflowService
    {
        /// <summary>取流程首个人工/业务活动。</summary>
        Activity GetFirstActivity(string processId, string version);
        /// <summary>按活动 Id 取设计活动实体。</summary>
        Activity GetActivityEntity(string processId, string version, string actvityId);
        /// <summary>取指定活动的下一活动（结构层简单出边）。</summary>
        Activity GetNextActivity(string processId, string version, string activityId);
        /// <summary>取流程任务类活动列表。</summary>
        IList<Activity> GetTaskActivityList(string processId, string version);
        /// <summary>按定义行主键取任务节点列表（非流程设计定义键 ProcessId）。</summary>
        IList<Activity> GetTaskActivityListByProcessDefId(string processDefId);
        /// <summary>取全部任务活动，含会签与子流程。</summary>
		IList<Activity> GetAllTaskActivityList(string processId, string version);
        /// <summary>取活动绑定角色。</summary>
        IList<Role> GetActivityRoles(string processId, string version, string activityId);
        /// <summary>简单模式：按待办取下一步首节点。</summary>
        NodeView GetNextActivity(string taskId, IDictionary<string, string> condition = null);
        /// <summary>简单模式：按办理上下文取下一步首节点。</summary>
        NodeView GetNextActivity(FlowCommandContext context, IDictionary<string, string> condition = null);
        /// <summary>按定义与条件取下一步节点树。</summary>
        IList<NodeView> GetNextActivityTree(string processId, string version, string activityId, IDictionary<string, string> condition);

        /// <summary>按待办取下一步活动树。</summary>
        IList<NodeView> GetNextActivityTree(string taskId, IDictionary<string, string> condition = null);
        /// <summary>按待办取下一步活动树的异步版本。</summary>
        Task<IList<NodeView>> GetNextActivityTreeAsync(string taskId, IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>按命令上下文取下一步活动树。</summary>
        IList<NodeView> GetNextActivityTree(FlowCommandContext context, IDictionary<string, string> condition = null);
        /// <summary>按命令上下文取下一步活动树的异步版本。</summary>
        Task<IList<NodeView>> GetNextActivityTreeAsync(FlowCommandContext context, IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>按待办取下一步活动列表。</summary>
        IList<Activity> GetNextActivityList(string taskId,
            IDictionary<string, string> condition = null);

        /// <summary>按待办取下一步活动列表的异步版本。</summary>
        Task<IList<Activity>> GetNextActivityListAsync(string taskId, 
            IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>按命令上下文取下一步活动列表。</summary>
        IList<Activity> GetNextActivityList(FlowCommandContext context,
            IDictionary<string, string> condition = null);

        /// <summary>按命令上下文取下一步活动列表的异步版本。</summary>
        Task<IList<Activity>> GetNextActivityListAsync(FlowCommandContext context,
            IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>下一步活动-角色-用户树。</summary>
        IList<NodeView> GetNextActivityRoleUserTree(FlowCommandContext context, IDictionary<string, string> condition = null);
        /// <summary>下一步活动-角色-用户树的异步版本。</summary>
        Task<IList<NodeView>> GetNextActivityRoleUserTreeAsync(FlowCommandContext context, IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 业务层获取「下一步」统一入口：结构、角色与用户等完整信息。
        /// 界面/业务请优先本方法，勿直接依赖 <see cref="IProcessModel"/> 结构层 API。
        /// </summary>
        NextStepInfo GetNextStepInfo(FlowCommandContext context, IDictionary<string, string> condition = null);
        /// <summary>业务层下一步信息的异步版本。</summary>
        Task<NextStepInfo> GetNextStepInfoAsync(FlowCommandContext context, IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>启动时第一步活动-角色-用户树。</summary>
        IList<NodeView> GetFirstActivityRoleUserTree(FlowCommandContext context, IDictionary<string, string> condition = null);
        /// <summary>启动时第一步活动-角色-用户树的异步版本。</summary>
        Task<IList<NodeView>> GetFirstActivityRoleUserTreeAsync(FlowCommandContext context, IDictionary<string, string> condition = null, CancellationToken cancellationToken = default);

        /// <summary>可退上一跳活动树。</summary>
        IList<NodeView> GetPreviousActivityTree(FlowCommandContext context);
        /// <summary>可退上一跳活动树的异步版本。</summary>
        Task<IList<NodeView>> GetPreviousActivityTreeAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>上一跳业务信息（含网关越过等）。</summary>
        PreviousStepInfo GetPreviousStepInfo(FlowCommandContext context);
        /// <summary>上一跳业务信息的异步版本。</summary>
        Task<PreviousStepInfo> GetPreviousStepInfoAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>加签步骤信息。</summary>
        SignForwardStepInfo GetSignForwardStepInfo(FlowCommandContext context);

        /// <summary>重置指定流程版本的模型缓存。</summary>
        void ResetCache(string processId, string version = null);

        /// <summary>已过时：请改用 <see cref="RunProcess"/>。</summary>
        [Obsolete("replaced by the new method RunProcess()")]
        WfExecutedResult RunProcessApp(FlowCommandContext context);

        /// <summary>启动流程。</summary>
        WfExecutedResult StartProcess(FlowCommandContext context);
        /// <summary>启动流程的异步版本。</summary>
        Task<WfExecutedResult> StartProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>消息启动流程。</summary>
        WfExecutedResult StartProcessByMessage(FlowCommandContext context);
        /// <summary>消息启动流程的异步版本。</summary>
        Task<WfExecutedResult> StartProcessByMessageAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>人工办理推进（同意/发送等）。</summary>
        WfExecutedResult RunProcess(FlowCommandContext context);
        /// <summary>人工办理推进的异步版本。</summary>
        Task<WfExecutedResult> RunProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>自动节点连续跑。</summary>
        WfExecutedResult RunProcessAuto(FlowCommandContext context);
        /// <summary>自动节点连续跑的异步版本。</summary>
        Task<WfExecutedResult> RunProcessAutoAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>撤回。</summary>
        WfExecutedResult WithdrawProcess(FlowCommandContext context);
        /// <summary>撤回的异步版本。</summary>
        Task<WfExecutedResult> WithdrawProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>退回。</summary>
        WfExecutedResult SendBackProcess(FlowCommandContext context);
        /// <summary>退回的异步版本。</summary>
        Task<WfExecutedResult> SendBackProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>退回后重发。</summary>
        WfExecutedResult ResendProcess(FlowCommandContext context);
        /// <summary>退回后重发的异步版本。</summary>
        Task<WfExecutedResult> ResendProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>修订。</summary>
        WfExecutedResult ReviseProcess(FlowCommandContext context);
        /// <summary>修订的异步版本。</summary>
        Task<WfExecutedResult> ReviseProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>驳回。</summary>
        WfExecutedResult RejectProcess(FlowCommandContext context);
        /// <summary>驳回的异步版本。</summary>
        Task<WfExecutedResult> RejectProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>关闭流程。</summary>
        WfExecutedResult CloseProcess(FlowCommandContext context);
        /// <summary>关闭流程的异步版本。</summary>
        Task<WfExecutedResult> CloseProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>返签。</summary>
        WfExecutedResult ReverseProcess(FlowCommandContext context);
        /// <summary>返签的异步版本。</summary>
        Task<WfExecutedResult> ReverseProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>跳转。</summary>
        WfExecutedResult JumpProcess(FlowCommandContext context, JumpOptionEnum jumpOption = JumpOptionEnum.Default);
        /// <summary>跳转的异步版本。</summary>
        Task<WfExecutedResult> JumpProcessAsync(FlowCommandContext context, JumpOptionEnum jumpOption = JumpOptionEnum.Default, CancellationToken cancellationToken = default);

        /// <summary>加签。</summary>
        WfExecutedResult SignForwardProcess(FlowCommandContext context);
        /// <summary>加签的异步版本。</summary>
        Task<WfExecutedResult> SignForwardProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 转办：结束本人待办，在本节点为指定人创建待办，不发生节点流转。
        /// 目标人取自 <c>NextActivityPerformers</c>（任意 ActivityId 键下的 Performer 列表）。
        /// </summary>
        WfExecutedResult TransferProcess(FlowCommandContext context);
        /// <summary>转办的异步版本。</summary>
        Task<WfExecutedResult> TransferProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 办理统一壳：对 <paramref name="items"/> 逐条调既有单笔 Lane（同 PI 串行；跨实例有限并行）。
        /// 入参与单笔同构；结果为逐条账本，与通知 Outcome 分簿。会签席不另禁批（C30）。
        /// </summary>
        Task<BulkExecutedResult> ExecuteAsync(
            FlowOperation operation,
            List<FlowCommandContext> items,
            BulkExecuteOptions opts = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 减签：取消指定办理人在本节点的未办待办，不发生节点流转。
        /// 定位活动靠 <c>TaskId</c>；移除对象取自 <c>NextActivityPerformers</c>。至少保留一名打开待办。
        /// </summary>
        WfExecutedResult RemoveAssigneeProcess(FlowCommandContext context);
        /// <summary>减签的异步版本。</summary>
        Task<WfExecutedResult> RemoveAssigneeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 认领/承办：仅 Leave=Race/GroupRace；旁关他人（或同组）打开待办、只留自己，不发生节点流转。
        /// 定位靠 <c>TaskId</c>。
        /// </summary>
        WfExecutedResult TakeOnProcess(FlowCommandContext context);
        /// <summary>认领/承办的异步版本。</summary>
        Task<WfExecutedResult> TakeOnProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 改派：用 <c>NextActivityPerformers</c> 作为当前节点新办理人全集（差量关旧/建新），不发生节点流转。
        /// 定位活动靠 <c>TaskId</c>。
        /// </summary>
        WfExecutedResult ChangeAssigneeProcess(FlowCommandContext context);
        /// <summary>改派的异步版本。</summary>
        Task<WfExecutedResult> ChangeAssigneeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 加人：向当前扁节点追加普通办理人待办（增量）；不改 Leave、不压加签栈、不发生节点流转。
        /// 定位活动靠 <c>TaskId</c>；新人取自 <c>NextActivityPerformers</c>。
        /// </summary>
        WfExecutedResult AddAssigneeProcess(FlowCommandContext context);
        /// <summary>加人的异步版本。</summary>
        Task<WfExecutedResult> AddAssigneeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 协办：向当前扁节点追加协办席待办（role=1，无 ConsultSrc、不锁主办）。
        /// 定位活动靠 <c>TaskId</c>；新人取自 <c>NextActivityPerformers</c>。
        /// </summary>
        WfExecutedResult AddAssistProcess(FlowCommandContext context);
        /// <summary>协办的异步版本。</summary>
        Task<WfExecutedResult> AddAssistProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 知会：向当前扁节点追加知会席待办（role=2，无意见、不锁主办）。
        /// 定位活动靠 <c>TaskId</c>；新人取自 <c>NextActivityPerformers</c>。
        /// </summary>
        WfExecutedResult AddInformProcess(FlowCommandContext context);
        /// <summary>知会的异步版本。</summary>
        Task<WfExecutedResult> AddInformProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 催办：对当前节点未办待办发催办通知（不改状态、不流转）。
        /// <c>TaskId</c> 定位活动；可选 <c>NextActivityPerformers</c> 限定对象（空=全部打开待办）。
        /// </summary>
        WfExecutedResult UrgeProcess(FlowCommandContext context);
        /// <summary>催办的异步版本。</summary>
        Task<WfExecutedResult> UrgeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 委派：本人待办交一人代办；受托人办结后自动回转原责任人（不推进）。≠ Transfer。
        /// <c>TaskId</c> + <c>NextActivityPerformers</c>（取首个有效用户）。
        /// </summary>
        WfExecutedResult DelegateProcess(FlowCommandContext context);
        /// <summary>委派的异步版本。</summary>
        Task<WfExecutedResult> DelegateProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>
        /// 沟通：为选中人建参与者待办（阅办）；锁定发起人审批直至全员阅办或收回。
        /// <c>TaskId</c> + <c>NextActivityPerformers</c>。
        /// </summary>
        WfExecutedResult ConsultProcess(FlowCommandContext context);
        /// <summary>沟通的异步版本。</summary>
        Task<WfExecutedResult> ConsultProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>阅办：参与者办结自己的沟通待办。<c>TaskId</c>。</summary>
        WfExecutedResult AcknowledgeProcess(FlowCommandContext context);
        /// <summary>阅办的异步版本。</summary>
        Task<WfExecutedResult> AcknowledgeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>收回沟通：取消源 Task 下未关闭的参与者待办。<c>TaskId</c>=发起人审批待办。</summary>
        WfExecutedResult RecallConsultProcess(FlowCommandContext context);
        /// <summary>收回沟通的异步版本。</summary>
        Task<WfExecutedResult> RecallConsultProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>标记任务同意（审批决策）。</summary>
        void AgreeTask(string taskId);
        /// <summary>标记任务拒绝（审批决策）。</summary>
        void RefuseTask(string taskId);

        /// <summary>挂起：<c>context.TaskId</c> 定位实例；走 Lifecycle 动作骨架（Gate/Hook）。</summary>
        WfExecutedResult SuspendProcess(FlowCommandContext context);
        /// <summary>挂起的异步版本。</summary>
        Task<WfExecutedResult> SuspendProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);
        /// <summary>恢复：<c>context.ProcessInstanceId</c> 定位实例。</summary>
        WfExecutedResult ResumeProcess(FlowCommandContext context);
        /// <summary>恢复的异步版本。</summary>
        Task<WfExecutedResult> ResumeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default);

        /// <summary>兼容：按 taskId 挂起，成功返回 true。</summary>
        Boolean SuspendProcess(string taskId, FlowCommandContext context);
        /// <summary>兼容：按 processInstanceId 恢复，成功返回 true。（参数名历史为 activityInstanceId，实为流程实例 Id）</summary>
        Boolean ResumeProcess(string processInstanceId, FlowCommandContext context);

        /// <summary>取消：BizPK+ProcessId(+Version)；Lifecycle 族。</summary>
        WfExecutedResult CancelProcess(FlowCommandContext canceler);
        /// <summary>取消的异步版本。</summary>
        Task<WfExecutedResult> CancelProcessAsync(FlowCommandContext canceler, CancellationToken cancellationToken = default);
        /// <summary>作废：BizPK+ProcessId(+Version)；Lifecycle 族。</summary>
        WfExecutedResult DiscardProcess(FlowCommandContext discarder);
        /// <summary>作废的异步版本。</summary>
        Task<WfExecutedResult> DiscardProcessAsync(FlowCommandContext discarder, CancellationToken cancellationToken = default);
        /// <summary>终止：ProcessInstanceId 或 BizPK+ProcessId；Lifecycle 族。</summary>
        WfExecutedResult TerminateProcess(FlowCommandContext terminator);
        /// <summary>终止的异步版本。</summary>
        Task<WfExecutedResult> TerminateProcessAsync(FlowCommandContext terminator, CancellationToken cancellationToken = default);
        /// <summary>将待办标为已读。</summary>
        Boolean SetTaskRead(FlowCommandContext context);
        /// <summary>委托待办；可选取消原待办。</summary>
        WfDataManagedResult EntrustTask(TaskEntrustedEntity entrusted, bool cancalOriginalTask = true);
        /// <summary>取消委托。</summary>
        void CancelEntrustedTask(string id);
        /// <summary>替换待办办理人集合。</summary>
        Boolean ReplaceTask(string taskId, List<TaskReplacedEntity> replaced, FlowCommandContext context);
        /// <summary>设置流程逾期时间。</summary>
        Boolean SetProcessOverdue(string processInstanceId, DateTime overdueDateTime, FlowCommandContext context);
        /// <summary>标记活动作业定时已完成。</summary>
        void SetActivityJobTimerCompleted(string activityInstanceId);
        /// <summary>标记流程作业定时已完成。</summary>
        void SetProcessJobTimerCompleted(string processInstanceId);
        /// <summary>保存流程实例变量。无 kit，自开连接。</summary>
        string SaveProcessVariable(ProcessVariableEntity entity);
        /// <summary>保存流程实例变量。传入 kit，共用事务。</summary>
        string SaveProcessVariable(mooSQL.data.SQLBuilder kit, ProcessVariableEntity entity);

        /// <summary>取流程发起人。无 kit，自开连接。</summary>
        User GetProcessInitiator(string processInstanceId);
        /// <summary>取流程发起人。传入 kit，共用事务。</summary>
        User GetProcessInitiator(mooSQL.data.SQLBuilder kit, string processInstanceId);

        /// <summary>按待办 Id 取任务视图。</summary>
        TaskViewEntity GetTaskView(string taskId);
        /// <summary>按流程实例与活动实例取任务视图。</summary>
        TaskViewEntity GetTaskView(string processInstanceId, string activityInstanceId);
        /// <summary>按业务主键、流程键与用户取任务视图。</summary>
        TaskViewEntity GetTaskView(string bizPK, string processId, string userId);
        /// <summary>已过时：请改用 GetRunningTask；内部前进路径遗留。</summary>
        [Obsolete("replaced by the GetRunningTask, mainly used to run forward method internal")]
        ActivityInstanceEntity GetRunningNode(FlowCommandContext context);

        /// <summary>取当前运行中的流程实例。</summary>
        ProcessInstanceEntity GetRunningProcessInstance(FlowCommandContext context);
        /// <summary>按 Id 取流程实例。</summary>
        ProcessInstanceEntity GetProcessInstance(string processInstanceId);
        /// <summary>按业务主键列流程实例。</summary>
        IList<ProcessInstanceEntity> GetProcessInstanceListByBizPK(string bizPK);
        /// <summary>按活动实例反查流程实例。</summary>
        ProcessInstanceEntity GetProcessInstanceByActivity(string activityInstanceId);
        /// <summary>更新流程实例。</summary>
        void UpdateProcessInstance(ProcessInstanceEntity entity);

        /// <summary>列流程下全部活动实例。</summary>
        IList<ActivityInstanceEntity> GetActivityInstanceList(string processInstanceId);
        /// <summary>列从指定活动实例出发的目标活动实例。</summary>
        IList<ActivityInstanceEntity> GetTargetActivityInstanceList(string fromActivityInstanceId);
        /// <summary>按 Id 取活动实例。</summary>
        ActivityInstanceEntity GetActivityInstance(string activityInstanceId);
        /// <summary>按定义行主键取流程定义。</summary>
        ProcessEntity GetProcessById(string id);
        /// <summary>取启用中的流程定义。</summary>
        ProcessEntity GetProcessUsing(string processId);
        /// <summary>按设计键与版本取流程定义。</summary>
        ProcessEntity GetProcessByVersion(string processId, string version);
        /// <summary>按名称取流程定义。</summary>
        ProcessEntity GetProcessByName(string processName, string version = null);
        /// <summary>按编码取流程定义。</summary>
        ProcessEntity GetProcessByCode(string processCode, string version = null);
        /// <summary>列出全部流程定义。</summary>
        IList<ProcessEntity> GetProcessList();

        /// <summary>取流程定义文件。无 kit，自开连接。</summary>
        ProcessFileEntity GetProcessFile(string processId, string version);
        /// <summary>取流程定义文件。传入 kit，共用事务。</summary>
        ProcessFileEntity GetProcessFile(mooSQL.data.SQLBuilder kit, string processId, string version);
        /// <summary>按文件主键取流程定义文件。</summary>
        ProcessFileEntity GetProcessFileById(string id);
        /// <summary>保存流程定义文件。</summary>
        void SaveProcessFile(ProcessFileEntity entity);

        /// <summary>创建流程定义。</summary>
        string CreateProcess(ProcessEntity entity);
        /// <summary>创建流程新版本。</summary>
        string CreateProcessVersion(ProcessEntity entity);
        /// <summary>由 XML 内容创建流程文件实体。</summary>
        ProcessFileEntity CreateProcessByXML(string xmlContent);
        /// <summary>插入流程定义行。</summary>
        string InsertProcess(ProcessEntity entity);
        /// <summary>更新流程定义。</summary>
        void UpdateProcess(ProcessEntity entity);
        /// <summary>更新流程启用状态。</summary>
        void UpdateProcessUsingState(string processId, string version, byte usingState);
        /// <summary>升级流程版本号。</summary>
        void UpgradeProcess(string processId, string version, string newVersion);
        /// <summary>按设计键+版本删除流程定义。</summary>
        void DeleteProcess(string processId, string version);
        /// <summary>按定义行主键删除流程定义。</summary>
		void DeleteProcess(string id);
        /// <summary>按流程设计定义键 + 版本删除该定义下全部运转实例及关联数据。</summary>
        bool DeleteProcessInstances(string processId, string version);
        /// <summary>导入流程 XML。</summary>
        void ImportProcess(string xmlContent);
        /// <summary>校验流程定义。</summary>
        ProcessValidateResult ValidateProcess(ProcessEntity processValidateEntity);

        /// <summary>全部角色。</summary>
        IList<Role> GetRoleAll();
        /// <summary>流程绑定角色。</summary>
        IList<Role> GetRoleByProcess(string processId, string version);
        /// <summary>流程角色及用户列表。</summary>
        IList<Role> GetRoleUserListByProcess(string processId, string version);
        /// <summary>全部用户。</summary>
        IList<User> GetUserAll();
        /// <summary>角色下用户。</summary>
        IList<User> GetUserListByRole(string roleId);
        /// <summary>由节点视图构造办理人列表。</summary>
        PerformerList GetPerformerList(NodeView nextNode);

        /// <summary>全部表单。</summary>
        IList<Form> GetFormAll();
        /// <summary>流程表单列表。</summary>
        IList<Form> GetFormList(string processId, string version);
        /// <summary>按查询取表单及字段在活动上的编辑权限。</summary>
        IList<Form> GetFormFieldEditComp(FieldQuery query);

        /// <summary>按查询条件列流程实例变量。无 kit，自开连接。</summary>
        IList<ProcessVariableEntity> GetProcessVariableList(ProcessVariableQuery query);
        /// <summary>按查询条件列流程实例变量。传入 kit，共用事务。</summary>
        IList<ProcessVariableEntity> GetProcessVariableList(mooSQL.data.SQLBuilder kit, ProcessVariableQuery query);
        /// <summary>按查询条件取单条流程实例变量。无 kit，自开连接。</summary>
        ProcessVariableEntity GetProcessVariable(ProcessVariableQuery query);
        /// <summary>按查询条件取单条流程实例变量。传入 kit，共用事务。</summary>
        ProcessVariableEntity GetProcessVariable(mooSQL.data.SQLBuilder kit, ProcessVariableQuery query);
        /// <summary>按流程键与变量 Id 取实例变量。</summary>
        ProcessVariableEntity GetProcessVariable(string processId, string variableId);
        /// <summary>校验流程实例变量是否满足表达式。</summary>
        Boolean ValidateProcessVariable(string processInstanceId, string expression);
        /// <summary>删除流程实例变量。</summary>
        void DeleteProcessVariable(string processId, string variableId);

        /// <summary>列变量定义（sf_variable）。</summary>
        IList<VariableEntity> GetVariableDefinitionList(string processId, string version, string activityId);
        /// <summary>按主键取变量定义。</summary>
        VariableEntity GetVariableDefinition(string id);
        /// <summary>保存变量定义。</summary>
        string SaveVariableDefinition(VariableEntity entity);
        /// <summary>删除变量定义。</summary>
        void DeleteVariableDefinition(string id);
        /// <summary>整表替换保存活动变量定义列表。</summary>
        void SaveVariableDefinitionList(string processId, string version, string activityId, IList<VariableEntity> list);

        /// <summary>列规则集。</summary>
        IList<RuleSetEntity> GetRuleSetList();
        /// <summary>按编码取规则集。</summary>
        RuleSetEntity GetRuleSet(string ruleSetCode);
        /// <summary>保存规则集。</summary>
        string SaveRuleSet(RuleSetEntity entity);
        /// <summary>按编码删除规则集。</summary>
        void DeleteRuleSet(string ruleSetCode);

        // 链式建造见 SailClient.CreateRunBuilder（B）；本接口仅为无状态执行（吃 FlowCommandContext）。
    }
}
