
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.utils;
using sailflow.log;
using sailflow.run;
using sailflow.xml;
using sailflow.hub.Localize;
using sailflow.result;
using sailflow.storage;
using sailflow.events;
using sailflow.hooks;

namespace sailflow.data
{
    /// <summary>
    /// 活动实例管理类
    /// </summary>
    public class ActivityInstanceManager : IActivityInstanceManager
    {
        public ActivityInstanceManager(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        protected SailClient Sail { get; }

        protected IActivityInstanceStorage Storage =>
            Sail.Storages.GetRequired<IActivityInstanceStorage>();

        protected ITransitionInstanceStorage TransitionStorage =>
            Sail.Storages.GetRequired<ITransitionInstanceStorage>();

        Exception FailThrow(Exception ex, string op, string detail = null)
        {
            SailFailLog.Exception(Sail, SailLogCategories.Engine, "ActivityInstance." + op, ex, detail);
            return ex;
        }

        #region Activity instance data acquisition 活动实例数据获取
        /// <summary>
        /// 根据ID获取活动实例
        /// </summary>
        public ActivityInstanceEntity GetById(string activityInstanceId)
        {
            try
            {
                var kit = Sail.UseRunSQL();
                return GetById(kit, activityInstanceId);
            }
            catch (System.Exception e)
            {
                throw FailThrow(new ApplicationException(
                    Sail.Messages.GetEngineMessage("activityinstancemanager.getbyid.error", e.Message), e), "GetById");
            }
        }

        public ActivityInstanceEntity GetById(SQLBuilder kit, string activityInstanceId)
            => Storage.GetById(kit, activityInstanceId);

        /// <summary>
        /// 异步按 Id 取活动实例（Clip take(1)，可取消）。与同步 Repo.GetById 双轨。
        /// </summary>
        public async Task<ActivityInstanceEntity> GetByIdAsync(
            SQLBuilder kit,
            string activityInstanceId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await Storage.GetByIdAsync(kit, activityInstanceId, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// 获取流程当前运行节点信息
        /// </summary>
        public ActivityInstanceEntity GetRunningNode(FlowCommandContext context)
        {
            var kit = Sail.UseRunSQL();
            return GetRunningNode(kit, context, out _);
        }

        /// <summary>
        /// 获取流程当前运行节点信息
        /// </summary>
        public ActivityInstanceEntity GetRunningNode(FlowCommandContext context,
            out TaskViewEntity taskView)
        {
            var kit = Sail.UseRunSQL();
            return GetRunningNode(kit, context, out taskView);
        }

        /// <summary>
        /// 获取流程当前运行节点信息
        /// </summary>
        public ActivityInstanceEntity GetRunningNode(SQLBuilder kit,
            FlowCommandContext context,
            out TaskViewEntity taskView)
        {
            var taskId = context.TaskId;
            taskView = null;

            var tm = Sail.ManagerFactory.Tasks;
            ActivityInstanceEntity runningNode = null;
            if (!string.IsNullOrWhiteSpace(taskId))
            {
                taskView = tm.GetTaskView(kit, taskId);
                if (taskView == null)
                    return null;
                if (!MatchesEnvelopeProcessInstance(context, taskView.ProcessInstanceId))
                {
                    taskView = null;
                    return null;
                }
                runningNode = GetById(kit, taskView.ActivityInstanceId);
                return runningNode;
            }

            var version = ResolveRunningListVersion(kit, context);
            var activityInstanceList = GetRunningActivityInstanceList(kit, context.BizPK, context.ProcessId, version).ToList();
            if (activityInstanceList == null || activityInstanceList.Count == 0)
            {
                var message = Sail.Messages.GetEngineMessage("activityinstancemanager.getrunningnode.error");
                var e = new WorkflowException(message);
                ILogManager.RecordLog(Sail, message, LogEventType.Exception, LogPriority.Normal, null, e);
                throw e;
            }

            if (activityInstanceList.Count == 1)
            {
                runningNode = activityInstanceList[0];
                taskView = tm.GetTaskOfMineByActivityInstance(kit, runningNode.ActivityInstanceId, context.UserId);
            }
            else if (activityInstanceList.Count > 1)
            {
                // P2-N2：多并行以本人打开待办选型；0 或 >1 命中均失败，禁止静默首条
                ActivityInstanceEntity picked = null;
                TaskViewEntity pickedTv = null;
                var mineHits = 0;
                foreach (var ai in activityInstanceList)
                {
                    var mine = tm.GetTaskOfMineByActivityInstance(kit, ai.ActivityInstanceId, context.UserId);
                    if (mine == null)
                        continue;
                    mineHits++;
                    if (mineHits == 1)
                    {
                        picked = ai;
                        pickedTv = mine;
                    }
                }

                if (mineHits != 1)
                {
                    var key = mineHits == 0
                        ? "activityinstancemanager.getrunningnode.unique.error"
                        : "activityinstancemanager.getrunningnode.ambiguous.error";
                    var msgException = Sail.Messages.GetEngineMessage(key);
                    var e = new WorkflowException(msgException);
                    ILogManager.RecordLog(Sail, Sail.Messages.GetEngineMessage("activityinstancemanager.getrunningnode.error"),
                        LogEventType.Exception, LogPriority.Normal, null, e);
                    throw e;
                }

                runningNode = picked;
                taskView = pickedTv;
            }
            return runningNode;
        }

        /// <summary>
        /// 异步获取当前运行节点（可取消）。返回 (Node, TaskView)；语义对齐同步 <see cref="GetRunningNode(SQLBuilder, FlowCommandContext, out TaskViewEntity)"/>。
        /// </summary>
        public async Task<(ActivityInstanceEntity Node, TaskViewEntity TaskView)> GetRunningNodeAsync(
            SQLBuilder kit,
            FlowCommandContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tm = Sail.ManagerFactory.Tasks;
            TaskViewEntity taskView = null;
            ActivityInstanceEntity runningNode = null;

            var taskId = context.TaskId;
            if (!string.IsNullOrWhiteSpace(taskId))
            {
                taskView = await tm.GetTaskViewAsync(kit, taskId, cancellationToken).ConfigureAwait(false);
                if (taskView == null)
                    return (null, null);
                if (!MatchesEnvelopeProcessInstance(context, taskView.ProcessInstanceId))
                    return (null, null);
                runningNode = await GetByIdAsync(kit, taskView.ActivityInstanceId, cancellationToken)
                    .ConfigureAwait(false);
                return (runningNode, taskView);
            }

            var version = ResolveRunningListVersion(kit, context);
            var activityInstanceList = (await GetRunningActivityInstanceListAsync(
                    kit, context.BizPK, context.ProcessId, version, cancellationToken)
                .ConfigureAwait(false)).ToList();

            if (activityInstanceList == null || activityInstanceList.Count == 0)
            {
                var message = Sail.Messages.GetEngineMessage("activityinstancemanager.getrunningnode.error");
                var e = new WorkflowException(message);
                ILogManager.RecordLog(Sail, message, LogEventType.Exception, LogPriority.Normal, null, e);
                throw e;
            }

            if (activityInstanceList.Count == 1)
            {
                runningNode = activityInstanceList[0];
                taskView = await tm.GetTaskOfMineByActivityInstanceAsync(
                        kit, runningNode.ActivityInstanceId, context.UserId, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                // P2-N2：多并行以本人打开待办选型；0 或 >1 命中均失败，禁止静默首条
                ActivityInstanceEntity picked = null;
                TaskViewEntity pickedTv = null;
                var mineHits = 0;
                foreach (var ai in activityInstanceList)
                {
                    var mine = await tm.GetTaskOfMineByActivityInstanceAsync(
                            kit, ai.ActivityInstanceId, context.UserId, cancellationToken)
                        .ConfigureAwait(false);
                    if (mine == null)
                        continue;
                    mineHits++;
                    if (mineHits == 1)
                    {
                        picked = ai;
                        pickedTv = mine;
                    }
                }

                if (mineHits != 1)
                {
                    var key = mineHits == 0
                        ? "activityinstancemanager.getrunningnode.unique.error"
                        : "activityinstancemanager.getrunningnode.ambiguous.error";
                    var msgException = Sail.Messages.GetEngineMessage(key);
                    var e = new WorkflowException(msgException);
                    ILogManager.RecordLog(Sail, Sail.Messages.GetEngineMessage("activityinstancemanager.getrunningnode.error"),
                        LogEventType.Exception, LogPriority.Normal, null, e);
                    throw e;
                }

                runningNode = picked;
                taskView = pickedTv;
            }

            return (runningNode, taskView);
        }

        /// <summary>
        /// 获取退回源活动实例
        /// </summary>
        public ActivityInstanceEntity GetBackSrcActivityInstance(string currentActivityInstanceId)
        {
            var currentActivityInstance = GetById(currentActivityInstanceId);
            var backSrcActivityInstance = GetById(currentActivityInstance.BackSrcActInstanceId);

            return backSrcActivityInstance;
        }

        /// <summary>
        /// 判断是否是某个用户的办理任务（以打开中的 Task.SignId 为准，不用活动 SignIds 汇总）
        /// </summary>
        public bool IsMineTask(ActivityInstanceEntity entity,
            string userId)
        {
            if (entity == null || string.IsNullOrWhiteSpace(userId))
                return false;
            var mine = Sail.ManagerFactory.Tasks.GetTaskOfMineByActivityInstance(
                entity.ActivityInstanceId, userId);
            return mine != null;
        }

        /// <summary>
        /// 判断节点是否处于运行状态
        /// </summary>
        public Boolean IncludeRunningState(ActivityInstanceEntity activityInstance)
        {
            var isIncluded = false;
            if (activityInstance.ActivityState == (short)ActivityStateEnum.Ready
                || activityInstance.ActivityState == (short)ActivityStateEnum.Running
                || activityInstance.ActivityState == (short)ActivityStateEnum.Suspended)
            {
                isIncluded = true;
            }
            return isIncluded;
        }

        /// <summary>
        /// 获取活动节点实例
        /// </summary>
        public IList<ActivityInstanceEntity> GetActivityInstanceList(SQLBuilder kit, string processInstanceId)
            => Storage.ListByProcessInstance(kit, processInstanceId).ToList();

        /// <summary>
        /// 获取活动节点实例
        /// </summary>
        public ActivityInstanceEntity GetActivityInstanceLatest(string processInstanceId,
            string activityId)
        {
            var kit = Sail.UseRunSQL();
            return GetActivityInstanceLatest(kit, processInstanceId, activityId);
        }

        /// <summary>
        /// 获取最近的节点实例
        /// </summary>
        public ActivityInstanceEntity GetActivityInstanceLatest(SQLBuilder kit, string processInstanceId,
            string activityId)
            => Storage.GetLatestByProcessInstanceActivity(kit, processInstanceId, activityId);

        /// <summary>
        /// 获取最近的节点实例
        /// </summary>
        public ActivityInstanceEntity GetActivityInstanceLatest(string bizPK,
            string processId,
            string activityId)
        {
            var kit = Sail.UseRunSQL();
            return GetActivityInstanceLatest(kit, bizPK, processId, activityId);
        }

        public ActivityInstanceEntity GetActivityInstanceLatest(SQLBuilder kit, string bizPK,
            string processId,
            string activityId)
        {
            var list = Storage.ListByRunningProcessBizProcessActivity(kit, bizPK, processId, activityId);

            if (list.Count > 0)
            {
                var matchedActivityInstance = list[0];
                return GetById(kit, matchedActivityInstance.ActivityInstanceId);
            }

            return null;
        }

        /// <summary>
        /// 获取最近的节点实例
        /// </summary>
        public List<ActivityInstanceEntity> GetActivityInstanceList(string processId,
            string version,
            string activityId)
        {
            var kit = Sail.UseRunSQL();
            return Storage.ListReadyOrRunningByRunningProcessVersionActivity(kit, processId, version, activityId)
                .ToList();
        }

        /// <summary>
        /// 获取运行状态的活动实例
        /// </summary>
        public ActivityInstanceEntity GetActivityRunning(SQLBuilder kit, string processInstanceId,
            string activityId)
        {
            return GetActivityByState(kit, processInstanceId, activityId, ActivityStateEnum.Running);
        }

        /// <inheritdoc />
        public ActivityInstanceEntity GetActivityJoinPending(SQLBuilder kit, string processInstanceId,
            string activityId)
        {
            var open = ListJoinPendingOrdered(kit, processInstanceId, activityId);
            return open.Count > 0 ? open[0] : null;
        }

        /// <inheritdoc />
        public ActivityInstanceEntity GetOrCreateJoinPending(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            Func<ActivityInstanceEntity> createAndInsert,
            FlowCommandContext context)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            if (createAndInsert == null)
                throw new ArgumentNullException(nameof(createAndInsert));

            var existing = GetActivityJoinPending(kit, processInstanceId, activityId);
            if (existing != null)
                return existing;

            var created = createAndInsert();
            var open = ListJoinPendingOrdered(kit, processInstanceId, activityId);
            if (open.Count == 0)
                return created;

            var winner = open[0];
            for (var i = 1; i < open.Count; i++)
            {
                var dup = open[i];
                if (dup == null || string.IsNullOrWhiteSpace(dup.ActivityInstanceId))
                    continue;
                Cancel(kit, dup.ActivityInstanceId, context ?? new FlowCommandContext());
            }

            if (created != null
                && !string.IsNullOrWhiteSpace(created.ActivityInstanceId)
                && !string.Equals(
                    winner.ActivityInstanceId,
                    created.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase)
                && open.All(o => !string.Equals(
                    o?.ActivityInstanceId,
                    created.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase)))
            {
                // create 已插入但未出现在 pending 列表（极端）：仍尝试取消孤儿
                Cancel(kit, created.ActivityInstanceId, context ?? new FlowCommandContext());
            }

            return winner;
        }

        IList<ActivityInstanceEntity> ListJoinPendingOrdered(
            SQLBuilder kit, string processInstanceId, string activityId)
        {
            var running = Storage.ListByProcessInstanceActivityState(
                kit, processInstanceId, activityId, (short)ActivityStateEnum.Running);
            var activated = Storage.ListByProcessInstanceActivityState(
                kit, processInstanceId, activityId, (short)ActivityStateEnum.Activated);
            return (running ?? Array.Empty<ActivityInstanceEntity>())
                .Concat(activated ?? Array.Empty<ActivityInstanceEntity>())
                .Where(a => a != null)
                .OrderBy(a => a.CreatedDateTime ?? DateTime.MaxValue)
                .ThenBy(a => a.ActivityInstanceId, StringComparer.Ordinal)
                .ToList();
        }

        /// <inheritdoc />
        public void SetActivated(SQLBuilder kit, string activityInstanceId, FlowCommandContext context)
        {
            SetActivityState(kit, activityInstanceId, ActivityStateEnum.Activated, context);
        }

        /// <summary>
        /// 根据状态获取活动实例
        /// </summary>
        public ActivityInstanceEntity GetActivityByState(SQLBuilder kit, string processInstanceId,
            string activityId,
            ActivityStateEnum activityState)
        {
            ActivityInstanceEntity entity = null;
            var list = Storage.ListByProcessInstanceActivityState(
                kit, processInstanceId, activityId, (short)activityState);
            if (list.Count == 1)
            {
                entity = list[0];
            }
            return entity;
        }

        /// <summary>
        /// 获取已经运行完成的节点
        /// </summary>
        public List<ActivityInstanceEntity> GetActivityInstanceListCompleted(string bizPK,
            string processId)
        {
            var kit = Sail.UseRunSQL();
            return Storage.ListCompletedByRunningProcessBizProcess(kit, bizPK, processId).ToList();
        }

        /// <summary>
        /// 获取上一步已经完成活动的实例
        /// </summary>
        public ActivityInstanceEntity GetPreviousActivityInstanceSimple(ActivityInstanceEntity runningNode,
            string previousActivityId)
        {
            var kit = Sail.UseRunSQL();
            return GetPreviousActivityInstanceSimple(kit, runningNode, previousActivityId);
        }

        /// <summary>
        /// 获取上一步已经完成活动的实例
        /// </summary>
        public ActivityInstanceEntity GetPreviousActivityInstanceSimple(SQLBuilder kit, ActivityInstanceEntity runningNode,
            string previousActivityId)
        {
            ActivityInstanceEntity originalRunningNode = null;
            var processInstanceId = runningNode.ProcessInstanceId;

            if (runningNode.BackSrcActInstanceId != null)
            {
                originalRunningNode = GetById(kit, runningNode.BackOrgActInstanceId);
            }
            else
            {
                originalRunningNode = runningNode;
            }

            var instanceList = GetActivityInstanceListCompletedSimple(kit, processInstanceId, previousActivityId);

            var withoutBackSrcInfoList = instanceList.Where(a => a.BackSrcActInstanceId == null);

            var previousList = withoutBackSrcInfoList.Where(a => a.EndedUserId == originalRunningNode.CreatedUserId).ToList();
            if (previousList.Count > 0)
            {
                return previousList[0];
            }
            else if (withoutBackSrcInfoList.Count() == 1)
            {
                return withoutBackSrcInfoList.ToList()[0];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取完成状态的活动实例
        /// </summary>
        public IList<ActivityInstanceEntity> GetActivityInstanceListCompletedSimple(string processInstanceId,
            string activityId)
        {
            var kit = Sail.UseRunSQL();
            return GetActivityInstanceListCompletedSimple(kit, processInstanceId, activityId);
        }

        /// <summary>
        /// 获取完成状态的活动实例
        /// </summary>
        public IList<ActivityInstanceEntity> GetActivityInstanceListCompletedSimple(SQLBuilder kit, string processInstanceId,
            string activityId)
            => Storage.ListCompletedByProcessInstanceActivity(kit, processInstanceId, activityId);

        /// <summary>
        /// 由任务ID获取活动实例信息
        /// </summary>
        public ActivityInstanceEntity GetByTask(string taskId)
        {
            var kit = Sail.UseRunSQL();
            return GetByTask(kit, taskId);
        }

        /// <summary>
        /// 由任务ID获取活动实例信息
        /// </summary>
        public ActivityInstanceEntity GetByTask(SQLBuilder kit, string taskId)
        {
            ActivityInstanceEntity entity = null;
            var list = Storage.ListByTaskJoin(kit, taskId);
            if (list.Count == 1)
            {
                entity = list[0];
            }
            return entity;
        }

        /// <summary>
        /// 获取流程实例中运行的活动节点
        /// </summary>
        public IEnumerable<ActivityInstanceEntity> GetRunningActivityInstanceList(string bizPK,
            string processId,
            string version = null)
        {
            var kit = Sail.UseRunSQL();
            return GetRunningActivityInstanceList(kit, bizPK, processId, version);
        }

        /// <summary>
        /// 获取流程实例中运行的活动节点
        /// </summary>
        public IEnumerable<ActivityInstanceEntity> GetRunningActivityInstanceList(SQLBuilder kit, string bizPK,
            string processId,
            string version)
        {
            return Storage.ListRunningReadyByBizProcessVersion(kit, bizPK, processId, version);
        }

        /// <summary>
        /// 异步获取运行中活动实例列表（可取消）。
        /// </summary>
        public async Task<IEnumerable<ActivityInstanceEntity>> GetRunningActivityInstanceListAsync(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string version,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var list = await Storage.ListRunningReadyByBizProcessVersionAsync(
                    kit, bizPK, processId, version, cancellationToken)
                .ConfigureAwait(false);
            return list;
        }

        /// <summary>
        /// 获取主节点下已经完成的子节点列表
        /// </summary>
        public List<ActivityInstanceEntity> GetMultipleInstanceListCompleted(string mainActivityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetMultipleInstanceListCompleted(kit, mainActivityInstanceId);
        }

        /// <summary>
        /// 获取主节点下已经完成的子节点列表
        /// </summary>
        public List<ActivityInstanceEntity> GetMultipleInstanceListCompleted(SQLBuilder kit, string mainActivityInstanceId)
            => Storage.ListCompletedMultipleInstanceByMain(kit, mainActivityInstanceId).ToList();

        /// <summary>
        /// 获取已经完成的多实例子节点
        /// </summary>
        public List<ActivityInstanceEntity> GetPreviousParallelMultipleInstanceListCompleted(ActivityInstanceEntity runningNode,
            string previousActivityId)
        {
            var kit = Sail.UseRunSQL();
            return GetPreviousParallelMultipleInstanceListCompleted(kit, runningNode, previousActivityId);
        }

        /// <summary>
        /// 获取已经完成的多实例子节点
        /// </summary>
        public List<ActivityInstanceEntity> GetPreviousParallelMultipleInstanceListCompleted(SQLBuilder kit, ActivityInstanceEntity runningNode,
            string previousActivityId)
        {
            ActivityInstanceEntity originalRunningNode = null;
            if (runningNode.BackSrcActInstanceId != null)
            {
                originalRunningNode = GetById(kit, runningNode.BackOrgActInstanceId);
            }
            else
            {
                originalRunningNode = runningNode;
            }

            var instanceList = Storage.ListCompletedByProcessInstanceActivityOrderByEndedDesc(
                    kit, runningNode.ProcessInstanceId, previousActivityId)
                .ToList();

            var withoutBackSrcInfoList = instanceList.Where(a => a.BackSrcActInstanceId == null).ToList();

            var firstMIChild = withoutBackSrcInfoList.First(a => a.EndedUserId == originalRunningNode.CreatedUserId);

            return GetMultipleInstanceListCompleted(kit, firstMIChild.MainActInstanceId);
        }

        /// <summary>
        /// 判断是否为会签实例节点
        /// </summary>
        public Boolean IsMultipleInstanceChildren(ActivityInstanceEntity child)
        {
            return child.MainActInstanceId != null;
        }

        /// <summary>
        /// 过滤活动实例列表
        /// </summary>
        private List<ActivityInstanceEntity> FilteredActivityInstanceInTheSameBatch(List<ActivityInstanceEntity> instanceList)
        {
            var maxBackSrcActivityInstanceId = instanceList
                .Select(a => a.BackSrcActInstanceId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .OrderByDescending(id => id, StringComparer.Ordinal)
                .FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(maxBackSrcActivityInstanceId))
            {
                var childrenList = instanceList.Where<ActivityInstanceEntity>(a => a.BackSrcActInstanceId == maxBackSrcActivityInstanceId).ToList();
                return childrenList;
            }
            else
            {
                return instanceList;
            }
        }

        /// <summary>
        /// 根据活动状态获取会签节点的多实例节点
        /// </summary>
        public List<ActivityInstanceEntity> GetActivityMulitipleInstanceWithState(string mainActivityInstanceId,
            string processInstanceId,
            short? activityState = null)
        {
            var kit = Sail.UseRunSQL();
            return GetActivityMulitipleInstanceWithState(kit, mainActivityInstanceId, processInstanceId, activityState);
        }

        /// <summary>
        /// 获取同一批的主节点下的子节点列表记录
        /// 包括：需要过滤回退后的回退标识类型的过滤
        /// </summary>
        public IList<ActivityInstanceEntity> GetActivityMulitipleInstanceWithStateBatch(SQLBuilder kit, string processInstanceId,
            string mainActivityInstanceId,
            short? activityState)
        {
            var instanceList = GetActivityMulitipleInstanceWithState(kit,
                mainActivityInstanceId,
                processInstanceId,
                activityState).ToList<ActivityInstanceEntity>();

            instanceList = FilteredActivityInstanceInTheSameBatch(instanceList);
            return instanceList;
        }

        /// <summary>
        /// 根据活动状态获取会签节点的多实例节点
        /// </summary>
        public List<ActivityInstanceEntity> GetActivityMulitipleInstanceWithState(SQLBuilder kit, string mainActivityInstanceId,
            string processInstanceId,
            short? activityState)
            => Storage.ListMultipleInstanceChildren(kit, mainActivityInstanceId, processInstanceId, activityState)
                .ToList();

        /// <summary>
        /// 查询分支实例的个数
        /// </summary>
        public int GetGatewayInstanceCountByTransition(SQLBuilder kit, string splitActivityId,
            string splitActivityInstanceId,
            string processInstanceId)
            => TransitionStorage.CountFromSplit(kit, processInstanceId, splitActivityId, splitActivityInstanceId);

        /// <summary>
        ///  获取有效的分支数目
        /// </summary>
        public List<ActivityInstanceEntity> GetValidSplitedActivityInstanceList(SQLBuilder kit, string processInstanceId,
            string splitGatewayInstanceId)
            => TransitionStorage.ListValidActivitiesAfterGateway(kit, splitGatewayInstanceId).ToList();

        /// <summary>
        /// 获取有效的子节点列表
        /// </summary>
        public List<ActivityInstanceEntity> GetValidActivityInstanceListOfMI(string mainActivityInstanceId,
            string processInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetValidActivityInstanceListOfMI(kit, mainActivityInstanceId, processInstanceId);
        }

        /// <summary>
        /// 获取有效的子节点列表
        /// </summary>
        public List<ActivityInstanceEntity> GetValidActivityInstanceListOfMI(SQLBuilder kit, string mainActivityInstanceId,
            string processInstanceId)
        {
            var list = Storage.ListValidMultipleInstanceChildren(kit, mainActivityInstanceId, processInstanceId)
                .ToList();

            var backList = new List<string>();
            foreach (var child in list)
            {
                if (!string.IsNullOrWhiteSpace(child.BackSrcActInstanceId))
                {
                    if (backList.Any(a => a == child.BackSrcActInstanceId) == false)
                        backList.Add(child.BackSrcActInstanceId);
                }

                if (!string.IsNullOrWhiteSpace(child.BackOrgActInstanceId))
                {
                    if (backList.Any(a => a == child.BackOrgActInstanceId) == false)
                        backList.Add(child.BackOrgActInstanceId);
                }
            }

            if (backList.Count > 0)
            {
                string[] backArray = backList.ToArray();
                var validList = list.Where(a => !backArray.Contains(a.ActivityInstanceId)).ToList();
                return validList;
            }

            return list;
        }
        #endregion

        #region Create activity instance 创建活动实例
        /// <summary>
        /// 创建活动实例的对象
        /// </summary>
        public ActivityInstanceEntity CreateActivityInstanceObject(string bizChannel,
            string bizPK,
            string bizCode,
            string processId,
            string processInstanceId,
            Activity activity,
            FlowCommandContext context)
        {
            ActivityInstanceEntity instance = new ActivityInstanceEntity();
            instance.ActivityId = activity.ActivityId;
            instance.ActivityName = activity.ActivityName;
            instance.ActivityCode = activity.ActivityCode;
            instance.ActivityType = (short)activity.ActivityType;
            instance.WorkItemType = (short)activity.WorkItemType;
            instance.GateWayTypeId = activity.GatewayDetail != null ? (short)activity.GatewayDetail.DirectionType : null;
            instance.ProcessId = processId;
            instance.BizChannel = bizChannel;
            instance.BizPK = bizPK;
            instance.BizCode = bizCode;
            instance.ProcessInstanceId = processInstanceId;
            instance.TokensRequired = 1;
            instance.TokensHad = 1;
            instance.CreatedUserId = context.UserId;
            instance.CreatedUserName = context.UserName;
            instance.CreatedDateTime = System.DateTime.UtcNow;
            instance.DueAt = CalculateActivityOverdueDateTime(activity.BoundaryList, instance.CreatedDateTime.Value);
            instance.ActivityState = (short)ActivityStateEnum.Ready;
            instance.CanNotRenewInstance = 0;
            instance.ApprovalStatus = (short)ApprovalStatusEnum.Null;
            ApplyLeaveSnapshotFromActivity(instance, activity);

            return instance;
        }

        /// <summary>
        /// 计算活动节点过期时间
        /// </summary>
        private Nullable<DateTime> CalculateActivityOverdueDateTime(IList<Boundary> boundaryList,
            DateTime createdDateTime)
        {
            Nullable<DateTime> overdueDateTime = null;
            if (boundaryList != null && boundaryList.Count() > 0)
            {
                foreach (var boundary in boundaryList)
                {
                    if (boundary.EventTriggerType == EventTriggerEnum.Timer
                        && !string.IsNullOrEmpty(boundary.Expression))
                    {
                        var timeSpan = System.Xml.XmlConvert.ToTimeSpan(boundary.Expression);
                        overdueDateTime = createdDateTime.Add(timeSpan);
                        break;
                    }
                }
            }
            return overdueDateTime;
        }

        /// <summary>
        /// 根据主节点复制子节点
        /// </summary>
        public ActivityInstanceEntity CreateActivityInstanceObject(ActivityInstanceEntity main)
        {
            ActivityInstanceEntity instance = new ActivityInstanceEntity();
            instance.ActivityId = main.ActivityId;
            instance.ActivityName = main.ActivityName;
            instance.ActivityCode = main.ActivityCode;
            instance.ActivityType = main.ActivityType;
            instance.WorkItemType = main.WorkItemType;
            instance.GateWayTypeId = main.GateWayTypeId;
            instance.ProcessId = main.ProcessId;
            instance.BizChannel = main.BizChannel;
            instance.BizPK = main.BizPK;
            instance.BizCode = main.BizCode;
            instance.ProcessInstanceId = main.ProcessInstanceId;
            instance.TokensRequired = 1;
            instance.TokensHad = 1;
            instance.CreatedUserId = main.CreatedUserId;
            instance.CreatedUserName = main.CreatedUserName;
            instance.CreatedDateTime = System.DateTime.UtcNow;
            instance.ActivityState = (short)ActivityStateEnum.Ready;
            instance.CanNotRenewInstance = 0;
            instance.ApprovalStatus = (short)ApprovalStatusEnum.Null;

            return instance;
        }

        /// <summary>
        /// 创建活动实例的对象
        /// </summary>
        public ActivityInstanceEntity CreateBackwardActivityInstanceObject(string bizChannel,
            string bizPK,
            string bizCode,
            string processInstanceId,
            string processId,
            Activity activity,
            BackwardTypeEnum backwardType,
            string backSrcActivityInstanceId,
            string backOrgActivityInstanceId,
            FlowCommandContext context)
        {
            ActivityInstanceEntity instance = new ActivityInstanceEntity();
            instance.ActivityId = activity.ActivityId;
            instance.ActivityName = activity.ActivityName;
            instance.ActivityCode = activity.ActivityCode;
            instance.ActivityType = (short)activity.ActivityType;
            instance.WorkItemType = (short)activity.WorkItemType;
            instance.GateWayTypeId = activity.GatewayDetail != null ? (short)activity.GatewayDetail.DirectionType : null;
            instance.ProcessId = processId;
            instance.BizChannel = bizChannel;
            instance.BizPK = bizPK;
            instance.BizCode = bizCode;
            instance.ProcessInstanceId = processInstanceId;
            instance.BackwardType = (short)backwardType;
            instance.BackSrcActInstanceId = backSrcActivityInstanceId;
            instance.BackOrgActInstanceId = backOrgActivityInstanceId;
            instance.TokensRequired = 1;
            instance.TokensHad = 1;
            instance.CreatedUserId = context.UserId;
            instance.CreatedUserName = context.UserName;
            instance.CreatedDateTime = System.DateTime.UtcNow;
            instance.ActivityState = (short)ActivityStateEnum.Ready;
            instance.CanNotRenewInstance = 0;
            instance.ApprovalStatus = (short)ApprovalStatusEnum.Null;
            ApplyLeaveSnapshotFromActivity(instance, activity);

            return instance;
        }

        /// <summary>
        /// 从设计 Activity 拷贝 Leave 快照到 AI（加签只改发起人容器 Leave，不改节点快照）。
        /// </summary>
        public static void ApplyLeaveSnapshotFromActivity(ActivityInstanceEntity instance, Activity activity)
        {
            if (instance == null || activity == null)
                return;
            instance.LeaveJudgeType = activity.LeaveJudgeType;
            instance.LeaveJudgeParams = activity.LeaveJudgeParams;
        }

        /// <summary>
        /// 更新活动节点的Token数目
        /// </summary>
        public int IncreaseTokensHad(SQLBuilder kit, string activityInstanceId,
            FlowCommandContext context)
        {
            // CAS 自增：WHERE TokensHad=旧值，避免并行汇聚丢 token；返回库中成功后的值
            _ = context;
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var activityInstance = GetById(kit, activityInstanceId);
                if (activityInstance == null)
                    return 0;

                var prev = activityInstance.TokensHad;
                var next = (prev ?? 0) + 1;
                if (Storage.CasIncreaseTokensHad(kit, activityInstanceId, prev, next) > 0)
                    return next;
            }

            throw FailThrow(new WorkflowException(
                "IncreaseTokensHad CAS failed after retries. ActivityInstanceId=" + activityInstanceId), "IncreaseTokensHad");
        }
        #endregion

        #region Activity instance status setting 活动实例状态设置
        /// <summary>
        /// 活动实例被读取：仅 Ready→Running；已 Running 幂等；其它态拒绝（防闭态复活）。
        /// </summary>
        public void Read(SQLBuilder kit, string activityInstanceId,
            FlowCommandContext context)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            if (string.IsNullOrWhiteSpace(activityInstanceId))
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.activityNotRunnable.warn")
                        + " " + WfExceptionType.SetTaskRead_ActivityNotRunnable),
                    "Read");
            }

            var activityInstance = GetById(kit, activityInstanceId);
            if (activityInstance == null)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.activityNotRunnable.warn")
                        + " " + WfExceptionType.SetTaskRead_ActivityNotRunnable),
                    "Read");
            }

            var state = activityInstance.ActivityState ?? 0;
            if (state == (short)ActivityStateEnum.Running)
                return;

            if (state != (short)ActivityStateEnum.Ready)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.activityNotRunnable.warn")
                        + " " + WfExceptionType.SetTaskRead_ActivityNotRunnable),
                    "Read");
            }

            activityInstance.ActivityState = (short)ActivityStateEnum.Running;
            activityInstance.UpdatedUserId = context.UserId;
            activityInstance.UpdatedUserName = context.UserName;
            activityInstance.UpdatedDateTime = DateTime.UtcNow;
            if (Storage.UpdateState(
                    kit,
                    activityInstanceId,
                    (short)ActivityStateEnum.Running,
                    context.UserId,
                    context.UserName,
                    expectedCurrentState: (short)ActivityStateEnum.Ready) <= 0)
            {
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("taskmanager.settaskread.activityNotRunnable.warn")
                        + " " + WfExceptionType.SetTaskRead_ActivityNotRunnable),
                    "Read");
            }
        }

        /// <summary>
        /// 设置活动实例状态
        /// </summary>
        private void SetActivityState(SQLBuilder kit, string activityInstanceId,
            ActivityStateEnum activityState,
            FlowCommandContext context)
        {
            var activityInstance = GetById(kit, activityInstanceId);
            var expected = activityInstance?.ActivityState;
            activityInstance.ActivityState = (short)activityState;
            activityInstance.UpdatedUserId = context.UserId;
            activityInstance.UpdatedUserName = context.UserName;
            activityInstance.UpdatedDateTime = System.DateTime.UtcNow;
            var n = Storage.UpdateState(
                kit,
                activityInstanceId,
                (short)activityState,
                context.UserId,
                context.UserName,
                expectedCurrentState: expected);
            if (n <= 0)
                throw FailThrow(new WorkflowException("Activity state CAS missed."), "SetActivityState");
        }

        /// <summary>
        /// 撤销活动实例
        /// </summary>
        public void Withdraw(SQLBuilder kit, string activityInstanceId,
            FlowCommandContext context)
        {
            EndActivityState(kit, activityInstanceId, ActivityStateEnum.Withdrawed, context);
        }

        /// <summary>
        /// 退回活动实例
        /// </summary>
        public void SendBack(SQLBuilder kit, string activityInstanceId,
            FlowCommandContext context)
        {
            EndActivityState(kit, activityInstanceId, ActivityStateEnum.Sendbacked, context);
        }

        /// <summary>
        /// 设置活动结束状态
        /// </summary>
        private void EndActivityState(SQLBuilder kit, string activityInstanceId,
            ActivityStateEnum activityState,
            FlowCommandContext context)
        {
            var activityInstance = GetById(kit, activityInstanceId);
            if (activityInstance == null)
                throw FailThrow(new WorkflowException(
                    "Activity instance not found for EndState. ActivityInstanceId=" + activityInstanceId),
                    "EndActivityState");

            var endedAt = System.DateTime.UtcNow;
            var rows = Storage.EndState(
                kit,
                activityInstanceId,
                (short)activityState,
                endedAt,
                context?.UserId,
                context?.UserName);
            if (rows <= 0)
            {
                throw FailThrow(new WorkflowException(
                    "Activity is not in open state (CAS miss / already ended). ActivityInstanceId="
                    + activityInstanceId + " " + WfExceptionType.RunApp_NotInRunning),
                    "EndActivityState");
            }

            activityInstance.ActivityState = (short)activityState;
            activityInstance.EndedUserId = context?.UserId;
            activityInstance.EndedUserName = context?.UserName;
            activityInstance.EndedDateTime = endedAt;

            if (activityState == ActivityStateEnum.Completed)
                FireActivityCompleted(kit, activityInstance, context);
        }

        /// <summary>
        /// 活动实例完成
        /// </summary>
        public void Complete(SQLBuilder kit, string activityInstanceId,
            FlowCommandContext context)
        {
            EndActivityState(kit, activityInstanceId, ActivityStateEnum.Completed, context);
        }

        public void Complete(SQLBuilder kit, ActivityInstanceEntity activityInstance,
            FlowCommandContext context)
        {
            if (activityInstance == null || string.IsNullOrWhiteSpace(activityInstance.ActivityInstanceId))
                throw FailThrow(new WorkflowException("Activity instance required for Complete."), "Complete");

            var endedAt = System.DateTime.UtcNow;
            var rows = Storage.EndState(
                kit,
                activityInstance.ActivityInstanceId,
                (short)ActivityStateEnum.Completed,
                endedAt,
                context?.UserId,
                context?.UserName);
            if (rows <= 0)
            {
                throw FailThrow(new WorkflowException(
                    "Activity is not in open state (CAS miss / already ended). ActivityInstanceId="
                    + activityInstance.ActivityInstanceId + " " + WfExceptionType.RunApp_NotInRunning),
                    "Complete");
            }

            activityInstance.ActivityState = (short)ActivityStateEnum.Completed;
            activityInstance.EndedUserId = context?.UserId;
            activityInstance.EndedUserName = context?.UserName;
            activityInstance.EndedDateTime = endedAt;

            FireActivityCompleted(kit, activityInstance, context);
        }

        void FireActivityCompleted(SQLBuilder kit, ActivityInstanceEntity activityInstance, FlowCommandContext context)
        {
            var operation = context?.CommandOperation ?? FlowCommandAmbient.Current?.CommandOperation ?? FlowOperation.Run;
            var taskId = ResolveCompletedTaskId(kit, activityInstance, context, operation);
            ProcessInstanceEntity pi = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(activityInstance?.ProcessInstanceId))
                    pi = Sail.ProcessInstances.GetById(kit, activityInstance.ProcessInstanceId);
            }
            catch
            {
                // 补流程键失败不阻断活动办结
            }
            var keyed = FlowCapabilityPipeline.WithActivityInstanceKeys(context, pi, activityInstance);
            keyed.CommandOperation = operation;
            var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                Sail, kit, keyed, activityInstance.ProcessInstanceId, activityInstance, taskId,
                EventFireTypeEnum.OnActivityCompleted,
                operation);
            FlowCapabilityPipeline.AfterSuccess(Sail, kit, hookCtx, EventFireTypeEnum.OnActivityCompleted);
        }

        string ResolveCompletedTaskId(
            SQLBuilder kit,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            FlowOperation operation)
        {
            if (operation == FlowOperation.Close
                || activityInstance == null
                || string.IsNullOrWhiteSpace(activityInstance.ActivityInstanceId)
                || string.IsNullOrWhiteSpace(activityInstance.ProcessInstanceId))
                return null;

            try
            {
                if (!string.IsNullOrWhiteSpace(context?.TaskId))
                {
                    var hinted = Sail.ManagerFactory.Tasks.GetTask(kit, context.TaskId.Trim());
                    if (hinted != null
                        && string.Equals(
                            hinted.ActivityInstanceId,
                            activityInstance.ActivityInstanceId,
                            StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(hinted.TaskId))
                        return hinted.TaskId;
                }

                var tasks = Sail.ManagerFactory.Tasks.GetTaskListByActivity(
                    kit, activityInstance.ProcessInstanceId, activityInstance.ActivityInstanceId);
                if (tasks == null)
                    return null;
                var completed = tasks
                    .Where(t => t != null && t.TaskState == (short)TaskStateEnum.Completed)
                    .ToList();
                return completed.Count == 1 ? completed[0].TaskId : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 更新审批状态为同意
        /// </summary>
        public void SetApprovalStatus(SQLBuilder kit, string activityInstanceId)
            => SetApprovalStatus(kit, activityInstanceId, ApprovalStatusEnum.Agreed);

        /// <summary>空态写入显式席位；已有非 Null 不覆盖。</summary>
        public void SetApprovalStatus(SQLBuilder kit, string activityInstanceId, ApprovalStatusEnum status)
        {
            var activityInstance = GetById(kit, activityInstanceId);
            if (ApprovalStatusHelper.IsUnset(activityInstance.ApprovalStatus))
            {
                activityInstance.ApprovalStatus = (short)status;
                Update(kit, new ActivityInstanceEntity
                {
                    ActivityInstanceId = activityInstance.ActivityInstanceId,
                    ApprovalStatus = (short)status
                });
            }
        }

        /// <summary>
        /// 更新分支和合并之间的运行节点为阻止状态
        /// </summary>
        public void UpdateActivityInstanceBlockedBetweenSplitJoin(SQLBuilder kit, Activity gatewayActivity,
            ActivityInstanceEntity gatewayInstance,
            IProcessModel processModel)
        {
            var joinCount = 0;
            var splitCount = 0;
            var splitActivity = processModel.GetBackwardGatewayActivity(gatewayActivity, ref joinCount, ref splitCount);
            var taskActivityList = processModel.GetAllTaskActivityList(splitActivity, gatewayActivity);

            UpdateActivityInstanceBlockedBetweenSplitJoin(kit, gatewayInstance.ProcessInstanceId, taskActivityList);
        }

        /// <summary>
        /// 更新活动里面的活动为阻止状态
        /// </summary>
        private void UpdateActivityInstanceBlockedBetweenSplitJoin(SQLBuilder kit, string processInstanceId,
            IList<Activity> taskActivityList)
        {
            var idsin = taskActivityList.Select(a => a.ActivityId).ToList();
            Storage.SetBlockedCanNotRenew(kit, processInstanceId, idsin);
        }
        #endregion

        #region Activity instance record maintenance 活动实例记录维护
        /// <summary>
        /// 插入活动实例
        /// </summary>
        public string Insert(ActivityInstanceEntity entity)
        {
            var kit = Sail.UseRunSQL();
            return Insert(kit, entity);
        }

        public string Insert(SQLBuilder kit, ActivityInstanceEntity entity)
            => Insert(kit, entity, FlowCommandAmbient.Current);

        public string Insert(SQLBuilder kit, ActivityInstanceEntity entity, FlowCommandContext context)
        {
            if (entity.ActivityType == (short)ActivityTypeEnum.GatewayNode
                && string.IsNullOrEmpty(entity.ActivityName))
            {
                entity.ActivityName = "GATEWAY";
            }

            var id = Storage.Insert(kit, entity);
            if (!string.IsNullOrWhiteSpace(id))
                entity.ActivityInstanceId = id;
            FireActivityCreated(kit, entity, context ?? FlowCommandAmbient.Current);
            return id;
        }

        void FireActivityCreated(SQLBuilder kit, ActivityInstanceEntity entity, FlowCommandContext command)
        {
            if (entity == null || string.IsNullOrWhiteSpace(entity.ProcessInstanceId))
                return;
            ProcessInstanceEntity pi = null;
            try
            {
                pi = Sail.ProcessInstances.GetById(kit, entity.ProcessInstanceId);
            }
            catch
            {
                // 补业务键失败不阻断活动创建
            }

            var operation = command?.CommandOperation ?? FlowOperation.Run;
            // 单独组袋：子流程命令会带父流程 ProcessId/Version，Created 必须以本活动及其 PI 为准，且不改写办理中的 live context。
            var context = new FlowCommandContext
            {
                ProcessInstanceId = entity.ProcessInstanceId,
                ProcessId = FirstNonEmpty(entity.ProcessId, pi?.ProcessId, command?.ProcessId),
                Version = FirstNonEmpty(pi?.Version, command?.Version),
                BizChannel = FirstNonEmpty(pi?.BizChannel, entity.BizChannel, command?.BizChannel),
                BizPK = FirstNonEmpty(pi?.BizPK, entity.BizPK, command?.BizPK),
                BizType = FirstNonEmpty(pi?.BizType, command?.BizType),
                BizCode = FirstNonEmpty(pi?.BizCode, entity.BizCode, command?.BizCode),
                UserId = command?.UserId ?? entity.CreatedUserId,
                UserName = command?.UserName ?? entity.CreatedUserName,
                CommandOperation = operation,
                Conditions = command?.Conditions,
                NextActivityPerformers = command?.NextActivityPerformers,
                ControlParameterSheet = command?.ControlParameterSheet,
                DynamicVariables = command?.DynamicVariables,
                Tips = command?.Tips,
            };
            var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                Sail, kit, context, entity.ProcessInstanceId, entity, null,
                EventFireTypeEnum.OnActivityCreated, operation);
            FlowCapabilityPipeline.AfterSuccess(Sail, kit, hookCtx, EventFireTypeEnum.OnActivityCreated);
        }

        static string FirstNonEmpty(params string[] values)
        {
            if (values == null)
                return null;
            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
            return null;
        }

        /// <summary>
        /// 按主键更新活动实例。约定：实体只带主键与变更列，其余 null；
        /// 复合 where / CAS 走 UpdateState / EndState / CancelOpen。
        /// </summary>
        public void Update(ActivityInstanceEntity entity)
        {
            var kit = Sail.UseRunSQL();
            Update(kit, entity);
        }

        public void Update(SQLBuilder kit, ActivityInstanceEntity entity)
            => Storage.Update(kit, entity);

        /// <summary>
        /// 串行唤醒：仅当当前态为 Suspended 时 CAS 为 Ready。
        /// </summary>
        public bool TryResumeFromSuspended(SQLBuilder kit, ActivityInstanceEntity entity, FlowCommandContext context)
        {
            if (entity == null || string.IsNullOrWhiteSpace(entity.ActivityInstanceId))
                return false;
            var n = Storage.UpdateState(
                kit,
                entity.ActivityInstanceId,
                (short)ActivityStateEnum.Ready,
                context?.UserId,
                context?.UserName,
                expectedCurrentState: (short)ActivityStateEnum.Suspended);
            if (n <= 0)
                return false;
            entity.ActivityState = (short)ActivityStateEnum.Ready;
            return true;
        }

        /// <summary>
        /// 取消节点运行
        /// </summary>
        public void Cancel(SQLBuilder kit, string activityInstanceId,
            FlowCommandContext context)
        {
            Storage.CancelOpen(kit, activityInstanceId, context.UserId, context.UserName);
        }

        /// <summary>
        /// 取消主下未完成子 AI，并<strong>递归</strong>取消其后代（加签嵌套子树）。
        /// </summary>
        public void CancelUnCompletedMultipleInstance(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context)
        {
            CancelUnCompletedMultipleInstanceRecursive(kit, mainActivityInstanceId, context, depth: 0);
        }

        /// <summary>
        /// 淹没节点下全部未完成 SignForward 容器及其子树（Race 旁关时调用）。
        /// </summary>
        public void CancelSignForwardSubtreeUnder(SQLBuilder kit, string rootActivityInstanceId, FlowCommandContext context)
        {
            if (string.IsNullOrWhiteSpace(rootActivityInstanceId))
                return;
            var root = GetById(kit, rootActivityInstanceId);
            if (root == null || string.IsNullOrWhiteSpace(root.ProcessInstanceId))
                return;

            var direct = GetActivityMulitipleInstanceWithState(
                    kit, rootActivityInstanceId, root.ProcessInstanceId, null)
                .Where(c => c != null
                    && (c.ActivityState == (short)ActivityStateEnum.Ready
                        || c.ActivityState == (short)ActivityStateEnum.Running
                        || c.ActivityState == (short)ActivityStateEnum.Suspended))
                .ToList();

            foreach (var child in direct)
            {
                var isSfContainer = child.ComplexType == (short)ComplexTypeEnum.SignForward
                    && !string.IsNullOrEmpty(child.LeaveJudgeType);
                if (isSfContainer || child.ComplexType == (short)ComplexTypeEnum.SignForward)
                {
                    CancelUnCompletedMultipleInstanceRecursive(kit, child.ActivityInstanceId, context, 0);
                    if (child.ActivityState == (short)ActivityStateEnum.Ready
                        || child.ActivityState == (short)ActivityStateEnum.Running
                        || child.ActivityState == (short)ActivityStateEnum.Suspended)
                    {
                        // 复合 where：CancelOpen CAS，非整行 Update
                        Cancel(kit, child.ActivityInstanceId, context);
                        child.ActivityState = (short)ActivityStateEnum.Cancelled;
                        child.UpdatedUserId = context?.UserId;
                        child.UpdatedUserName = context?.UserName;
                        child.UpdatedDateTime = System.DateTime.UtcNow;
                        Sail.ManagerFactory.Tasks.CloseOpenApproverTasksOnActivityIds(
                            kit,
                            root.ProcessInstanceId,
                            new[] { child.ActivityInstanceId },
                            context,
                            TaskEndTypes.RaceTaken);
                    }
                }
            }
        }

        private void CancelUnCompletedMultipleInstanceRecursive(
            SQLBuilder kit,
            string mainActivityInstanceId,
            FlowCommandContext context,
            int depth)
        {
            if (string.IsNullOrWhiteSpace(mainActivityInstanceId) || depth > 32)
                return;

            var main = GetById(kit, mainActivityInstanceId);
            var processInstanceId = main?.ProcessInstanceId;

            var openChildren = string.IsNullOrWhiteSpace(processInstanceId)
                ? new List<ActivityInstanceEntity>()
                : GetActivityMulitipleInstanceWithStateBatch(
                        kit,
                        processInstanceId,
                        mainActivityInstanceId,
                        null)
                    .Where(c => c != null
                        && (c.ActivityState == (short)ActivityStateEnum.Ready
                            || c.ActivityState == (short)ActivityStateEnum.Running
                            || c.ActivityState == (short)ActivityStateEnum.Suspended))
                    .ToList();

            foreach (var child in openChildren)
                CancelUnCompletedMultipleInstanceRecursive(kit, child.ActivityInstanceId, context, depth + 1);

            Storage.UpdateChildrenState(
                kit,
                mainActivityInstanceId,
                (short)ActivityStateEnum.Cancelled,
                new short[]
                {
                    (short)ActivityStateEnum.Ready,
                    (short)ActivityStateEnum.Running,
                    (short)ActivityStateEnum.Suspended
                },
                context.UserId,
                context.UserName);

            if (!string.IsNullOrWhiteSpace(processInstanceId) && openChildren.Count > 0)
            {
                Sail.ManagerFactory.Tasks.CloseOpenApproverTasksOnActivityIds(
                    kit,
                    processInstanceId,
                    openChildren.Select(c => c.ActivityInstanceId),
                    context,
                    TaskEndTypes.RaceTaken);
            }
        }

        /// <summary>
        /// 撤销主节点及其下面的多实例子节点
        /// </summary>
        public void WithdrawMainIncludedChildNodes(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context)
        {
            SetActivityState(kit, mainActivityInstanceId, ActivityStateEnum.Withdrawed, context);
            WithdrawMultipleInstance(kit, mainActivityInstanceId, context);
        }

        /// <summary>
        /// 更新会签办理节点的节点状态
        /// </summary>
        private void WithdrawMultipleInstance(SQLBuilder kit, string mainActivityInstanceId, FlowCommandContext context)
        {
            Storage.UpdateChildrenState(
                kit,
                mainActivityInstanceId,
                (short)ActivityStateEnum.Withdrawed,
                new short[]
                {
                    (short)ActivityStateEnum.Ready,
                    (short)ActivityStateEnum.Suspended
                },
                context.UserId,
                context.UserName);
        }

        /// <summary>
        /// 重新使节点处于挂起状态
        /// </summary>
        public void Resuspend(SQLBuilder kit, string activityInstanceId, FlowCommandContext context)
        {
            SetActivityState(kit, activityInstanceId, ActivityStateEnum.Suspended, context);
        }

        /// <summary>
        /// 重新使节点处于运行状态
        /// </summary>
        public void Rerun(SQLBuilder kit, string activityInstanceId, FlowCommandContext context)
        {
            SetActivityState(kit, activityInstanceId, ActivityStateEnum.Running, context);
        }

        /// <summary>
        /// 删除活动实例
        /// </summary>
        public void Delete(string activityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            Delete(kit, activityInstanceId);
        }

        public void Delete(SQLBuilder kit, string activityInstanceId)
            => Storage.DeleteById(kit, activityInstanceId);
        #endregion

        #region Activity Instance Approval Status 活动实例审批状态
        /// <summary>
        ///  检查当前节点的通过类型
        /// </summary>
        public NodePassedResult CheckActivityInstancePassedResult(SQLBuilder kit, string activityInstanceId)
        {
            var result = NodePassedResult.Create(NodePassedTypeEnum.Default);
            if (activityInstanceId != null)
            {
                var activityInstance = GetById(kit, activityInstanceId);
                if (IsMultipleInstanceChildren(activityInstance) == true)
                {
                    var mainActivityInstance = GetById(kit, activityInstance.MainActInstanceId);
                    var nodePassedType = CheckMIPassRateInfo(kit, activityInstance, mainActivityInstance);
                    result = NodePassedResult.Create(nodePassedType);
                }
                else
                {
                    result = NodePassedResult.CreateByApprovalStatus(activityInstance.ApprovalStatus.Value);
                }
            }
            return result;
        }

        /// <summary>
        /// 检查会签节点通过率的满足情况
        /// </summary>
        public NodePassedTypeEnum CheckMIPassRateInfo(SQLBuilder kit, ActivityInstanceEntity currentActivityInstance,
            ActivityInstanceEntity mainActivityInstance)
        {
            return EvaluateLeaveOnActivity(kit, currentActivityInstance, mainActivityInstance);
        }

        /// <summary>
        /// 对主体 AI 做 Leave：seats = 直属 Task ∪ 直属子 AI 折合（同级）。
        /// </summary>
        public NodePassedTypeEnum EvaluateLeaveOnActivity(
            SQLBuilder kit,
            ActivityInstanceEntity currentActivityInstance,
            ActivityInstanceEntity subjectActivityInstance,
            ApprovalStatusEnum? previewCurrentSeat = null)
        {
            if (subjectActivityInstance == null)
                return NodePassedTypeEnum.Default;

            var childActivityInstanceList = GetValidActivityInstanceListOfMI(
                kit,
                subjectActivityInstance.ActivityInstanceId,
                subjectActivityInstance.ProcessInstanceId);

            var pipeline = Sail.AssigneePipeline;
            string leaveProcessId = subjectActivityInstance.ProcessId;
            string leaveVersion = null;
            try
            {
                var pi = Sail.ProcessInstances.GetById(
                    kit, subjectActivityInstance.ProcessInstanceId);
                leaveProcessId = pi?.ProcessId ?? leaveProcessId;
                leaveVersion = pi?.Version;
            }
            catch
            {
                /* 读版本失败时仍尝试 Leave */
            }

            if (pipeline != null)
            {
                var childIds = childActivityInstanceList?
                    .Select(c => c?.ActivityInstanceId)
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .ToList() ?? new List<string>();
                if (!string.IsNullOrWhiteSpace(currentActivityInstance?.ActivityInstanceId)
                    && !childIds.Contains(currentActivityInstance.ActivityInstanceId)
                    && !string.Equals(
                        currentActivityInstance.ActivityInstanceId,
                        subjectActivityInstance.ActivityInstanceId,
                        StringComparison.OrdinalIgnoreCase))
                    childIds.Add(currentActivityInstance.ActivityInstanceId);

                var directTasks = Sail.ManagerFactory.Tasks.GetTaskListByActivity(
                    kit,
                    subjectActivityInstance.ProcessInstanceId,
                    subjectActivityInstance.ActivityInstanceId);
                var childTasks = Sail.ManagerFactory.Tasks.GetTaskListByActivityIds(
                    kit,
                    subjectActivityInstance.ProcessInstanceId,
                    childIds);
                var seats = LeaveSeatProjector.BuildSeatsForActivity(
                    subjectActivityInstance,
                    directTasks,
                    childActivityInstanceList,
                    childTasks);

                if (previewCurrentSeat != null && seats != null && currentActivityInstance != null)
                {
                    var status = previewCurrentSeat.Value;
                    var agreed = status == ApprovalStatusEnum.Agreed;
                    var refused = status == ApprovalStatusEnum.Refused;
                    var abstain = status == ApprovalStatusEnum.Abstain;
                    var currentId = currentActivityInstance.ActivityInstanceId;
                    var currentSign = currentActivityInstance.SignIds;
                    seats = seats.Select(s =>
                    {
                        if (s == null)
                            return s;
                        var matchAi = !string.IsNullOrEmpty(currentId)
                            && string.Equals(s.ActivityInstanceId, currentId, StringComparison.OrdinalIgnoreCase);
                        var matchSign = !string.IsNullOrEmpty(currentSign)
                            && string.Equals(s.SignId, currentSign, StringComparison.OrdinalIgnoreCase);
                        if (!matchAi && !matchSign)
                            return s;
                        return new LeaveSeatSnapshot
                        {
                            SignId = s.SignId,
                            SignName = s.SignName,
                            Weight = s.Weight,
                            ProxySignId = s.ProxySignId,
                            Agreed = agreed,
                            Refused = refused,
                            Abstain = abstain,
                            ClosedOrCancelled = s.ClosedOrCancelled,
                            TaskId = s.TaskId,
                            ActivityInstanceId = s.ActivityInstanceId,
                            GroupId = s.GroupId
                        };
                    }).ToList();
                }

                if (pipeline.TryCanLeave(
                        new LeaveInvokeRequest
                        {
                            ProcessInstanceId = subjectActivityInstance.ProcessInstanceId,
                            ActivityInstanceId = currentActivityInstance?.ActivityInstanceId
                                ?? subjectActivityInstance.ActivityInstanceId,
                            ProcessId = leaveProcessId,
                            Version = leaveVersion,
                            CurrentActivityInstance = currentActivityInstance ?? subjectActivityInstance,
                            MainActivityInstance = subjectActivityInstance,
                            ChildActivityInstances = childActivityInstanceList,
                            Seats = seats,
                            Kit = kit
                        },
                        out var leave)
                    && leave != null)
                {
                    if (string.Equals(leave.Decision, LeaveDecisions.Passed, StringComparison.OrdinalIgnoreCase))
                        return NodePassedTypeEnum.Passed;
                    if (string.Equals(leave.Decision, LeaveDecisions.NotPassed, StringComparison.OrdinalIgnoreCase))
                        return NodePassedTypeEnum.NotPassed;
                    if (string.Equals(leave.Decision, LeaveDecisions.Waiting, StringComparison.OrdinalIgnoreCase))
                        return NodePassedTypeEnum.NeedToBeMoreApproved;
                    return NodePassedTypeEnum.Default;
                }

                throw FailThrow(new WfAssigneeException(
                    AssigneeReasonCodes.LeaveConfigMissing,
                    "LeaveJudge missing for activity '"
                    + (subjectActivityInstance.ActivityId ?? subjectActivityInstance.ActivityInstanceId?.ToString())
                    + "'. Configure LeaveJudge in designer (R6). ReasonCode="
                    + AssigneeReasonCodes.LeaveConfigMissing), "LeaveJudge");
            }

            _ = Sail.GetAssigneePipelineRequired();
            return NodePassedTypeEnum.Default;
        }

        /// <summary>是否为加签席位容器（发起人 AI，承载子规则 Leave）。</summary>
        public static bool IsSignForwardContainer(ActivityInstanceEntity ai)
            => ai != null
               && ai.ComplexType == (short)ComplexTypeEnum.SignForward
               && !string.IsNullOrEmpty(ai.LeaveJudgeType);

        /// <summary>
        /// 获取会签节点的审批通过率类型
        /// </summary>
        public Boolean GetMiApprovalThresholdStatus(SQLBuilder kit, ActivityInstanceEntity currentActivityInstance,
            ActivityInstanceEntity mainActivityInstance)
        {
            var finalPassed = false;
            var passedType = CheckMIPassRateInfo(kit, currentActivityInstance, mainActivityInstance);
            if (passedType == NodePassedTypeEnum.Passed)
            {
                finalPassed = true;
            }
            return finalPassed;
        }

        string ResolveRunningListVersion(SQLBuilder kit, FlowCommandContext context)
        {
            if (!string.IsNullOrWhiteSpace(context?.Version))
                return context.Version;
            if (string.IsNullOrWhiteSpace(context?.ProcessInstanceId))
                return context?.Version;
            var pi = Sail.ManagerFactory.ProcessInstances.GetById(kit, context.ProcessInstanceId.Trim());
            return pi?.Version ?? context?.Version;
        }

        static bool MatchesEnvelopeProcessInstance(FlowCommandContext context, string taskProcessInstanceId)
        {
            var envelope = context?.ProcessInstanceId;
            if (string.IsNullOrWhiteSpace(envelope) || string.IsNullOrWhiteSpace(taskProcessInstanceId))
                return true;
            return string.Equals(envelope.Trim(), taskProcessInstanceId.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        #endregion
    }
}
