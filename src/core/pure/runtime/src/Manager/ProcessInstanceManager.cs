using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.log;
using sailflow.xml;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.run;
using sailflow.storage;

namespace sailflow.data
{
    /// <summary>
    /// 流程实例（sf_proc_instance）。
    /// 终态：无事务从 Client 取 kit；有事务只用传入的同一个 kit。
    /// </summary>
    public class ProcessInstanceManager : IProcessInstanceManager
    {
        public ProcessInstanceManager(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        protected SailClient Sail { get; }

        /// <summary>纯库层；须 <c>UseSailData</c> / <c>UseDefaultStorages</c> 注册（默认实现在 sailflow.data）。</summary>
        protected IProcessInstanceStorage Storage =>
            Sail.Storages.GetRequired<IProcessInstanceStorage>();

        /// <summary>业务硬失败：写 <see cref="SailFailLog"/> 后原样抛出。</summary>
        Exception FailThrow(Exception ex, string op, string detail = null)
        {
            SailFailLog.Exception(Sail, SailLogCategories.Engine, "ProcessInstance." + op, ex, detail);
            return ex;
        }
        #region Query
        public ProcessInstanceEntity GetProcessInstanceLatest(string bizPK, string processId, string version)
        {
            var kit = Sail.UseRunSQL();
            return GetProcessInstanceLatest(kit, bizPK, processId, version);
        }

        public ProcessInstanceEntity GetProcessInstanceLatest(
            SQLBuilder kit, string bizPK, string processId, string version)
            => GetProcessInstanceCurrent(kit, bizPK, processId, version);

        public ProcessInstanceEntity GetById(string processInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetById(kit, processInstanceId);
        }

        public ProcessInstanceEntity GetById(SQLBuilder kit, string processInstanceId)
            => Storage.GetById(kit, processInstanceId);

        /// <summary>
        /// 异步按 Id 取流程实例（Clip take(1)，可取消）。
        /// </summary>
        public Task<ProcessInstanceEntity> GetByIdAsync(
            SQLBuilder kit,
            string processInstanceId,
            CancellationToken cancellationToken = default)
            => Storage.GetByIdAsync(kit, processInstanceId, cancellationToken);

        private ProcessInstanceEntity GetByVersion(SQLBuilder kit, string processId, string version)
            => Storage.GetByVersion(kit, processId, version);

        public ProcessInstanceEntity GetByActivity(string activityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetByActivity(kit, activityInstanceId);
        }

        public ProcessInstanceEntity GetByActivity(SQLBuilder kit, string activityInstanceId)
        {
            var activityInstance = ActivityStorage.GetById(kit, activityInstanceId);
            return activityInstance == null
                ? null
                : Storage.GetById(kit, activityInstance.ProcessInstanceId);
        }

        public bool IsSubProcess(ProcessInstanceEntity entity)
            => !string.IsNullOrWhiteSpace(entity.InvokedActInstanceId) && !string.IsNullOrEmpty(entity.InvokedActivityId);

        public User GetProcessInitiator(string processInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetProcessInitiator(kit, processInstanceId);
        }

        public User GetProcessInitiator(SQLBuilder kit, string processInstanceId)
        {
            var entity = GetById(kit, processInstanceId);
            return new User { UserId = entity.CreatedUserId, UserName = entity.CreatedUserName };
        }

        public ProcessInstanceEntity GetProcessInstanceCurrent(string bizPK, string processId, string version)
        {
            var kit = Sail.UseRunSQL();
            return GetProcessInstanceCurrent(kit, bizPK, processId, version);
        }

        public ProcessInstanceEntity GetProcessInstanceCurrent(
            SQLBuilder kit, string bizPK, string processId, string version)
            => Storage.GetCurrentValid(kit, bizPK, processId, version);

        public IEnumerable<ProcessInstanceEntity> GetProcessInstance(string bizPK)
        {
            var kit = Sail.UseRunSQL();
            return Storage.ListValidByBiz(kit, bizPK);
        }

        public IEnumerable<ProcessInstanceEntity> GetProcessInstance(
            SQLBuilder kit, string bizPK, string processId, string version)
            => Storage.ListValidByBizProcessVersion(kit, bizPK, processId, version);

        public ProcessInstanceEntity GetSubProcessInstance(
            SQLBuilder kit, string bizPK, string processId, string subProcessId)
        {
            var list = Storage.ListValidSubProcess(kit, bizPK, processId, subProcessId);
            return PickSingleOpenSubProcess(list);
        }

        public ProcessInstanceEntity GetSubProcessInstanceByInvokedActivity(
            SQLBuilder kit, string bizPK, string processId, string invokedActivityId)
        {
            var list = Storage.ListValidSubProcessByInvokedActivity(kit, bizPK, processId, invokedActivityId);
            return PickSingleOpenSubProcess(list);
        }

        public ProcessInstanceEntity GetOpenSubProcessByInvoked(
            SQLBuilder kit, string invokedActivityInstanceId)
        {
            var list = Storage.ListOpenSubProcessByInvoked(kit, invokedActivityInstanceId);
            if (list.Count == 1)
                return list[0];
            if (list.Count == 0)
                return null;
            throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.GetSubProcessInstance.error")), "GetOpenSubProcessByInvoked");
        }

        ProcessInstanceEntity PickSingleOpenSubProcess(IList<ProcessInstanceEntity> list)
        {
            if (list == null || list.Count == 0)
                return null;

            var open = list
                .Where(p => p != null
                    && p.ProcessState != (short)ProcessStateEnum.Completed
                    && p.ProcessState != (short)ProcessStateEnum.Canceled
                    && p.ProcessState != (short)ProcessStateEnum.Discarded
                    && p.ProcessState != (short)ProcessStateEnum.Terminated)
                .ToList();
            if (open.Count == 1)
                return open[0];
            if (open.Count == 0)
                return null;
            throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.GetSubProcessInstance.error")), "GetSubProcessInstance");
        }

        public ProcessInstanceEntity GetRunningProcessInstance(string bizPK, string processId)
        {
            var kit = Sail.UseRunSQL();
            var list = Storage.ListValidReadyOrRunning(kit, bizPK, processId);
            return EnumHelper.GetFirst<ProcessInstanceEntity>(list.ToList());
        }

        public bool CheckSubProcessInstanceCompleted(SQLBuilder kit, string activityInstanceId, string activityId)
            => Storage.ListCompletedByInvoked(kit, activityInstanceId, activityId).Count >= 1;
        #endregion

        #region Write
        public string Insert(ProcessInstanceEntity entity)
        {
            var kit = Sail.UseRunSQL();
            return Insert(kit, entity);
        }

        public string Insert(SQLBuilder kit, ProcessInstanceEntity entity)
            => Insert(kit, entity, context: null);

        public string Insert(SQLBuilder kit, ProcessInstanceEntity entity, FlowCommandContext context)
        {
            var id = Storage.Insert(kit, entity);
            if (!string.IsNullOrWhiteSpace(id))
                entity.ProcessInstanceId = id;
            if (context != null && string.IsNullOrWhiteSpace(context.ProcessInstanceId))
                context.ProcessInstanceId = entity.ProcessInstanceId;
            var hookCtx = context ?? BuildCreateHookContext(entity);
            var processEntity = Sail.ManagerFactory.Processes.GetByVersion(
                kit, entity.ProcessId, entity.Version, throwException: false);
            RunProcessInstanceCreateHooks(kit, hookCtx, processEntity, entity);
            Storage.Update(kit, entity);
            return id;
        }

        static FlowCommandContext BuildCreateHookContext(ProcessInstanceEntity entity) =>
            new()
            {
                ProcessInstanceId = entity?.ProcessInstanceId,
                ProcessId = entity?.ProcessId,
                Version = entity?.Version,
                BizChannel = entity?.BizChannel,
                BizPK = entity?.BizPK,
                BizType = entity?.BizType,
                BizCode = entity?.BizCode,
                BizName = entity?.BizName,
                UserId = entity?.CreatedUserId,
                UserName = entity?.CreatedUserName,
                CommandOperation = FlowOperation.Start,
            };

        public void Update(ProcessInstanceEntity entity)
        {
            var kit = Sail.UseRunSQL();
            Update(kit, entity);
        }

        /// <summary>
        /// 按主键更新。约定：实体只带主键与变更列，其余 null；
        /// 复合 where / CAS 走 Storage.UpdateState。
        /// </summary>
        public void Update(SQLBuilder kit, ProcessInstanceEntity entity)
            => Storage.Update(kit, entity);

        protected ITaskStorage TaskStorage =>
            Sail.Storages.GetRequired<ITaskStorage>();

        protected IActivityInstanceStorage ActivityStorage =>
            Sail.Storages.GetRequired<IActivityInstanceStorage>();

        protected ITransitionInstanceStorage TransitionStorage =>
            Sail.Storages.GetRequired<ITransitionInstanceStorage>();

        protected IProcessVariableStorage VariableStorage =>
            Sail.Storages.GetRequired<IProcessVariableStorage>();

        public ProcessInstanceEntity CreateNewProcessInstanceObject(
            FlowCommandContext context,
            ProcessEntity processEntity,
            SubProcessNode subProcessNode = null,
            SQLBuilder kit = null)
        {
            context?.ApplyBizData();

            var entity = new ProcessInstanceEntity
            {
                ProcessId = processEntity.ProcessId,
                ProcessName = processEntity.ProcessName,
                Version = processEntity.Version,
                Title = null,
                BizType = context?.BizType,
                BizChannel = context?.BizChannel,
                BizPK = context?.BizPK,
                BizCode = context?.BizCode,
                BizName = context?.BizName,
                ProcessState = (int)ProcessStateEnum.Running,
                StartUnitId = !string.IsNullOrWhiteSpace(context?.StartUnitId)
                    ? context.StartUnitId
                    : context?.CompanyId,
                StartUnitCode = context?.StartUnitCode,
                StartUnitName = context?.StartUnitName,
                CreatedUserId = context?.UserId,
                CreatedUserName = context?.UserName,
                CreatedDateTime = Sail.Clock.Now,
                UpdatedUserId = context?.UserId,
                UpdatedUserName = context?.UserName,
                UpdatedDateTime = Sail.Clock.Now,
                RecordStatusInvalid = 0
            };

            if (subProcessNode != null)
            {
                entity.InvokedActivityId = subProcessNode.ActivityInstance.ActivityId;
                entity.InvokedActInstanceId = subProcessNode.ActivityInstance.ActivityInstanceId;
                if (subProcessNode.SubProcessNested != null)
                {
                    // 嵌套子图 BPMN id 落在 pi_i_activity_id；pi_sub_proc_id 只写父流程 Guid
                    entity.ProcessId = subProcessNode.ActivityInstance.ProcessId;
                    entity.SubProcessId = subProcessNode.ActivityInstance.ProcessId;
                    entity.SubProcessType = (short)SubProcessTypeEnum.Nested;
                }
                else
                {
                    entity.SubProcessId = subProcessNode.SubProcessId;
                    entity.SubProcessType = (short)SubProcessTypeEnum.Referenced;
                    entity.SubProcessDefId = subProcessNode.SubProcessDefId;
                }
            }

            if (processEntity.EndType == (short)ProcessEndTypeEnum.Timer)
                entity.DueAt = CalculateOverdueDateTime(entity.CreatedDateTime.Value, processEntity.EndExpression);

            return entity;
        }

        private void RunProcessInstanceCreateHooks(
            SQLBuilder kit,
            FlowCommandContext context,
            ProcessEntity processEntity,
            ProcessInstanceEntity entity)
        {
            var regs = Sail.Capabilities.ProcessInstanceCreateHooks;
            if (regs.Count == 0) return;

            var ctx = new ProcessInstanceCreateContext
            {
                Context = context,
                Process = processEntity,
                Instance = entity,
                Kit = kit
            };

            var log = Sail.Log;
            var warnMs = Sail.CapabilityOptions?.SyncHookWarnMs ?? 0;
            var kitPresent = kit != null;

            foreach (var reg in regs)
            {
                if (reg?.Handler == null) continue;
                if (!MatchesCreateHook(reg, processEntity, entity)) continue;

                var timeoutMs = ResolveCreateHookTimeoutMs(reg);
                var label = CapabilityPluginNames.Display(reg.Name, reg.Title);
                log?.Debug(
                    SailLogCategories.CreateHook,
                    "开始 名称={0} 同事务Kit={1} 超时={2}毫秒 流程={3}",
                    label,
                    kitPresent ? "是" : "否",
                    timeoutMs,
                    processEntity?.ProcessCode ?? processEntity?.ProcessId ?? "-");

                var sw = Stopwatch.StartNew();
                try
                {
                    reg.Handler.OnCreating(ctx);
                    sw.Stop();
                    var elapsed = sw.ElapsedMilliseconds;

                    if (timeoutMs > 0 && elapsed > timeoutMs)
                    {
                        log?.Error(
                            SailLogCategories.CreateHook,
                            string.Format(
                                "失败 名称={0} 耗时={1}毫秒 原因=超时 超时={2}毫秒",
                                label, elapsed, timeoutMs));
                        throw new FlowSyncHookTimeoutException(
                            reg.Name,
                            EventFireTypeEnum.OnProcessStarting,
                            timeoutMs,
                            elapsed,
                            kitPresent);
                    }

                    if (warnMs > 0 && elapsed > warnMs)
                    {
                        log?.Warning(
                            SailLogCategories.CreateHook,
                            "偏慢 名称={0} 耗时={1}毫秒 告警={2}毫秒",
                            label, elapsed, warnMs);
                    }

                    log?.Debug(
                        SailLogCategories.CreateHook,
                        "结束 名称={0} 耗时={1}毫秒",
                        label, elapsed);
                }
                catch (FlowSyncHookTimeoutException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    log?.Error(
                        SailLogCategories.CreateHook,
                        ex,
                        "失败 名称={0} 耗时={1}毫秒",
                        label, sw.ElapsedMilliseconds);
                    throw;
                }
            }
        }

        private int ResolveCreateHookTimeoutMs(ProcessInstanceCreateHookRegistration reg)
        {
            if (reg?.TimeoutMs is int regMs)
                return regMs;
            if (reg?.Handler is ProcessInstanceCreateHookBase bas)
                return bas.TimeoutMs;
            return Sail.CapabilityOptions?.SyncHookTimeoutMs ?? 0;
        }

        private static bool MatchesCreateHook(
            ProcessInstanceCreateHookRegistration reg,
            ProcessEntity processEntity,
            ProcessInstanceEntity entity)
        {
            if (!FlowCapabilityMatch.MatchesProcess(
                    reg.Match,
                    reg.ProcessCodes,
                    reg.ProcessIds,
                    processEntity?.ProcessCode,
                    processEntity?.ProcessId))
                return false;

            if (!FlowCapabilityMatch.MatchesOptionalList(reg.BizChannels, entity?.BizChannel))
                return false;

            if (!FlowCapabilityMatch.MatchesOptionalList(reg.BizTypes, entity?.BizType))
                return false;

            return true;
        }

        private static DateTime CalculateOverdueDateTime(DateTime current, string expression)
        {
            var timeSpan = System.Xml.XmlConvert.ToTimeSpan(expression);
            return current.Add(timeSpan);
        }
        #endregion

        #region Business rules
        public ProcessInstanceEntity Complete(string processInstanceId, FlowCommandContext context)
        {
            var kit = Sail.UseRunSQL();
            return Complete(kit, processInstanceId, context);
        }

        public ProcessInstanceEntity Complete(SQLBuilder kit, string processInstanceId, FlowCommandContext context)
        {
            var processInstance = GetById(kit, processInstanceId);
            var processState = (ProcessStateEnum)Enum.Parse(typeof(ProcessStateEnum), processInstance.ProcessState.ToString());
            // 枚举是互斥状态值，禁止用按位或（Completed|Suspended==Suspended 会误放行）
            if (processState == ProcessStateEnum.Running)
            {
                var endedAt = Sail.Clock.Now;
                var n = Storage.UpdateState(
                    kit,
                    processInstanceId,
                    (short)ProcessStateEnum.Completed,
                    updatedUserId: context.UserId,
                    updatedUserName: context.UserName,
                    endedDateTime: endedAt,
                    endedUserId: context.UserId,
                    endedUserName: context.UserName,
                    expectedCurrentState: (short)ProcessStateEnum.Running);
                if (n <= 0)
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.complete.error")), "Complete");
                processInstance.ProcessState = (short)ProcessStateEnum.Completed;
                processInstance.EndedDateTime = endedAt;
                processInstance.EndedUserId = context.UserId;
                processInstance.EndedUserName = context.UserName;
                processInstance.UpdatedDateTime = endedAt;
                processInstance.UpdatedUserId = context.UserId;
                processInstance.UpdatedUserName = context.UserName;
                CascadeCloseOpenWork(kit, processInstanceId, context, endedAt);
                FlowCapabilityPipeline.FireProcessCompletedIfNeeded(
                    Sail, kit, context, processInstanceId, activityInstance: null, taskId: context?.TaskId);
            }
            else
            {
                throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.complete.error")), "Complete");
            }
            return processInstance;
        }

        public void Suspend(string processInstanceId, FlowCommandContext context)
        {
            var kit = Sail.UseRunSQL();
            Suspend(kit, processInstanceId, context);
        }

        public void Suspend(SQLBuilder kit, string processInstanceId, FlowCommandContext context)
        {
            var bEntity = GetById(kit, processInstanceId);
            var processState = (ProcessStateEnum)Enum.Parse(typeof(ProcessStateEnum), bEntity.ProcessState.ToString());
            if (processState == ProcessStateEnum.Running)
            {
                var n = Storage.UpdateState(
                    kit,
                    processInstanceId,
                    (short)ProcessStateEnum.Suspended,
                    context.UserId,
                    context.UserName,
                    expectedCurrentState: (short)ProcessStateEnum.Running);
                if (n <= 0)
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.suspend.error")), "Suspend");
                bEntity.ProcessState = (short)ProcessStateEnum.Suspended;
                bEntity.UpdatedDateTime = Sail.Clock.Now;
                bEntity.UpdatedUserId = context.UserId;
                bEntity.UpdatedUserName = context.UserName;
            }
            else
            {
                throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.suspend.error")), "Suspend");
            }
        }

        public void Resume(string processInstanceId, FlowCommandContext context)
        {
            var kit = Sail.UseRunSQL();
            Resume(kit, processInstanceId, context);
        }

        public void Resume(SQLBuilder kit, string processInstanceId, FlowCommandContext context)
        {
            var bEntity = GetById(kit, processInstanceId);
            var processState = (ProcessStateEnum)Enum.Parse(typeof(ProcessStateEnum), bEntity.ProcessState.ToString());
            if (processState == ProcessStateEnum.Suspended)
            {
                var n = Storage.UpdateState(
                    kit,
                    processInstanceId,
                    (short)ProcessStateEnum.Running,
                    context.UserId,
                    context.UserName,
                    expectedCurrentState: (short)ProcessStateEnum.Suspended);
                if (n <= 0)
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.resume.error")), "Resume");
                bEntity.ProcessState = (short)ProcessStateEnum.Running;
                bEntity.UpdatedDateTime = Sail.Clock.Now;
                bEntity.UpdatedUserId = context.UserId;
                bEntity.UpdatedUserName = context.UserName;
            }
            else
            {
                throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.resume.error")), "Resume");
            }
        }


        public void RecallSubProcess(SQLBuilder kit, string invokedActivityInstanceId, FlowCommandContext context)
        {
            var list = Storage.ListSuspendedByInvokedActivity(kit, invokedActivityInstanceId);

            if (list != null && list.Count == 1)
            {
                var bEntity = list[0];
                var n = Storage.UpdateState(
                    kit,
                    bEntity.ProcessInstanceId,
                    (short)ProcessStateEnum.Running,
                    context.UserId,
                    context.UserName,
                    expectedCurrentState: (short)ProcessStateEnum.Suspended);
                if (n <= 0)
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.recallsubprocess.error")), "RecallSubProcess");
                bEntity.ProcessState = (short)ProcessStateEnum.Running;
                bEntity.UpdatedDateTime = Sail.Clock.Now;
                bEntity.UpdatedUserId = context.UserId;
                bEntity.UpdatedUserName = context.UserName;
            }
            else
            {
                throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.recallsubprocess.error")), "RecallSubProcess");
            }
        }


        public void Reverse(SQLBuilder kit, string processInstanceId, FlowCommandContext currentUser)
        {
            var bEntity = GetById(kit, processInstanceId);
            var reversible = new short[]
            {
                (short)ProcessStateEnum.Completed,
                (short)ProcessStateEnum.Terminated,
                (short)ProcessStateEnum.Canceled,
                (short)ProcessStateEnum.Discarded
            };
            if (bEntity.ProcessState != null && Array.IndexOf(reversible, bEntity.ProcessState.Value) >= 0)
            {
                var n = Storage.UpdateState(
                    kit,
                    processInstanceId,
                    (short)ProcessStateEnum.Running,
                    currentUser.UserId,
                    currentUser.UserName,
                    expectedCurrentStates: reversible,
                    recordStatusInvalid: 0,
                    clearEnded: true);
                if (n <= 0)
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.reverse.error")), "Reverse");
                bEntity.ProcessState = (short)ProcessStateEnum.Running;
                bEntity.RecordStatusInvalid = 0;
                bEntity.EndedDateTime = null;
                bEntity.EndedUserId = null;
                bEntity.EndedUserName = null;
                bEntity.UpdatedUserId = currentUser.UserId;
                bEntity.UpdatedUserName = currentUser.UserName;
                bEntity.UpdatedDateTime = Sail.Clock.Now;
            }
            else
            {
                throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.reverse.error")), "Reverse");
            }
        }

        public bool Cancel(FlowCommandContext context)
        {
            using (var kit = Sail.UseRunSQL())
            {
                kit.beginTransaction();
                var ok = Cancel(kit, context);
                kit.commit();
                return ok;
            }
        }

        public bool Cancel(SQLBuilder kit, FlowCommandContext context)
        {
            try
            {
                // 优先 ProcessInstanceId（与 RunAction 锁键一致）；禁止盲 Latest 改错实例
                ProcessInstanceEntity entity;
                if (!string.IsNullOrWhiteSpace(context?.ProcessInstanceId))
                    entity = GetById(kit, context.ProcessInstanceId.Trim());
                else
                    entity = GetProcessInstanceLatest(kit, context.BizPK, context.ProcessId, context.Version);

                if (entity == null || entity.ProcessState != (short)ProcessStateEnum.Running)
                    throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.cancel.error")), "Cancel");

                var n = Storage.UpdateState(
                    kit,
                    entity.ProcessInstanceId,
                    (short)ProcessStateEnum.Canceled,
                    updatedUserId: context.UserId,
                    updatedUserName: context.UserName,
                    expectedCurrentState: (short)ProcessStateEnum.Running,
                    recordStatusInvalid: 1);
                if (n <= 0)
                    throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.cancel.error")), "Cancel");
                entity.ProcessState = (short)ProcessStateEnum.Canceled;
                entity.RecordStatusInvalid = 1;
                entity.UpdatedUserId = context.UserId;
                entity.UpdatedUserName = context.UserName;
                entity.UpdatedDateTime = Sail.Clock.Now;
                CascadeCloseOpenWork(kit, entity.ProcessInstanceId, context, Sail.Clock.Now);
                return true;
            }
            catch (System.Exception e)
            {
                throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.cancel.error", e.Message)), "Cancel");
            }
        }

        public bool Discard(FlowCommandContext context)
        {
            using (var kit = Sail.UseRunSQL())
            {
                kit.beginTransaction();
                try
                {
                    Discard(kit, context);
                    kit.commit();
                    return true;
                }
                catch (System.Exception e)
                {
                    throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.discard.error", e.Message)), "Discard");
                }
            }
        }

        public void Discard(SQLBuilder kit, FlowCommandContext context)
        {
            if (string.IsNullOrWhiteSpace(context?.ProcessInstanceId))
                throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.discard.error")), "Discard");

            var entity = GetById(kit, context.ProcessInstanceId.Trim());
            if (entity == null)
                throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.discard.error")), "Discard");

            var allowed = new short[]
            {
                (short)ProcessStateEnum.Running,
                (short)ProcessStateEnum.Ready,
                (short)ProcessStateEnum.Suspended
            };
            if (entity.ProcessState == null || Array.IndexOf(allowed, entity.ProcessState.Value) < 0)
                throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.discard.error")), "Discard");

            var endedAt = Sail.Clock.Now;
            var n = Storage.UpdateState(
                kit,
                entity.ProcessInstanceId,
                (short)ProcessStateEnum.Discarded,
                updatedUserId: context.UserId,
                updatedUserName: context.UserName,
                endedDateTime: endedAt,
                endedUserId: context.UserId,
                endedUserName: context.UserName,
                expectedCurrentStates: allowed,
                recordStatusInvalid: 1);
            if (n <= 0)
                throw FailThrow(new WorkflowException(Sail.Messages.GetEngineMessage("processinstancemanager.discard.error")), "Discard");

            CascadeCloseOpenWork(kit, entity.ProcessInstanceId, context, endedAt);
        }

        public bool Terminate(FlowCommandContext context)
        {
            using (var kit = Sail.UseRunSQL())
            {
                kit.beginTransaction();
                try
                {
                    ProcessInstanceEntity entity;
                    if (!string.IsNullOrWhiteSpace(context.ProcessInstanceId))
                        entity = GetById(kit, context.ProcessInstanceId);
                    else
                        entity = GetProcessInstanceLatest(kit, context.BizPK, context.ProcessId, context.Version);
                    var ok = Terminate(kit, entity, context);
                    kit.commit();
                    return ok;
                }
                catch (System.Exception ex)
                {
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.terminate.error", ex.Message)), "Terminate");
                }
            }
        }

        public bool Terminate(SQLBuilder kit, ProcessInstanceEntity entity, string userId, string userName)
            => Terminate(kit, entity, new FlowCommandContext { UserId = userId, UserName = userName });

        public bool Terminate(SQLBuilder kit, ProcessInstanceEntity entity, FlowCommandContext context)
        {
            if (entity == null)
                throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.terminate.error")), "Terminate");

            var userId = context?.UserId;
            var userName = context?.UserName;

            if (entity.ProcessState == (int)ProcessStateEnum.Running
                || entity.ProcessState == (int)ProcessStateEnum.Ready
                || entity.ProcessState == (int)ProcessStateEnum.Suspended)
            {
                var endedAt = Sail.Clock.Now;
                var n = Storage.UpdateState(
                    kit,
                    entity.ProcessInstanceId,
                    (short)ProcessStateEnum.Terminated,
                    updatedUserId: userId,
                    updatedUserName: userName,
                    endedDateTime: endedAt,
                    endedUserId: userId,
                    endedUserName: userName,
                    expectedCurrentStates: new short[]
                    {
                        (short)ProcessStateEnum.Running,
                        (short)ProcessStateEnum.Ready,
                        (short)ProcessStateEnum.Suspended
                    });
                if (n <= 0)
                    throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.terminate.error")), "Terminate");
                entity.ProcessState = (short)ProcessStateEnum.Terminated;
                entity.EndedUserId = userId;
                entity.EndedUserName = userName;
                entity.EndedDateTime = endedAt;
                entity.UpdatedUserId = userId;
                entity.UpdatedUserName = userName;
                entity.UpdatedDateTime = endedAt;

                CascadeCloseOpenWork(kit, entity.ProcessInstanceId, context, endedAt);
                return true;
            }
            throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.terminate.error")), "Terminate");
        }

        void CascadeCloseOpenWork(
            SQLBuilder kit,
            string processInstanceId,
            FlowCommandContext context,
            DateTime endedAt)
        {
            var userId = context?.UserId;
            var userName = context?.UserName;
            ActivityStorage.TerminateOpenByProcessInstance(
                kit, processInstanceId, endedAt, userId, userName);

            var openTasks = TaskStorage.ListOpenByProcessInstance(kit, processInstanceId)
                ?? new List<TaskEntity>();

            TaskStorage.CancelOpenByProcessInstance(
                kit, processInstanceId, endedAt, userId, userName);

            foreach (var task in openTasks)
            {
                task.TaskState = (short)TaskStateEnum.Canceled;
                task.RecordStatusInvalid = 1;
                task.CompletedAt = Sail.Clock.Now;
                task.EndedUserId = userId;
                task.EndedUserName = userName;
                ActivityInstanceEntity ai = null;
                if (!string.IsNullOrWhiteSpace(task.ActivityInstanceId))
                    ai = Sail.ManagerFactory.Activities.GetById(kit, task.ActivityInstanceId);
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    kit, task, ai, context, TaskNotifyKind.Cancelled);
            }
        }

        public bool SetOverdue(string processInstanceId, DateTime overdueDateTime, FlowCommandContext context)
        {
            var kit = Sail.UseRunSQL();
            return SetOverdue(kit, processInstanceId, overdueDateTime, context);
        }

        public bool SetOverdue(SQLBuilder kit, string processInstanceId, DateTime overdueDateTime, FlowCommandContext context)
        {
            var entity = GetById(kit, processInstanceId);
            if (entity.ProcessState == (int)ProcessStateEnum.Running
                || entity.ProcessState == (int)ProcessStateEnum.Ready
                || entity.ProcessState == (int)ProcessStateEnum.Suspended)
            {
                var now = Sail.Clock.Now;
                Update(kit, new ProcessInstanceEntity
                {
                    ProcessInstanceId = entity.ProcessInstanceId,
                    DueAt = overdueDateTime,
                    UpdatedUserId = context.UserId,
                    UpdatedUserName = context.UserName,
                    UpdatedDateTime = now
                });
                entity.DueAt = overdueDateTime;
                entity.UpdatedUserId = context.UserId;
                entity.UpdatedUserName = context.UserName;
                entity.UpdatedDateTime = now;
                return true;
            }
            throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.setoverdue.error")), "SetOverdue");
        }

        public bool Delete(string processInstanceId, bool isForced = false)
        {
            using (var kit = Sail.UseRunSQL())
            {
                kit.beginTransaction();
                var ok = Delete(kit, processInstanceId, isForced);
                kit.commit();
                return ok;
            }
        }

        public bool Delete(SQLBuilder kit, string processInstanceId, bool isForced = false)
        {
            var entity = GetById(kit, processInstanceId);
            if (entity == null) return false;
            if (entity.ProcessState == (int)ProcessStateEnum.Canceled || isForced)
            {
                TaskStorage.DeleteByProcessInstance(kit, processInstanceId);

                TransitionStorage.DeleteByProcessInstance(
                    kit, Sail.HotShard.ResolveTransitionTable(entity.ProcessId), processInstanceId);
                if (Sail.HotShard.IsSharded(entity.ProcessId))
                    TransitionStorage.DeleteByProcessInstance(
                        kit, Sail.HotShard.DefaultTransitionTable, processInstanceId);

                ActivityStorage.DeleteByProcessInstance(kit, processInstanceId);

                VariableStorage.DeleteByProcessInstance(
                    kit, Sail.HotShard.ResolveVariableTable(entity.ProcessId), processInstanceId);
                if (Sail.HotShard.IsSharded(entity.ProcessId))
                    VariableStorage.DeleteByProcessInstance(
                        kit, Sail.HotShard.DefaultVariableTable, processInstanceId);

                Storage.DeleteById(kit, processInstanceId);
                return true;
            }
            throw FailThrow(new ProcessInstanceException(Sail.Messages.GetEngineMessage("processinstancemanager.delete.error")), "Delete");
        }

        public bool Delete(string processId, string version)
        {
            using (var kit = Sail.UseRunSQL())
            {
                kit.beginTransaction();
                var list = Storage.ListByProcessAndVersion(kit, processId, version);
                if (list == null || list.Count == 0)
                    return false;
                foreach (var entity in list)
                {
                    if (entity == null || string.IsNullOrWhiteSpace(entity.ProcessInstanceId))
                        continue;
                    Delete(kit, entity.ProcessInstanceId, true);
                }
                kit.commit();
                return true;
            }
        }
        #endregion
    }
}
