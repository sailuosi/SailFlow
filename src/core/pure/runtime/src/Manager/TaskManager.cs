
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.utils;
using sailflow.hooks;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.log;
using sailflow.run;
using sailflow.storage;


namespace sailflow.data
{
    /// <summary>
    /// 任务管理类：包括任务及任务视图对象
    /// </summary>
    public class TaskManager : ITaskManager
    {
        public TaskManager(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        protected SailClient Sail { get; }

        protected ITaskStorage Storage =>
            Sail.Storages.GetRequired<ITaskStorage>();

        Exception FailThrow(Exception ex, string op, string detail = null)
        {
            SailFailLog.Exception(Sail, SailLogCategories.Engine, "Task." + op, ex, detail);
            return ex;
        }
        
        #region TaskView 任务视图
        /// <summary>
        /// 根据任务ID获取任务视图
        /// </summary>
        public TaskViewEntity GetTaskView(string taskId)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskView(kit, taskId);
        }

        public TaskViewEntity GetTaskView(SQLBuilder kit, string taskId)
            => Storage.GetViewById(kit, taskId);

        /// <summary>
        /// 异步按任务 Id 取任务视图（Clip，可取消）。
        /// </summary>
        public Task<TaskViewEntity> GetTaskViewAsync(
            SQLBuilder kit,
            string taskId,
            CancellationToken cancellationToken = default)
            => Storage.GetViewByIdAsync(kit, taskId, cancellationToken);

        /// <summary>
        /// 获取任务
        /// </summary>
        public TaskEntity GetTask(string taskId)
        {
            var kit = Sail.UseRunSQL();
            return GetTask(kit, taskId);
        }

        public TaskEntity GetTask(SQLBuilder kit, string taskId)
            => Storage.GetById(kit, taskId);

        /// <summary>
        /// 根据流程信息获取任务
        /// </summary>
        public List<TaskEntity> GetTaskListByActivity(string processInstanceId, string activityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskListByActivity(kit, processInstanceId, activityInstanceId);
        }

        public List<TaskEntity> GetTaskListByActivity(SQLBuilder kit, string processInstanceId, string activityInstanceId)
            => Storage.ListByActivity(kit, processInstanceId, activityInstanceId)?.ToList()
               ?? new List<TaskEntity>();

        /// <summary>按多个活动实例 Id 拉取任务（Leave Seats 投影用）。</summary>
        public List<TaskEntity> GetTaskListByActivityIds(
            SQLBuilder kit,
            string processInstanceId,
            IEnumerable<string> activityInstanceIds)
        {
            var ids = activityInstanceIds?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<string>();
            return Storage.ListByActivityIds(kit, processInstanceId, ids)?.ToList()
                   ?? new List<TaskEntity>();
        }

        /// <summary>
        /// 根据流程信息获取任务
        /// </summary>
        public TaskEntity GetTaskByActivity(string processInstanceId, string activityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskByActivity(kit, processInstanceId, activityInstanceId);
        }

        public TaskEntity GetTaskByActivity(SQLBuilder kit, string processInstanceId, string activityInstanceId)
        {
            var list = GetTaskListByActivity(kit, processInstanceId, activityInstanceId);
            return list.Count > 0 ? list[0] : null;
        }

        /// <summary>
        /// 根据流程信息获取任务
        /// </summary>
        public TaskViewEntity GetTaskViewByActivity(string processInstanceId, string activityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskViewByActivity(kit, processInstanceId, activityInstanceId);
        }

        public TaskViewEntity GetTaskViewByActivity(SQLBuilder kit, string processInstanceId, string activityInstanceId)
        {
            var list = Storage.ListViewsByActivity(kit, processInstanceId, activityInstanceId);
            return list != null && list.Count > 0 ? list[0] : null;
        }

        /// <summary>
        /// 异步按活动实例取任务视图（可取消）。
        /// </summary>
        public async Task<TaskViewEntity> GetTaskViewByActivityAsync(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId,
            CancellationToken cancellationToken = default)
        {
            var list = await Storage.ListViewsByActivityAsync(
                kit, processInstanceId, activityInstanceId, cancellationToken).ConfigureAwait(false);
            return list != null && list.Count > 0 ? list[0] : null;
        }

        #endregion

        #region Get the current user's processing tasks 获取当前用户的办理任务
        /// <summary>
        /// 获取我的任务
        /// </summary>
        public TaskViewEntity GetTaskOfMineByActivityInstance(string activityInstanceId, string userId)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskOfMineByActivityInstance(kit, activityInstanceId, userId);
        }

        public TaskViewEntity GetTaskOfMineByActivityInstance(SQLBuilder kit,
            string activityInstanceId,
            string userId)
        {
            var list = Storage.ListMineViewsByActivityInstance(kit, activityInstanceId, userId)?.ToList()
                       ?? new List<TaskViewEntity>();
            return ResolveTaskOfMineByActivityInstance(list, activityInstanceId);
        }

        /// <summary>
        /// 异步获取当前用户在活动实例上的办理任务（可取消）。
        /// </summary>
        public async Task<TaskViewEntity> GetTaskOfMineByActivityInstanceAsync(
            SQLBuilder kit,
            string activityInstanceId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var list = (await Storage.ListMineViewsByActivityInstanceAsync(
                    kit, activityInstanceId, userId, cancellationToken).ConfigureAwait(false))
                ?.ToList()
                ?? new List<TaskViewEntity>();
            return ResolveTaskOfMineByActivityInstance(list, activityInstanceId);
        }

        private TaskViewEntity ResolveTaskOfMineByActivityInstance(
            List<TaskViewEntity> list, string activityInstanceId)
        {
            if (list.Count == 0)
            {
                var message = Sail.Messages.GetEngineMessage("taskmanager.gettaskofmine.error");
                throw FailThrow(new WorkflowException(
                    string.Format("{0}，ActivityInstanceId: {1}", message, activityInstanceId.ToString())
                ), "GetTaskOfMine");
            }
            if (list.Count > 1)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.gettaskofmine.toomoretasks.error")), "GetTaskOfMine");
            }
            return list[0];
        }

        /// <summary>
        /// 根据应用实例、流程GUID，办理用户Id获取任务列表
        /// </summary>
        public TaskViewEntity GetTaskOfMine(string bizPK, string processId, string userId)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskOfMine(kit, bizPK, processId, userId);
        }

        public TaskViewEntity GetTaskOfMine(SQLBuilder kit,
            string bizPK,
            string processId,
            string userId)
        {
            var list = Storage.ListMineViewsByBizProcess(kit, bizPK, processId, userId)?.ToList()
                       ?? new List<TaskViewEntity>();

            if (list.Count == 0)
            {
                var message = Sail.Messages.GetEngineMessage("taskmanager.gettaskofmine.error");
                throw FailThrow(new WorkflowException(
                    string.Format("{0}，BizPK: {1}", message, bizPK.ToString())
                ), "GetTaskOfMine");
            }
            if (list.Count > 1)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.gettaskofmine.toomoretasks.error")), "GetTaskOfMine");
            }
            return list[0];
        }

        /// <summary>
        /// 获取任务视图
        /// </summary>
        public TaskViewEntity GetTaskOfMine(FlowCommandContext context)
        {
            var kit = Sail.UseRunSQL();
            return GetTaskOfMine(kit, context);
        }

        public TaskViewEntity GetTaskOfMine(SQLBuilder kit, FlowCommandContext context)
        {
            if (context.TaskId != null)
                return GetTaskView(kit, context.TaskId);
            return GetTaskOfMine(kit, context.BizPK, context.ProcessId, context.UserId);
        }

        /// <summary>
        /// 判断任务是否属于某个用户
        /// </summary>
        public bool IsMine(TaskViewEntity entity, string userId)
        {
            if (entity == null || string.IsNullOrEmpty(userId))
                return false;
            // Fake/Dept/… 非人主体：不走 SignId==UserId（T5）
            if (!SignKindHelper.IsPerson(entity.SignKind))
                return false;
            return string.Equals(entity.SignId, userId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 判断任务处于运行状态
        /// </summary>
        public Boolean CheckTaskStateInRunningState(TaskViewEntity task)
        {
            if (task == null)
                return false;
            // 可推进：待办 Waiting|Reading 且活动 Ready|Running（闭态一律 false）
            if (task.TaskState != (short)TaskStateEnum.Waiting
                && task.TaskState != (short)TaskStateEnum.Reading)
                return false;
            if (task.ActivityState != (short)ActivityStateEnum.Ready
                && task.ActivityState != (short)ActivityStateEnum.Running)
                return false;
            if (task.ProcessState != null
                && task.ProcessState != (short)ProcessStateEnum.Running)
                return false;
            return true;
        }

        /// <summary>
        /// 判断任务处于待办或运行状态
        /// </summary>
        private Boolean CheckTaskStateInToDoState(TaskViewEntity task)
        {
            var isInToDoState = false;
            if (task != null && (task.TaskState == (short)TaskStateEnum.Waiting
                    || task.TaskState == (short)TaskStateEnum.Reading))
            {
                isInToDoState = true;
            }
            return isInToDoState;
        }

        #endregion

        #region ITaskManager 任务数据基本操作
        private string Insert(SQLBuilder kit, TaskEntity entity)
            => Storage.Insert(kit, entity);

        public void Insert(SQLBuilder kit, ActivityInstanceEntity activityInstance,
            PerformerList performers,
            FlowCommandContext context)
        {
            foreach (Performer performer in performers)
                Insert(kit, activityInstance, performer, context);
        }

        public string Insert(SQLBuilder kit, ActivityInstanceEntity activityInstance,
            Performer performer,
            FlowCommandContext context)
        {
            return Insert(kit, activityInstance, performer, context.UserId, context.UserName, null, context, null);
        }

        private string Insert(SQLBuilder kit, ActivityInstanceEntity activityInstance,
            string performerId,
            string performerName,
            string runnerId,
            string runnerName,
            string entrustedTaskId = null,
            FlowCommandContext context = null,
            TaskEntity copyMetaFrom = null)
        {
            return Insert(kit, activityInstance,
                new Performer(performerId, performerName)
                {
                    GroupId = activityInstance?.GroupId,
                    GroupName = activityInstance?.GroupName,
                    GroupRole = activityInstance?.GroupRole,
                    UnitId = activityInstance?.UnitId,
                    UnitCode = activityInstance?.UnitCode,
                    UnitName = activityInstance?.UnitName
                },
                runnerId, runnerName, entrustedTaskId, context, copyMetaFrom);
        }

        private string Insert(SQLBuilder kit, ActivityInstanceEntity activityInstance,
            Performer performer,
            string runnerId,
            string runnerName,
            string entrustedTaskId = null,
            FlowCommandContext context = null,
            TaskEntity copyMetaFrom = null)
        {
            var entity = new TaskEntity
            {
                BizChannel = activityInstance.BizChannel,
                BizPK = activityInstance.BizPK,
                ActivityInstanceId = activityInstance.ActivityInstanceId,
                ProcessInstanceId = activityInstance.ProcessInstanceId,
                ActivityId = activityInstance.ActivityId,
                ActivityName = activityInstance.ActivityName,
                ProcessId = activityInstance.ProcessId,
                TaskType = performer?.TaskType ?? (short)TaskTypeEnum.Manual,
                SignKind = performer?.SignKind ?? (int)SignKindEnum.User,
                SignId = performer?.UserId,
                SignName = performer?.UserName,
                GroupId = !string.IsNullOrEmpty(performer?.GroupId) ? performer.GroupId : activityInstance.GroupId,
                GroupName = !string.IsNullOrEmpty(performer?.GroupName) ? performer.GroupName : activityInstance.GroupName,
                GroupRole = !string.IsNullOrEmpty(performer?.GroupRole) ? performer.GroupRole : activityInstance.GroupRole,
                UnitId = !string.IsNullOrEmpty(performer?.UnitId) ? performer.UnitId : activityInstance.UnitId,
                UnitCode = !string.IsNullOrEmpty(performer?.UnitCode) ? performer.UnitCode : activityInstance.UnitCode,
                UnitName = !string.IsNullOrEmpty(performer?.UnitName) ? performer.UnitName : activityInstance.UnitName,
                Weight = performer != null && performer.Weight > 0
                    ? performer.Weight
                    : (activityInstance.Weight is > 0 ? activityInstance.Weight : 1m),
                ProxySignId = !string.IsNullOrWhiteSpace(performer?.ProxySignId)
                    ? performer.ProxySignId
                    : activityInstance.ProxySignId,
                AssigneeRole = performer?.AssigneeRole,
                TaskState = 1,
                // 业务邮件标记：未发送（sailflow.biz.query.TaskEMailSentStatusEnum.UnSent）
                IsEMailSent = 0,
                Idx = 0,
                IsRead = 0,
                CreatedUserId = runnerId,
                CreatedUserName = runnerName,
                CreatedDateTime = Sail.Clock.Now,
                RecordStatusInvalid = 0
            };
            ApplyRunnerTaskMeta(entity, context, copyMetaFrom);
            StampNewTaskClocks(entity, activateNow: true, Sail.Clock.Now);
            if (!string.IsNullOrWhiteSpace(entrustedTaskId))
                entity.EntrustedTaskId = entrustedTaskId;

            string taskId = Insert(kit, entity);
            entity.TaskId = taskId;
            Sail.CapabilityDispatcher.FireTaskLifecycle(kit, entity, activityInstance, context, TaskNotifyKind.Created);
            return taskId;
        }

        /// <summary>
        /// 重新生成任务(只限于会签多实例下的子节点)
        /// </summary>
        public void Renew(SQLBuilder kit, ActivityInstanceEntity sourceActivityInstance,
            ActivityInstanceEntity newInstance,
            FlowCommandContext context)
        {
            var performer = new Performer(sourceActivityInstance.SignIds,
                sourceActivityInstance.SignNames)
            {
                GroupId = sourceActivityInstance.GroupId,
                GroupName = sourceActivityInstance.GroupName,
                GroupRole = sourceActivityInstance.GroupRole,
                UnitId = sourceActivityInstance.UnitId,
                UnitCode = sourceActivityInstance.UnitCode,
                UnitName = sourceActivityInstance.UnitName
            };
            Insert(kit, newInstance, performer, context);
        }

        public void Update(TaskEntity entity)
        {
            var kit = Sail.UseRunSQL();
            Update(kit, entity);
        }

        /// <summary>
        /// 按主键更新任务。约定：实体只带主键与变更列，其余 null；
        /// 复合 where / CAS（如办结打开待办）走 Storage.EndState（CasEndOpenTask）。
        /// </summary>
        public void Update(SQLBuilder kit, TaskEntity entity)
            => Storage.Update(kit, entity);

        /// <summary>写入本席表态；只更新当前任务行。</summary>
        public void SetApprovalStatus(SQLBuilder kit, string taskId, ApprovalStatusEnum status)
        {
            if (string.IsNullOrWhiteSpace(taskId))
                return;
            Update(kit, new TaskEntity
            {
                TaskId = taskId,
                ApprovalStatus = (short)status
            });
        }

        /// <summary>
        /// 新待办时钟：发送/首次下达；可立即办理时写 ActiveAt。
        /// </summary>
        static void StampNewTaskClocks(TaskEntity entity, bool activateNow, DateTime now)
        {
            entity.SendAt = now;
            if (entity.GotAt == null)
                entity.GotAt = now;
            if (activateNow && entity.ActiveAt == null)
                entity.ActiveAt = now;
            if (entity.Idx == null)
                entity.Idx = 0;
            if (entity.Hurry == null)
                entity.Hurry = 0;
            if (entity.IsRead == null)
                entity.IsRead = 0;
        }

        /// <summary>
        /// 从命令入参写入新待办缓急/提醒；可选从源任务拷贝后再 merge <paramref name="context"/>.RowPara。
        /// 不改 Idx（队列序号）。
        /// </summary>
        public static void ApplyRunnerTaskMeta(
            TaskEntity entity,
            FlowCommandContext context,
            TaskEntity copyFrom = null)
        {
            if (entity == null)
                return;

            if (copyFrom != null)
            {
                entity.Hurry = copyFrom.Hurry ?? 0;
                entity.Tips = copyFrom.Tips;
                entity.RowPara = copyFrom.RowPara;
            }

            if (context == null)
            {
                entity.Hurry ??= 0;
                return;
            }

            if (context.Hurry != null)
                entity.Hurry = context.Hurry;
            else
                entity.Hurry ??= 0;

            if (!string.IsNullOrWhiteSpace(context.Tips))
                entity.Tips = RowParaHelper.TruncateTips(context.Tips);
            else if (copyFrom == null)
                entity.Tips = RowParaHelper.TruncateTips(entity.Tips);

            if (!string.IsNullOrWhiteSpace(context.RowPara))
                entity.RowPara = RowParaHelper.Merge(entity.RowPara, context.RowPara);
            else
                entity.RowPara = RowParaHelper.Truncate(entity.RowPara, RowParaHelper.MaxLength);
        }

        /// <summary>
        /// 幂等标记已阅：首次写入 IsRead=1 与 ReadAt（不单独落库，由调用方 Update）。
        /// </summary>
        public static void ApplyMarkRead(TaskEntity task, DateTime now)
        {
            if (task == null)
                return;
            if (task.IsRead == 1 && task.ReadAt != null)
                return;
            task.IsRead = 1;
            task.ReadAt = now;
        }

        /// <summary>
        /// 幂等标记已阅并落库（主键稀疏 Update：仅 IsRead/ReadAt）。
        /// </summary>
        public void MarkRead(SQLBuilder kit, string taskId)
        {
            MarkRead(kit, new FlowCommandContext { TaskId = taskId });
        }

        public void MarkRead(SQLBuilder kit, FlowCommandContext context)
        {
            SetTaskRead(kit, context);
        }

        public void SetTaskRead(SQLBuilder kit, FlowCommandContext context)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            var task = GetTask(kit, context.TaskId);
            if (task == null)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.taskNotFound.warn")
                        + " " + WfExceptionType.SetTaskRead_NotTodo),
                    "SetTaskRead");
            }

            var ownership = WfExecutedResult.Default();
            var taskView = new TaskViewEntity
            {
                TaskId = task.TaskId,
                SignId = task.SignId,
                ProcessInstanceId = task.ProcessInstanceId,
                TaskState = task.TaskState
            };
            if (!TaskOwnershipGuard.TryAllowMineOrAdmin(
                    Sail,
                    taskView,
                    context.UserId,
                    context.AdminOps == true,
                    ownership,
                    WfExceptionType.SetTaskRead_NotMine,
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.notMine.warn")))
            {
                throw FailThrow(new WorkflowException(
                    (ownership.Message ?? WfExceptionType.SetTaskRead_NotMine)
                        + " " + WfExceptionType.SetTaskRead_NotMine),
                    "SetTaskRead");
            }

            var needPersistRead = task.IsRead != 1 || task.ReadAt == null;
            ApplyMarkRead(task, Sail.Clock.Now);
            if (needPersistRead)
            {
                Update(kit, new TaskEntity
                {
                    TaskId = task.TaskId,
                    IsRead = task.IsRead,
                    ReadAt = task.ReadAt
                });
            }

            if (Storage.BeginReading(kit, task.TaskId, context.UserId, context.UserName) <= 0)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.notTodo.warn")
                        + " " + WfExceptionType.SetTaskRead_NotTodo),
                    "SetTaskRead");
            }

            task.TaskState = (short)TaskStateEnum.Reading;
            task.UpdatedUserId = context.UserId;
            task.UpdatedUserName = context.UserName;
            task.UpdatedDateTime = Sail.Clock.Now;

            Sail.ManagerFactory.Activities.Read(kit, task.ActivityInstanceId, context);
        }

        public void EndTaskState(SQLBuilder kit, string taskId,
            TaskStateEnum taskState,
            FlowCommandContext context,
            string endType = null)
        {
            var task = GetTask(kit, taskId);
            var dualWrite = Sail?.Config?.DualWriteTaskMsg != false;
            ApplyTaskEnd(task, taskState, context, endType, dualWrite, Sail.Clock.Now);
            if (CasEndOpenTask(kit, task) <= 0)
            {
                throw FailThrow(new WorkflowException(
                    "Task is not in to-do state (CAS miss / already ended). " + WfExceptionType.RunApp_NotInRunning),
                    "EndTaskState");
            }
        }

        /// <inheritdoc cref="ITaskManager.ReopenParkedTask"/>
        public void ReopenParkedTask(SQLBuilder kit, string taskId, FlowCommandContext context)
        {
            var task = GetTask(kit, taskId);
            if (task == null)
                throw FailThrow(new WorkflowException("Reopen parked task not found."), "ReopenParkedTask");

            if (task.TaskState == (short)TaskStateEnum.Waiting
                || task.TaskState == (short)TaskStateEnum.Reading)
                return;

            if (task.TaskState != (short)TaskStateEnum.Closed
                || !IsParkedReopenEndType(task.EndType))
            {
                throw FailThrow(new WorkflowException(
                    "Task is not a parked Closed row (SignedForwardOut / DelegatedOut)."),
                    "ReopenParkedTask");
            }

            var now = Sail.Clock.Now;
            if (Storage.ReopenParkedState(
                    kit,
                    task.TaskId,
                    task.EndType,
                    now,
                    now,
                    context?.UserId,
                    context?.UserName) <= 0)
            {
                throw FailThrow(new WorkflowException(
                    "Reopen parked task CAS miss. " + WfExceptionType.RunApp_NotInRunning),
                    "ReopenParkedTask");
            }

            FireTaskLifecycle(kit, GetTask(kit, taskId), context, TaskNotifyKind.Reopened);
        }

        /// <summary>仅前加签/委派关原允许重开。</summary>
        public static bool IsParkedReopenEndType(string endType) =>
            string.Equals(endType, TaskEndTypes.SignedForwardOut, StringComparison.OrdinalIgnoreCase)
            || string.Equals(endType, TaskEndTypes.DelegatedOut, StringComparison.OrdinalIgnoreCase);

        /// <summary>条件办结打开待办（Waiting|Reading）；返回影响行数，0 表示 CAS 未命中。</summary>
        int CasEndOpenTask(SQLBuilder kit, TaskEntity task)
        {
            if (task == null || string.IsNullOrWhiteSpace(task.TaskId))
                return 0;
            return Storage.EndState(
                kit,
                task.TaskId,
                task.TaskState ?? (short)TaskStateEnum.Closed,
                task.CompletedAt ?? Sail.Clock.Now,
                task.EndedUserId,
                task.EndedUserName,
                task.EndType,
                task.Msg);
        }

        /// <summary>
        /// 旁关办结：CAS 命中返回 true；未命中跳过并记日志（并发主路径已关 / 非打开态）。
        /// </summary>
        bool TryCasEndSideClose(SQLBuilder kit, TaskEntity task, string op)
        {
            if (CasEndOpenTask(kit, task) > 0)
                return true;
            SailFailLog.Interrupt(
                Sail,
                SailLogCategories.Engine,
                "Task." + (op ?? "SideClose"),
                "casMiss skip side-close task={0} endType={1}",
                task?.TaskId ?? "-",
                task?.EndType ?? "-");
            return false;
        }

        public static void ApplyTaskEnd(
            TaskEntity task,
            TaskStateEnum taskState,
            FlowCommandContext context,
            string endType = null,
            bool dualWriteTaskMsg = true,
            DateTime completedAt = default)
        {
            ITaskManager.ApplyTaskEnd(task, taskState, context, endType, dualWriteTaskMsg, completedAt);
        }

        public void Complete(SQLBuilder kit, string taskId, FlowCommandContext context)
        {
            EndTaskState(kit, taskId, TaskStateEnum.Completed, context, TaskEndTypes.SelfComplete);
            var task = GetTask(kit, taskId);
            FireTaskLifecycle(kit, task, context, TaskNotifyKind.Completed);
            // 代批同链：关其余打开待办（不改 Weight）
            CloseProxyChainOpenTasks(kit, task, context);
        }

        /// <summary>
        /// 关闭同活动打开待办中与 <paramref name="completed"/> 同代理根的其余人（代批旁关）。
        /// </summary>
        public void CloseProxyChainOpenTasks(
            SQLBuilder kit,
            TaskEntity completed,
            FlowCommandContext context)
        {
            if (completed == null || string.IsNullOrWhiteSpace(completed.ActivityInstanceId)
                || !AssigneeRoleHelper.EntersLeaveSeats(completed.AssigneeRole))
                return;

            var seats = GetTaskListByActivity(kit, completed.ProcessInstanceId, completed.ActivityInstanceId);
            var trigger = seats.FirstOrDefault(t => string.Equals(t.TaskId, completed.TaskId, StringComparison.OrdinalIgnoreCase));
            if (trigger == null || !seats.Any(t => !string.IsNullOrWhiteSpace(t.ProxySignId)))
                return;

            var map = new ProxySeatMap(seats);
            var root = map.Root(trigger);
            if (root == null) return;
            foreach (var t in seats)
            {
                if (t == trigger || !IsOpenApprover(t) || map.Root(t) != root)
                    continue;

                ApplyTaskEnd(t, TaskStateEnum.Closed, context, TaskEndTypes.ProxyTaken, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, nameof(CloseProxyChainOpenTasks)))
                    continue;
                var ai = Sail.ManagerFactory.Activities.GetById(kit, t.ActivityInstanceId);
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, ai, context, TaskNotifyKind.Cancelled);
            }
        }

        /// <summary>
        /// 原任务是否可作为委派回转源：仅 <see cref="TaskEndTypes.DelegatedOut"/>。
        /// 转办（TransferredOut）等不得走回转链（含存量误写 <c>EntrustedTaskId</c> 的待办）。
        /// </summary>
        public static bool IsDelegationReturnSource(TaskEntity originalTask) =>
            originalTask != null
            && string.Equals(originalTask.EndType, TaskEndTypes.DelegatedOut, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// 若待办为委派受托任务（<see cref="TaskEntity.EntrustedTaskId"/> 非空且原任务为 DelegatedOut）：
        /// 办结受托待办并自动回转原责任人 Waiting，返回 true（调用方<strong>不得</strong> Complete 活动实例 / ContinueForward）。
        /// 否则返回 false，走正常办结。
        /// </summary>
        public bool TryCompleteAsDelegationReturn(SQLBuilder kit, string taskId, FlowCommandContext context)
        {
            if (string.IsNullOrWhiteSpace(taskId))
                return false;

            var task = GetTask(kit, taskId);
            if (task == null || string.IsNullOrWhiteSpace(task.EntrustedTaskId))
                return false;

            var originalTaskId = task.EntrustedTaskId;
            var originalTask = GetTask(kit, originalTaskId);
            if (!IsDelegationReturnSource(originalTask))
                return false;

            EndTaskState(kit, taskId, TaskStateEnum.Completed, context);
            FireTaskLifecycle(kit, GetTask(kit, taskId), context, TaskNotifyKind.Completed);

            RestoreOriginalAssigneeAfterDelegation(kit, originalTaskId, context);
            return true;
        }

        /// <summary>委派：关闭原人待办并为受托人建待办（挂 <c>EntrustedTaskId</c>）；不刷新 SignIds/Names（原人仍为责任锚点）。</summary>
        public WfDataManagedResult Delegate(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList targets)
        {
            if (targets == null || targets.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.delegate.noneTargets.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.delegate.taskNotFound.warn");

            if (!string.IsNullOrWhiteSpace(task.EntrustedTaskId))
                return Sail.DataManageErrorAt("taskmanager.delegate.cannotNest.warn");

            if (context?.AdminOps != true
                && !string.Equals(task.SignId, context?.UserId, StringComparison.OrdinalIgnoreCase))
                return Sail.DataManageErrorAt("taskmanager.delegate.notMine.warn");

            if (task.TaskState != (short)TaskStateEnum.Waiting
                && task.TaskState != (short)TaskStateEnum.Reading)
                return Sail.DataManageErrorAt("taskmanager.delegate.notTodo.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.delegate.activityNotRunning.warn");
            }

            Performer target = null;
            foreach (var p in targets)
            {
                if (p != null && !string.IsNullOrWhiteSpace(p.UserId))
                {
                    target = p;
                    break;
                }
            }
            if (target == null)
                return Sail.DataManageErrorAt("taskmanager.delegate.noneTargets.warn");
            if (string.Equals(target.UserId, context.UserId, StringComparison.OrdinalIgnoreCase))
                return Sail.DataManageErrorAt("taskmanager.delegate.toSelf.warn");

            var existing = GetTaskListByActivity(
                kit, activityInstance.ProcessInstanceId, activityInstance.ActivityInstanceId);
            if (existing.Any(t =>
                    string.Equals(t.SignId, target.UserId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading)))
            {
                return Sail.DataManageErrorAt(
                    "taskmanager.delegate.targetHasOpen.warn", target.UserId);
            }

            ApplyTaskEnd(task, TaskStateEnum.Closed, context, TaskEndTypes.DelegatedOut, true, Sail.Clock.Now);
            if (CasEndOpenTask(kit, task) <= 0)
                return Sail.DataManageErrorAt("taskmanager.delegate.notTodo.warn");
            Sail.CapabilityDispatcher.FireTaskLifecycle(
                kit, task, activityInstance, context, TaskNotifyKind.Entrusted);

            Insert(kit, activityInstance, target.UserId, target.UserName,
                context.UserId, context.UserName, taskId, context);
            return WfDataManagedResult.Success();
        }

        void RestoreOriginalAssigneeAfterDelegation(
            SQLBuilder kit,
            string originalTaskId,
            FlowCommandContext context)
        {
            var originalTask = GetTask(kit, originalTaskId);
            if (originalTask == null)
                throw FailThrow(new WorkflowException("Delegate return: original task not found."), "DelegateReturn");

            if (originalTask.TaskState == (short)TaskStateEnum.Waiting
                || originalTask.TaskState == (short)TaskStateEnum.Reading)
                return;

            ReopenParkedTask(kit, originalTaskId, context);
        }

        public void Withdraw(SQLBuilder kit, string taskId, FlowCommandContext context)
        {
            EndTaskState(kit, taskId, TaskStateEnum.Withdrawed, context, TaskEndTypes.Withdrawn);
            FireTaskLifecycle(kit, GetTask(kit, taskId), context, TaskNotifyKind.Cancelled);
        }

        public void SendBack(SQLBuilder kit, string taskId, FlowCommandContext context)
        {
            EndTaskState(kit, taskId, TaskStateEnum.SendBacked, context, TaskEndTypes.SendBacked);
            FireTaskLifecycle(kit, GetTask(kit, taskId), context, TaskNotifyKind.Cancelled);
        }

        private void FireTaskLifecycle(
            SQLBuilder kit,
            TaskEntity task,
            FlowCommandContext context,
            TaskNotifyKind kind)
        {
            if (task?.ActivityInstanceId == null)
                return;
            var activityInstance = Sail.ManagerFactory.Activities.GetById(kit, task.ActivityInstanceId);
            Sail.CapabilityDispatcher.FireTaskLifecycle(kit, task, activityInstance, context, kind);
        }

        /// <summary>
        /// 转办：结束指定待办（Closed，不计入会签完成），在本活动实例为接收人建待办，并刷新 SignIds/Names。
        /// 不推进下一节点。面向产品 Transfer 命令；强制换写活动办理人集合。
        /// 普通办理须为本人待办；<see cref="FlowCommandContext.AdminOps"/> 时允许运维代转他人待办。
        /// </summary>
        public WfDataManagedResult Transfer(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList targets)
        {
            if (targets == null || targets.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.transfer.noneTargets.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.transfer.taskNotFound.warn");

            var adminOps = context?.AdminOps == true;
            if (!adminOps
                && !string.Equals(task.SignId, context?.UserId, StringComparison.OrdinalIgnoreCase))
                return Sail.DataManageErrorAt("taskmanager.transfer.notMine.warn");

            if (task.TaskState != (short)TaskStateEnum.Waiting
                && task.TaskState != (short)TaskStateEnum.Reading)
                return Sail.DataManageErrorAt("taskmanager.transfer.notTodo.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.transfer.activityNotRunning.warn");
            }

            // 校验须在关原待办之前，避免拒绝时留下 Closed 脏状态
            var existing = GetTaskListByActivity(
                kit,
                activityInstance.ProcessInstanceId,
                activityInstance.ActivityInstanceId);
            var fromUserId = task.SignId;
            var accepted = new PerformerList();
            foreach (var target in targets)
            {
                if (string.IsNullOrWhiteSpace(target?.UserId))
                    continue;
                // 禁止转回原办理人（运维代转时按待办 SignId，而非操作者 UserId）
                if (string.Equals(target.UserId, fromUserId, StringComparison.OrdinalIgnoreCase))
                    return Sail.DataManageErrorAt("taskmanager.transfer.toSelf.warn");

                var hasOpen = existing.Any(t =>
                    string.Equals(t.SignId, target.UserId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading));
                if (hasOpen)
                    return Sail.DataManageErrorAt(
                        "taskmanager.transfer.targetHasOpen.warn", target.UserId);

                accepted.Add(target);
            }
            if (accepted.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.transfer.noneTargets.warn");

            // 关闭原人待办：Closed（勿用 Completed，避免被会签计为已办）；CAS 未命中则勿插目标人
            ApplyTaskEnd(task, TaskStateEnum.Closed, context, TaskEndTypes.TransferredOut, true, Sail.Clock.Now);
            if (CasEndOpenTask(kit, task) <= 0)
                return Sail.DataManageErrorAt("taskmanager.transfer.notTodo.warn");
            Sail.CapabilityDispatcher.FireTaskLifecycle(
                kit, task, activityInstance, context, TaskNotifyKind.Entrusted);

            // Transfer 不还回：勿写 EntrustedTaskId（该字段仅委派回转链）。
            foreach (var target in accepted)
            {
                Insert(kit, activityInstance, target.UserId, target.UserName,
                    context.UserId, context.UserName, null, context, task);
            }

            // 按仍打开的待办重写活动 SignIds/Names，转出人不再占用会签名额
            RefreshActivitySignFromOpenTasks(kit, activityInstance);
            return WfDataManagedResult.Success();
        }

        /// <summary>
        /// 催办：对当前活动打开待办发 <see cref="TaskNotifyKind.Urged"/>，不改 TaskState。
        /// <paramref name="filterUserIds"/> 非空时只催这些人；为空则催全部打开待办。
        /// </summary>
        public WfDataManagedResult UrgeOpenTasks(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            ISet<string> filterUserIds = null)
        {
            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.urge.taskNotFound.warn");
            if (!TryAllowUrgeActor(kit, task, context))
                return Sail.DataManageErrorAt("taskmanager.urge.notMine.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.urge.activityNotRunning.warn");
            }

            var open = GetTaskListByActivity(
                    kit,
                    activityInstance.ProcessInstanceId,
                    activityInstance.ActivityInstanceId)
                .Where(t => t.TaskState == (short)TaskStateEnum.Waiting
                    || t.TaskState == (short)TaskStateEnum.Reading)
                .ToList();

            if (filterUserIds != null && filterUserIds.Count > 0)
            {
                open = open
                    .Where(t => filterUserIds.Contains(t.SignId))
                    .ToList();
            }

            if (open.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.urge.noOpenTasks.warn");

            foreach (var t in open)
            {
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Urged);
            }

            return WfDataManagedResult.Success();
        }

        /// <summary>
        /// 改派：将当前活动未办待办差量对齐到新办理人集合（关旧 Cancelled / 建新 Created），刷新 SignIds/Names。
        /// 新集合至少一人；已在集合内且仍打开的待办保留。不推进下一节点。
        /// </summary>
        public WfDataManagedResult ChangeAssignees(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList newAssignees)
        {
            if (newAssignees == null || newAssignees.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.changeassignee.noneTargets.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.changeassignee.taskNotFound.warn");
            if (context?.AdminOps != true)
                return Sail.DataManageErrorAt("taskmanager.changeassignee.notMine.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.changeassignee.activityNotRunning.warn");
            }

            var desired = new Dictionary<string, Performer>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in newAssignees)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                desired[p.UserId] = p;
            }
            if (desired.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.changeassignee.noneTargets.warn");

            // 仅改常规办理人；沟通参与者不动
            var open = GetOpenApproverTasks(
                kit,
                activityInstance.ProcessInstanceId,
                activityInstance.ActivityInstanceId);

            var removedThisRound = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (context != null)
                context.ChangeAssigneeRemovedThisRound = removedThisRound;

            foreach (var t in open)
            {
                if (desired.ContainsKey(t.SignId))
                    continue;
                ApplyTaskEnd(t, TaskStateEnum.Closed, context, TaskEndTypes.Removed, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, "ChangeAssignees"))
                    continue;
                if (!string.IsNullOrWhiteSpace(t.SignId))
                    removedThisRound[t.SignId] = t.SignName;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Cancelled);
            }

            var stillOpenIds = new HashSet<string>(
                GetOpenApproverTasks(
                        kit,
                        activityInstance.ProcessInstanceId,
                        activityInstance.ActivityInstanceId)
                    .Select(t => t.SignId),
                StringComparer.OrdinalIgnoreCase);

            foreach (var kv in desired)
            {
                if (stillOpenIds.Contains(kv.Key))
                    continue;
                // 加人/换人勿写 EntrustedTaskId（仅委派回转链；对齐 Transfer）
                Insert(kit, activityInstance, kv.Value.UserId, kv.Value.UserName,
                    context?.UserId, context?.UserName, null, context);
            }

            RefreshActivitySignFromOpenTasks(kit, activityInstance);
            return WfDataManagedResult.Success();
        }

        /// <summary>
        /// 加人：向当前扁节点（一 AI · 多 Task）追加普通办理人待办；已打开者跳过；不关任何人；不改 Leave / CompleteOrder；不推进。
        /// v1 拒绝 SignTogether / SignForward 及挂在其下的子 AI。
        /// </summary>
        public WfDataManagedResult AddAssignees(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList addTargets)
        {
            if (addTargets == null || addTargets.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.addassignee.noneTargets.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.addassignee.taskNotFound.warn");
            if (!TryAllowMineOrAdminTask(task, context))
                return Sail.DataManageErrorAt("taskmanager.addassignee.notMine.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.addassignee.activityNotRunning.warn");
            }

            var flatGuard = TryEnsureFlatAssigneeNode(kit, activityInstance);
            if (flatGuard != null)
                return flatGuard;

            var desired = new Dictionary<string, Performer>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in addTargets)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                desired[p.UserId] = p;
            }
            if (desired.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.addassignee.noneTargets.warn");

            var openIds = new HashSet<string>(
                GetOpenApproverTasks(
                        kit,
                        activityInstance.ProcessInstanceId,
                        activityInstance.ActivityInstanceId)
                    .Select(t => t.SignId),
                StringComparer.OrdinalIgnoreCase);

            var inserted = 0;
            foreach (var kv in desired)
            {
                if (openIds.Contains(kv.Key))
                    continue;
                Insert(kit, activityInstance, kv.Value.UserId, kv.Value.UserName,
                    context?.UserId, context?.UserName, null, context);
                openIds.Add(kv.Key);
                inserted++;
            }

            if (inserted == 0)
                return Sail.DataManageErrorAt("taskmanager.addassignee.alreadyOpen.warn");

            RefreshActivitySignFromOpenTasks(kit, activityInstance);
            return WfDataManagedResult.Success();
        }

        /// <summary>
        /// 协办：向当前扁节点追加协办席待办（role=1，无 ConsultSrc）；同角色打开待办去重；不刷新 Sign；不推进。
        /// </summary>
        public WfDataManagedResult AddAssists(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList addTargets) =>
            AddRoleAssignees(kit, taskId, context, addTargets, AssigneeRoleEnum.Assist, "taskmanager.addassist");

        /// <summary>
        /// 知会：向当前扁节点追加知会席待办（role=2）；同角色打开待办去重；不刷新 Sign；不推进。
        /// </summary>
        public WfDataManagedResult AddInforms(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList addTargets) =>
            AddRoleAssignees(kit, taskId, context, addTargets, AssigneeRoleEnum.Inform, "taskmanager.addinform");

        /// <summary>
        /// 扁节点按角色增量加席：打 <paramref name="role"/> 戳、同角色打开待办去重、不写 ConsultSrc、不刷新 SignIds。
        /// </summary>
        WfDataManagedResult AddRoleAssignees(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList addTargets,
            AssigneeRoleEnum role,
            string messageKeyPrefix)
        {
            if (addTargets == null || addTargets.Count == 0)
                return Sail.DataManageErrorAt(messageKeyPrefix + ".noneTargets.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt(messageKeyPrefix + ".taskNotFound.warn");
            if (!TryAllowMineOrAdminTask(task, context))
                return Sail.DataManageErrorAt(messageKeyPrefix + ".notMine.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt(messageKeyPrefix + ".activityNotRunning.warn");
            }

            var flatGuard = TryEnsureFlatAssigneeNode(kit, activityInstance, messageKeyPrefix);
            if (flatGuard != null)
                return flatGuard;

            var desired = new Dictionary<string, Performer>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in addTargets)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                desired[p.UserId] = p;
            }
            if (desired.Count == 0)
                return Sail.DataManageErrorAt(messageKeyPrefix + ".noneTargets.warn");

            var roleCode = (int)role;
            var openIds = new HashSet<string>(
                GetOpenTasksByRole(
                        kit,
                        activityInstance.ProcessInstanceId,
                        activityInstance.ActivityInstanceId,
                        roleCode)
                    .Select(t => t.SignId),
                StringComparer.OrdinalIgnoreCase);

            var inserted = 0;
            foreach (var kv in desired)
            {
                if (openIds.Contains(kv.Key))
                    continue;

                var source = kv.Value;
                var stamped = new Performer(source.UserId, source.UserName)
                {
                    GroupId = source.GroupId,
                    GroupName = source.GroupName,
                    GroupRole = source.GroupRole,
                    UnitId = source.UnitId,
                    UnitCode = source.UnitCode,
                    UnitName = source.UnitName,
                    Weight = source.Weight,
                    ProxySignId = source.ProxySignId,
                    AssigneeRole = roleCode
                };
                Insert(kit, activityInstance, stamped, context);
                openIds.Add(kv.Key);
                inserted++;
            }

            if (inserted == 0)
                return Sail.DataManageErrorAt(messageKeyPrefix + ".alreadyOpen.warn");

            // 非 Host 席不刷新 SignIds/Names（与 Consult 一致）
            return WfDataManagedResult.Success();
        }

        /// <summary>同活动打开中、指定办理角色的待办。</summary>
        List<TaskEntity> GetOpenTasksByRole(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId,
            int roleCode) =>
            GetTaskListByActivity(kit, processInstanceId, activityInstanceId)
                .Where(t => (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading)
                    && t.AssigneeRole == roleCode)
                .ToList();

        /// <summary>
        /// v1 扁节点守卫：拒绝 SignTogether / SignForward 容器，以及 MainAct 指向会签/加签父的子 AI。
        /// </summary>
        WfDataManagedResult TryEnsureFlatAssigneeNode(SQLBuilder kit, ActivityInstanceEntity activityInstance)
            => TryEnsureFlatAssigneeNode(kit, activityInstance, "taskmanager.addassignee");

        /// <summary>
        /// v1 扁节点守卫：拒绝 SignTogether / SignForward 容器，以及 MainAct 指向会签/加签父的子 AI。
        /// </summary>
        WfDataManagedResult TryEnsureFlatAssigneeNode(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance,
            string messageKeyPrefix)
        {
            if (activityInstance == null)
                return Sail.DataManageErrorAt(messageKeyPrefix + ".activityNull.warn");

            if (IActivityInstanceManager.IsSignForwardContainer(activityInstance)
                || activityInstance.ComplexType == (short)ComplexTypeEnum.SignForward)
            {
                return Sail.DataManageErrorAt(messageKeyPrefix + ".notFlatSignForward.warn");
            }

            if (activityInstance.ComplexType == (short)ComplexTypeEnum.SignTogether)
            {
                return Sail.DataManageErrorAt(messageKeyPrefix + ".notFlatSignTogether.warn");
            }

            if (!string.IsNullOrEmpty(activityInstance.MainActInstanceId)
                && !string.Equals(
                    activityInstance.MainActInstanceId,
                    activityInstance.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase))
            {
                var parent = Sail.ManagerFactory.Activities.GetById(kit, activityInstance.MainActInstanceId);
                if (parent != null
                    && (parent.ComplexType == (short)ComplexTypeEnum.SignTogether
                        || parent.ComplexType == (short)ComplexTypeEnum.SignForward
                        || IActivityInstanceManager.IsSignForwardContainer(parent)))
                {
                    return Sail.DataManageErrorAt(messageKeyPrefix + ".notFlatChild.warn");
                }
            }

            return null;
        }

        /// <summary>
        /// 减签：取消指定办理人在本活动上的未办待办（Closed + Cancelled 通知），并刷新 SignIds/Names。
        /// 至少保留一名打开待办；不推进下一节点。
        /// </summary>
        public WfDataManagedResult RemoveAssignees(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context,
            PerformerList removeTargets)
        {
            if (removeTargets == null || removeTargets.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.removeassignee.noneTargets.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.removeassignee.taskNotFound.warn");
            if (!TryAllowMineOrAdminTask(task, context))
                return Sail.DataManageErrorAt("taskmanager.removeassignee.notMine.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.removeassignee.activityNotRunning.warn");
            }

            var removeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in removeTargets)
            {
                if (!string.IsNullOrWhiteSpace(p?.UserId))
                    removeIds.Add(p.UserId);
            }
            if (removeIds.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.removeassignee.noneTargets.warn");

            // 仅减常规办理人；沟通参与者不计名额、不可当减签目标语义主体
            var open = GetOpenApproverTasks(
                kit,
                activityInstance.ProcessInstanceId,
                activityInstance.ActivityInstanceId);

            var toClose = open
                .Where(t => removeIds.Contains(t.SignId))
                .ToList();
            if (toClose.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.removeassignee.noMatched.warn");

            if (open.Count - toClose.Count < 1)
                return Sail.DataManageErrorAt("taskmanager.removeassignee.lastAssignee.warn");

            foreach (var t in toClose)
            {
                ApplyTaskEnd(t, TaskStateEnum.Closed, context, TaskEndTypes.Removed, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, "RemoveAssignee"))
                    continue;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Cancelled);
            }

            RefreshActivitySignFromOpenTasks(kit, activityInstance);
            return WfDataManagedResult.Success();
        }

        /// <summary>
        /// 办理台显隐：可被 TakeOn 旁关的同伴；Leave 不合法或不可认领时返回空。
        /// </summary>
        public IList<TaskEntity> ListTakeOnPeersToClose(
            SQLBuilder kit,
            string taskId,
            out string leaveJudgeType)
        {
            leaveJudgeType = null;
            if (string.IsNullOrWhiteSpace(taskId) || kit == null)
                return new List<TaskEntity>();

            var task = GetTask(kit, taskId);
            if (task == null || !AssigneeRoleHelper.CanAdvance(task.AssigneeRole))
                return new List<TaskEntity>();
            if (task.TaskState != (short)TaskStateEnum.Waiting
                && task.TaskState != (short)TaskStateEnum.Reading)
                return new List<TaskEntity>();

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance == null)
                return new List<TaskEntity>();
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
                return new List<TaskEntity>();

            ResolveTakeOnScope(activityInstance, am, kit, out var scopeRoot, out leaveJudgeType);
            if (!TakeOnPeerHelper.IsTakeOnLeaveAllowed(leaveJudgeType))
                return new List<TaskEntity>();

            var open = CollectOpenApproversInTakeOnScope(kit, scopeRoot, activityInstance);
            return TakeOnPeerHelper.FilterPeersToClose(
                open,
                task.TaskId,
                task.SignId,
                task.ProxySignId,
                task.GroupId,
                leaveJudgeType);
        }

        /// <summary>
        /// 认领/承办：关闭同作用域他人（或同组）打开办理人待办，只留认领人席；不推进。
        /// 仅 Leave=Race/GroupRace；沟通参与者不关。
        /// </summary>
        public WfDataManagedResult TakeOnExclusive(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context)
        {
            if (string.IsNullOrWhiteSpace(taskId))
                return Sail.DataManageErrorAt("taskmanager.takeon.requiresTaskId.warn");

            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.takeon.taskNotFound.warn");
            if (!AssigneeRoleHelper.CanAdvance(task.AssigneeRole))
                return Sail.DataManageErrorAt("taskmanager.takeon.requiresHost.warn");
            if (string.IsNullOrWhiteSpace(context?.UserId)
                || (!string.Equals(task.SignId, context.UserId, StringComparison.OrdinalIgnoreCase)
                    && context.AdminOps != true))
                return Sail.DataManageErrorAt("taskmanager.takeon.notMine.warn");
            if (task.TaskState != (short)TaskStateEnum.Waiting
                && task.TaskState != (short)TaskStateEnum.Reading)
                return Sail.DataManageErrorAt("taskmanager.takeon.notTodo.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, task.ActivityInstanceId);
            if (activityInstance == null)
                return Sail.DataManageErrorAt("taskmanager.takeon.activityNotFound.warn");
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.takeon.activityNotRunning.warn");
            }

            ResolveTakeOnScope(activityInstance, am, kit, out var scopeRoot, out var leaveType);
            if (!TakeOnPeerHelper.IsTakeOnLeaveAllowed(leaveType))
                return Sail.DataManageErrorAt("taskmanager.takeon.leaveNotAllowed.warn");

            var open = CollectOpenApproversInTakeOnScope(kit, scopeRoot, activityInstance);
            var toClose = TakeOnPeerHelper.FilterPeersToClose(
                open,
                task.TaskId,
                task.SignId,
                task.ProxySignId,
                task.GroupId,
                leaveType);

            if (toClose.Count == 0)
                return WfDataManagedResult.Success();

            var cancelledChildAi = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in toClose)
            {
                var peerAi = string.Equals(
                        t.ActivityInstanceId,
                        activityInstance.ActivityInstanceId,
                        StringComparison.OrdinalIgnoreCase)
                    ? activityInstance
                    : am.GetById(kit, t.ActivityInstanceId);

                ApplyTaskEnd(t, TaskStateEnum.Closed, context, TaskEndTypes.TakeOnTaken, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, "TakeOn"))
                    continue;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, peerAi ?? activityInstance, context, TaskNotifyKind.Cancelled);

                // SignTogether 等：同伴在不同子 AI 上时淹没其加签子树并取消空子 AI
                if (peerAi != null
                    && !string.Equals(
                        peerAi.ActivityInstanceId,
                        activityInstance.ActivityInstanceId,
                        StringComparison.OrdinalIgnoreCase)
                    && cancelledChildAi.Add(peerAi.ActivityInstanceId))
                {
                    am.CancelSignForwardSubtreeUnder(kit, peerAi.ActivityInstanceId, context);
                    if (peerAi.ActivityState == (short)ActivityStateEnum.Ready
                        || peerAi.ActivityState == (short)ActivityStateEnum.Running
                        || peerAi.ActivityState == (short)ActivityStateEnum.Suspended)
                    {
                        // 复合 where：CancelOpen（Ready|Running|Suspended）CAS，非整行 Update
                        am.Cancel(kit, peerAi.ActivityInstanceId, context);
                        peerAi.ActivityState = (short)ActivityStateEnum.Cancelled;
                        peerAi.UpdatedUserId = context?.UserId;
                        peerAi.UpdatedUserName = context?.UserName;
                        peerAi.UpdatedDateTime = Sail.Clock.Now;
                    }
                }
            }

            RefreshActivitySignFromOpenTasks(kit, activityInstance);
            if (!string.Equals(
                    scopeRoot.ActivityInstanceId,
                    activityInstance.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase))
            {
                RefreshActivitySignFromOpenTasks(kit, scopeRoot);
            }

            return WfDataManagedResult.Success();
        }

        static void ResolveTakeOnScope(
            ActivityInstanceEntity activityInstance,
            IActivityInstanceManager am,
            SQLBuilder kit,
            out ActivityInstanceEntity scopeRoot,
            out string leaveType)
        {
            scopeRoot = activityInstance;
            if (!string.IsNullOrWhiteSpace(activityInstance.MainActInstanceId)
                && !string.Equals(
                    activityInstance.MainActInstanceId,
                    activityInstance.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase))
            {
                scopeRoot = am.GetById(kit, activityInstance.MainActInstanceId) ?? activityInstance;
            }

            leaveType = !string.IsNullOrWhiteSpace(activityInstance.LeaveJudgeType)
                ? activityInstance.LeaveJudgeType
                : scopeRoot.LeaveJudgeType;
        }

        /// <summary>TakeOn 作用域内打开办理人：SignTogether 扫主下子 AI，否则当前扁节点。</summary>
        List<TaskEntity> CollectOpenApproversInTakeOnScope(
            SQLBuilder kit,
            ActivityInstanceEntity scopeRoot,
            ActivityInstanceEntity claimerActivity)
        {
            if (scopeRoot != null
                && scopeRoot.ComplexType == (short)ComplexTypeEnum.SignTogether)
            {
                var children = Sail.ManagerFactory.Activities.GetActivityMulitipleInstanceWithState(
                    kit,
                    scopeRoot.ActivityInstanceId,
                    scopeRoot.ProcessInstanceId,
                    null);
                var ids = new List<string> { scopeRoot.ActivityInstanceId };
                if (children != null)
                {
                    foreach (var c in children)
                    {
                        if (c == null || string.IsNullOrWhiteSpace(c.ActivityInstanceId))
                            continue;
                        if (c.ActivityState != (short)ActivityStateEnum.Ready
                            && c.ActivityState != (short)ActivityStateEnum.Running
                            && c.ActivityState != (short)ActivityStateEnum.Suspended)
                            continue;
                        ids.Add(c.ActivityInstanceId);
                    }
                }

                return GetTaskListByActivityIds(kit, scopeRoot.ProcessInstanceId, ids)
                    .Where(t => (t.TaskState == (short)TaskStateEnum.Waiting
                            || t.TaskState == (short)TaskStateEnum.Reading)
                        && AssigneeRoleHelper.IsApprover(t.AssigneeRole))
                    .ToList();
            }

            return GetOpenApproverTasks(
                kit,
                claimerActivity.ProcessInstanceId,
                claimerActivity.ActivityInstanceId);
        }

        /// <summary>用 Waiting/Reading 的<strong>常规办理人</strong>待办重建活动 SignIds/Names（排除沟通参与者）。</summary>
        public void RefreshActivitySignFromOpenTasks(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance)
        {
            var open = GetOpenApproverTasks(
                kit,
                activityInstance.ProcessInstanceId,
                activityInstance.ActivityInstanceId);

            var ids = new StringBuilder(256);
            var names = new StringBuilder(256);
            foreach (var t in open)
            {
                if (ids.Length > 0) ids.Append(',');
                if (names.Length > 0) names.Append(',');
                ids.Append(t.SignId);
                names.Append(t.SignName);
            }
            activityInstance.SignIds = ids.ToString();
            activityInstance.SignNames = names.ToString();
            // 主键稀疏 Update：仅 SignIds/Names，勿整行回写已加载 AI
            Sail.ManagerFactory.Activities.Update(kit, new ActivityInstanceEntity
            {
                ActivityInstanceId = activityInstance.ActivityInstanceId,
                SignIds = activityInstance.SignIds,
                SignNames = activityInstance.SignNames
            });
        }

        /// <summary>打开中的常规办理人待办（Waiting/Reading 且非参与者）。</summary>
        public List<TaskEntity> GetOpenApproverTasks(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId) =>
            GetTaskListByActivity(kit, processInstanceId, activityInstanceId).Where(IsOpenApprover).ToList();

        static bool IsOpenApprover(TaskEntity task) =>
            (task.TaskState == (short)TaskStateEnum.Waiting || task.TaskState == (short)TaskStateEnum.Reading)
            && AssigneeRoleHelper.IsApprover(task.AssigneeRole);

        /// <summary>源审批 Task 下是否仍有打开的沟通参与者待办。</summary>
        public bool HasOpenParticipants(SQLBuilder kit, string consultSrcTaskId)
        {
            if (string.IsNullOrWhiteSpace(consultSrcTaskId))
                return false;
            return GetOpenParticipantsBySrc(kit, consultSrcTaskId).Count > 0;
        }

        /// <summary>按沟通源 Task 取打开的参与者待办。</summary>
        public List<TaskEntity> GetOpenParticipantsBySrc(SQLBuilder kit, string consultSrcTaskId)
        {
            if (string.IsNullOrWhiteSpace(consultSrcTaskId))
                return new List<TaskEntity>();

            return Storage.ListOpenByConsultSrc(kit, consultSrcTaskId)
                ?.Where(x => AssigneeRoleHelper.IsParticipant(x.AssigneeRole))
                .ToList()
                ?? new List<TaskEntity>();
        }

        /// <summary>
        /// 沟通：在当前活动为选中人建参与者待办（role=1，ConsultSrcTaskId=源 Task）。
        /// 同轮同人已有打开参与者待办则跳过（幂等）。不刷新 SignIds/Names。
        /// </summary>
        public WfDataManagedResult Consult(
            SQLBuilder kit,
            string srcTaskId,
            FlowCommandContext context,
            PerformerList targets)
        {
            if (targets == null || targets.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.consult.noneTargets.warn");

            var srcTask = GetTask(kit, srcTaskId);
            if (srcTask == null)
                return Sail.DataManageErrorAt("taskmanager.consult.taskNotFound.warn");
            if (AssigneeRoleHelper.IsParticipant(srcTask.AssigneeRole))
                return Sail.DataManageErrorAt("taskmanager.consult.fromParticipant.warn");
            if (!string.Equals(srcTask.SignId, context?.UserId, StringComparison.OrdinalIgnoreCase))
                return Sail.DataManageErrorAt("taskmanager.consult.notMine.warn");
            if (srcTask.TaskState != (short)TaskStateEnum.Waiting
                && srcTask.TaskState != (short)TaskStateEnum.Reading)
                return Sail.DataManageErrorAt("taskmanager.consult.notTodo.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, srcTask.ActivityInstanceId);
            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                return Sail.DataManageErrorAt("taskmanager.consult.activityNotRunning.warn");
            }

            var existingOpen = GetOpenParticipantsBySrc(kit, srcTaskId);
            var existingUsers = new HashSet<string>(
                existingOpen.Select(t => t.SignId),
                StringComparer.OrdinalIgnoreCase);

            var created = 0;
            foreach (var p in targets)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                if (string.Equals(p.UserId, srcTask.SignId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (existingUsers.Contains(p.UserId))
                    continue;

                var entity = new TaskEntity
                {
                    BizChannel = activityInstance.BizChannel,
                    BizPK = activityInstance.BizPK,
                    ActivityInstanceId = activityInstance.ActivityInstanceId,
                    ProcessInstanceId = activityInstance.ProcessInstanceId,
                    ActivityId = activityInstance.ActivityId,
                    ActivityName = activityInstance.ActivityName,
                    ProcessId = activityInstance.ProcessId,
                    TaskType = (short)TaskTypeEnum.Manual,
                    AssigneeRole = (int)AssigneeRoleEnum.Participant,
                    ConsultSrcTaskId = srcTaskId,
                    SignId = p.UserId,
                    SignName = p.UserName,
                    GroupId = !string.IsNullOrEmpty(p.GroupId) ? p.GroupId : activityInstance.GroupId,
                    GroupName = !string.IsNullOrEmpty(p.GroupName) ? p.GroupName : activityInstance.GroupName,
                    GroupRole = !string.IsNullOrEmpty(p.GroupRole) ? p.GroupRole : activityInstance.GroupRole,
                    UnitId = !string.IsNullOrEmpty(p.UnitId) ? p.UnitId : activityInstance.UnitId,
                    UnitCode = !string.IsNullOrEmpty(p.UnitCode) ? p.UnitCode : activityInstance.UnitCode,
                    UnitName = !string.IsNullOrEmpty(p.UnitName) ? p.UnitName : activityInstance.UnitName,
                    TaskState = (short)TaskStateEnum.Waiting,
                    IsEMailSent = 0,
                    Idx = 0,
                    IsRead = 0,
                    CreatedUserId = context?.UserId,
                    CreatedUserName = context?.UserName,
                    CreatedDateTime = Sail.Clock.Now,
                    RecordStatusInvalid = 0
                };
                ApplyRunnerTaskMeta(entity, context);
                StampNewTaskClocks(entity, activateNow: true, Sail.Clock.Now);
                var newId = Insert(kit, entity);
                entity.TaskId = newId;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, entity, activityInstance, context, TaskNotifyKind.Created);
                existingUsers.Add(p.UserId);
                created++;
            }

            if (created == 0 && existingOpen.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.consult.noParticipant.warn");

            return WfDataManagedResult.Success();
        }

        /// <summary>阅办：仅参与者办结自己的待办（Completed）。</summary>
        public WfDataManagedResult Acknowledge(
            SQLBuilder kit,
            string taskId,
            FlowCommandContext context)
        {
            var task = GetTask(kit, taskId);
            if (task == null)
                return Sail.DataManageErrorAt("taskmanager.acknowledge.taskNotFound.warn");
            if (!AssigneeRoleHelper.IsAssist(task.AssigneeRole)
                && !AssigneeRoleHelper.IsInform(task.AssigneeRole))
                return Sail.DataManageErrorAt("taskmanager.acknowledge.requiresAssistOrInform.warn");
            if (AssigneeRoleHelper.IsInform(task.AssigneeRole)
                && TrackComment.HasAny(context))
                return Sail.DataManageErrorAt("taskmanager.acknowledge.informNoComment.warn");
            if (!string.Equals(task.SignId, context?.UserId, StringComparison.OrdinalIgnoreCase))
                return Sail.DataManageErrorAt("taskmanager.acknowledge.notMine.warn");
            if (task.TaskState != (short)TaskStateEnum.Waiting
                && task.TaskState != (short)TaskStateEnum.Reading)
                return Sail.DataManageErrorAt("taskmanager.acknowledge.notTodo.warn");

            EndTaskState(kit, taskId, TaskStateEnum.Completed, context);
            FireTaskLifecycle(kit, GetTask(kit, taskId), context, TaskNotifyKind.Completed);
            return WfDataManagedResult.Success();
        }

        /// <summary>收回沟通：取消源 Task 下仍打开的参与者待办。</summary>
        public WfDataManagedResult RecallConsult(
            SQLBuilder kit,
            string srcTaskId,
            FlowCommandContext context)
        {
            var srcTask = GetTask(kit, srcTaskId);
            if (srcTask == null)
                return Sail.DataManageErrorAt("taskmanager.recallconsult.taskNotFound.warn");
            if (!string.Equals(srcTask.SignId, context?.UserId, StringComparison.OrdinalIgnoreCase))
                return Sail.DataManageErrorAt("taskmanager.recallconsult.notMine.warn");
            if (srcTask.TaskState != (short)TaskStateEnum.Waiting
                && srcTask.TaskState != (short)TaskStateEnum.Reading)
                return Sail.DataManageErrorAt("taskmanager.recallconsult.notTodo.warn");

            var open = GetOpenParticipantsBySrc(kit, srcTaskId);
            if (open.Count == 0)
                return Sail.DataManageErrorAt("taskmanager.recallconsult.noOpenParticipants.warn");

            var am = Sail.ManagerFactory.Activities;
            var activityInstance = am.GetById(kit, srcTask.ActivityInstanceId);
            foreach (var t in open)
            {
                ApplyTaskEnd(t, TaskStateEnum.Canceled, context, TaskEndTypes.ConsultRecalled, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, nameof(RecallConsult)))
                    continue;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Cancelled);
            }

            return WfDataManagedResult.Success();
        }

        /// <summary>
        /// 节点离开时按 <paramref name="policy"/> 处置非主办打开待办（R12 / sf:roleLeave）：
        /// 缺省协办 Cancel、知会 Keep；沟通参与者跟随协办。
        /// </summary>
        public void CancelOpenParticipantsOnActivity(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            RoleLeavePolicy policy = null)
        {
            if (activityInstance == null)
                return;

            policy ??= RoleLeavePolicy.Default;

            var open = GetTaskListByActivity(
                    kit,
                    activityInstance.ProcessInstanceId,
                    activityInstance.ActivityInstanceId)
                .Where(t => t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading)
                .ToList();

            foreach (var t in open)
            {
                RoleLeaveAction action;
                if (AssigneeRoleHelper.IsAssist(t.AssigneeRole))
                    action = policy.ForAssist();
                else if (AssigneeRoleHelper.IsInform(t.AssigneeRole))
                    action = policy.ForInform();
                else
                    continue;

                if (action == RoleLeaveAction.Keep)
                    continue;

                if (action == RoleLeaveAction.Complete)
                {
                    ApplyTaskEnd(t, TaskStateEnum.Completed, context, TaskEndTypes.ActivityAutoCompleted, true, Sail.Clock.Now);
                    if (!TryCasEndSideClose(kit, t, nameof(CancelOpenParticipantsOnActivity)))
                        continue;
                    Sail.CapabilityDispatcher.FireTaskLifecycle(
                        kit, t, activityInstance, context, TaskNotifyKind.Completed);
                    continue;
                }

                ApplyTaskEnd(t, TaskStateEnum.Canceled, context, TaskEndTypes.ActivityCancelled, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, nameof(CancelOpenParticipantsOnActivity)))
                    continue;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Cancelled);
            }
        }

        /// <summary>
        /// 节点离开 / 会签阈值已达：关闭同活动剩余打开办理人待办。
        /// 同代理链优先 <see cref="TaskEndTypes.ProxyTaken"/>，否则 <see cref="TaskEndTypes.RaceTaken"/>。
        /// </summary>
        public void CloseOpenApproverTasksOnActivity(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            string preferredEndType = null,
            string completedSignId = null,
            string completedProxySignId = null)
        {
            if (activityInstance == null)
                return;

            var seats = GetTaskListByActivity(kit, activityInstance.ProcessInstanceId, activityInstance.ActivityInstanceId);
            var open = seats.Where(IsOpenApprover).ToList();
            if (open.Count == 0)
                return;

            // 离开节点仍关闭全部剩余主办。仅有明确代批关系时覆盖默认结束原因。
            ProxySeatMap? map = null;
            TaskEntity? root = null;
            if (!string.IsNullOrWhiteSpace(completedSignId) || !string.IsNullOrWhiteSpace(completedProxySignId))
            {
                var completed = seats.Where(t => t.TaskState == (short)TaskStateEnum.Completed
                    && AssigneeRoleHelper.EntersLeaveSeats(t.AssigneeRole));
                if (!string.IsNullOrWhiteSpace(context?.TaskId))
                    completed = completed.Where(t => string.Equals(t.TaskId, context.TaskId, StringComparison.OrdinalIgnoreCase));
                else
                    completed = completed.Where(t => string.Equals(t.SignId, completedSignId, StringComparison.OrdinalIgnoreCase)
                        && (string.IsNullOrWhiteSpace(completedProxySignId)
                            || string.Equals(t.ProxySignId, completedProxySignId, StringComparison.OrdinalIgnoreCase)));
                var matches = completed.Take(2).ToList();
                if (matches.Count == 1)
                {
                    map = new ProxySeatMap(seats);
                    root = map.Root(matches[0]);
                }
            }

            foreach (var t in open)
            {
                var endType = root != null && map?.Root(t) == root
                    ? TaskEndTypes.ProxyTaken
                    : preferredEndType ?? TaskEndTypes.RaceTaken;

                ApplyTaskEnd(t, TaskStateEnum.Closed, context, endType, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, nameof(CloseOpenApproverTasksOnActivity)))
                    continue;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Cancelled);
            }
        }

        /// <summary>关闭当前活动上全部打开待办（Waiting/Reading），记 Cancelled。</summary>
        public void CloseAllOpenTasksOnActivity(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context)
        {
            if (activityInstance == null)
                return;

            var open = GetTaskListByActivity(
                kit, activityInstance.ProcessInstanceId, activityInstance.ActivityInstanceId);
            if (open == null || open.Count == 0)
                return;

            foreach (var t in open)
            {
                if (t == null)
                    continue;
                if (t.TaskState != (short)TaskStateEnum.Waiting
                    && t.TaskState != (short)TaskStateEnum.Reading)
                    continue;

                ApplyTaskEnd(t, TaskStateEnum.Closed, context, TaskEndTypes.RaceTaken, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, nameof(CloseAllOpenTasksOnActivity)))
                    continue;
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, activityInstance, context, TaskNotifyKind.Cancelled);
            }
        }

        /// <summary>
        /// 会签未完成子节点取消时：按子 AI 关掉打开办理人待办（默认 RaceTaken）。
        /// </summary>
        public void CloseOpenApproverTasksOnActivityIds(
            SQLBuilder kit,
            string processInstanceId,
            IEnumerable<string> activityInstanceIds,
            FlowCommandContext context,
            string endType = null)
        {
            if (string.IsNullOrWhiteSpace(processInstanceId) || activityInstanceIds == null)
                return;

            var ids = activityInstanceIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (ids.Count == 0)
                return;

            var tasks = GetTaskListByActivityIds(kit, processInstanceId, ids);
            var end = string.IsNullOrWhiteSpace(endType) ? TaskEndTypes.RaceTaken : endType;
            foreach (var t in tasks)
            {
                if (t == null)
                    continue;
                if (t.TaskState != (short)TaskStateEnum.Waiting
                    && t.TaskState != (short)TaskStateEnum.Reading)
                    continue;
                if (!AssigneeRoleHelper.EntersLeaveSeats(t.AssigneeRole))
                    continue;

                ApplyTaskEnd(t, TaskStateEnum.Closed, context, end, true, Sail.Clock.Now);
                if (!TryCasEndSideClose(kit, t, nameof(CloseOpenApproverTasksOnActivityIds)))
                    continue;
                var ai = Sail.ManagerFactory.Activities.GetById(kit, t.ActivityInstanceId);
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, t, ai, context, TaskNotifyKind.Cancelled);
            }
        }

        public bool Delete(string taskId)
        {
            using var kit = Sail.UseRunSQL();
            return Delete(kit, taskId);
        }

        public bool Delete(SQLBuilder kit, string taskId)
        {
            Storage.DeleteById(kit, taskId);
            return true;
        }

        static bool TryAllowMineOrAdminTask(TaskEntity task, FlowCommandContext context)
        {
            if (context?.AdminOps == true)
                return true;
            return task != null
                && !string.IsNullOrWhiteSpace(context?.UserId)
                && string.Equals(task.SignId, context.UserId, StringComparison.OrdinalIgnoreCase);
        }

        bool TryAllowUrgeActor(SQLBuilder kit, TaskEntity task, FlowCommandContext context)
        {
            if (context?.AdminOps == true)
                return true;
            if (TryAllowMineOrAdminTask(task, context))
                return true;
            if (string.IsNullOrWhiteSpace(context?.UserId) || task == null)
                return false;
            var pi = Sail.ManagerFactory.ProcessInstances.GetById(kit, task.ProcessInstanceId);
            return pi != null
                && string.Equals(pi.CreatedUserId, context.UserId, StringComparison.OrdinalIgnoreCase);
        }
        #endregion
    }
}
