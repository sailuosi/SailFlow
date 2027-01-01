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
using sailflow.log;
using sailflow.result;

namespace sailflow.hooks
{
    /// <summary>Gate / Hook / Notifier 分发与 Outbox 写入。</summary>
    public sealed class FlowCapabilityDispatcher
    {
        /// <summary>
        /// 初始化 FlowCapabilityDispatcher 的新实例。
        /// </summary>
        public FlowCapabilityDispatcher(SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            Registry = client.Capabilities;
        }

        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        public SailClient Sail { get; }
        /// <summary>
        /// 获取或设置 Registry。
        /// </summary>
        public FlowCapabilityRegistry Registry { get; }

        /// <summary>由流程定义 Id+Version 解析 <see cref="ProcessEntity.ProcessCode"/> 并缓存（经定义面）。</summary>
        public string ResolveProcessCode(SQLBuilder kit, string processId, string version) =>
            DefinitionMatchFacetCache.Resolve(Sail, kit, processId, version)?.ProcessCode;

        /// <summary>解析定义面（ProcessCode / AppType / GroupCode）。</summary>
        public DefinitionMatchFacet ResolveDefinitionFacet(SQLBuilder kit, string processId, string version) =>
            DefinitionMatchFacetCache.Resolve(Sail, kit, processId, version);

        /// <summary>Run 前 Gate；首个 Reject 即返回。</summary>
        public HookResult RunGates(SQLBuilder kit, FlowHookContext ctx)
        {
            if (ctx == null || Registry.Gates.Count == 0)
                return HookResult.Ok();

            EnsureProcessCode(kit, ctx);
            ctx.Kit = kit;
            var log = Sail.Log;

            foreach (var gate in Registry.Gates)
            {
                if (!MatchesGate(gate, ctx))
                    continue;

                try
                {
                    var result = gate.Handler.Validate(ctx);
                    if (result != null && !result.IsOk)
                    {
                        Sail.CapabilityMetrics?.IncrementGateReject();
                        log?.Warning(
                            SailLogCategories.Gate,
                            "拒绝 名称={0} 码={1} 说明={2} 流程实例={3}",
                            CapabilityPluginNames.Display(gate.Name, gate.Title),
                            result.Code ?? "-",
                            result.Message ?? "-",
                            ctx.ProcessInstanceId ?? "-");
                        return result;
                    }
                }
                catch (Exception ex)
                {
                    log?.Error(
                        SailLogCategories.Gate,
                        ex,
                        "失败 名称={0} 流程实例={1}",
                        CapabilityPluginNames.Display(gate.Name, gate.Title),
                        ctx.ProcessInstanceId ?? "-");
                    throw;
                }
            }

            return HookResult.Ok();
        }

        /// <summary>
        /// Sync Hook，FailFast。始终同线程执行（有 kit 时连接不可跨线程）。
        /// 软超时在 <c>Handle</c> 返回后判定；进度日志 BEGIN/END 经 <see cref="SailClient.Log"/>。
        /// <paramref name="kit"/> 应为办理事务连接；读写引擎库的钩子须 <see cref="FlowHookContext.RequireKit"/>，禁止另开连接。
        /// 单测可传 null（仅无 DB 的钩子）；生产路径由 Pipeline 传入 kit。
        /// </summary>
        public void RunSyncHooks(SQLBuilder kit, FlowHookContext ctx, EventFireTypeEnum eventType)
        {
            if (ctx == null || Registry.Hooks.Count == 0)
                return;

            ctx.EventType = eventType;
            EnsureProcessCode(kit, ctx);

            // 同事务 kit 挂到上下文，供 Sync Hook 读写未提交实体
            ctx.Kit = kit;

            var log = Sail.Log;
            var warnMs = Sail.CapabilityOptions?.SyncHookWarnMs ?? 0;
            var kitPresent = kit != null;
            if (!kitPresent)
            {
                log?.Warning(
                    SailLogCategories.SyncHook,
                    "RunSyncHooks kit=null event={0} PI={1} — DB Sync hooks must RequireKit (no UseRunSQL fallback)",
                    eventType,
                    ctx.ProcessInstanceId ?? "-");
            }

            foreach (var hook in Registry.Hooks.Where(h => h.Mode == HookMode.Sync))
            {
                if (!MatchesHook(hook, ctx, eventType))
                    continue;

                var timeoutMs = ResolveSyncHookTimeoutMs(hook);
                var hookLabel = CapabilityPluginNames.Display(hook.Name, hook.Title);
                log?.Debug(
                    SailLogCategories.SyncHook,
                    "开始 名称={0} 事件={1} 同事务Kit={2} 超时={3}毫秒 流程实例={4} 待办={5}",
                    hookLabel,
                    eventType,
                    kitPresent ? "是" : "否",
                    timeoutMs,
                    ctx.ProcessInstanceId ?? "-",
                    ctx.TaskId ?? "-");

                var sw = Stopwatch.StartNew();
                try
                {
                    hook.Handler.Handle(ctx);
                    sw.Stop();
                    var elapsed = sw.ElapsedMilliseconds;

                    if (timeoutMs > 0 && elapsed > timeoutMs)
                    {
                        Sail.CapabilityMetrics?.IncrementSyncHookTimeout();
                        log?.Error(
                            SailLogCategories.SyncHook,
                            string.Format(
                                "失败 名称={0} 事件={1} 耗时={2}毫秒 原因=超时 超时={3}毫秒",
                                hookLabel,
                                eventType,
                                elapsed,
                                timeoutMs));
                        throw new FlowSyncHookTimeoutException(
                            hook.Name, eventType, timeoutMs, elapsed, kitPresent);
                    }

                    if (warnMs > 0 && elapsed > warnMs)
                    {
                        log?.Warning(
                            SailLogCategories.SyncHook,
                            "偏慢 名称={0} 事件={1} 耗时={2}毫秒 告警={3}毫秒",
                            hookLabel,
                            eventType,
                            elapsed,
                            warnMs);
                    }

                    log?.Debug(
                        SailLogCategories.SyncHook,
                        "结束 名称={0} 事件={1} 耗时={2}毫秒",
                        hookLabel,
                        eventType,
                        elapsed);
                }
                catch (FlowSyncHookTimeoutException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    log?.Error(
                        SailLogCategories.SyncHook,
                        ex,
                        "失败 名称={0} 事件={1} 耗时={2}毫秒",
                        hookLabel,
                        eventType,
                        sw.ElapsedMilliseconds);
                    throw new FlowSyncHookException(hook.Name, eventType, ex);
                }

                Sail.CapabilityMetrics?.IncrementSyncHook();
            }
        }

        /// <summary>
        /// 解析 Sync 钩子超时：注册覆盖 → <see cref="FlowHookBase.TimeoutMs"/> → 全局回退。
        /// </summary>
        internal int ResolveSyncHookTimeoutMs(HookRegistration hook)
        {
            if (hook?.TimeoutMs is int regMs)
                return regMs;
            if (hook?.Handler is FlowHookBase bas)
                return bas.TimeoutMs;
            return Sail.CapabilityOptions?.SyncHookTimeoutMs ?? 0;
        }

        /// <summary>
        /// 事务信封外生命周期钩子（<see cref="EventFireTypeEnum.OnTransactionCommitted"/> /
        /// 仅 Sync BestEffort：异常/软超时只记日志，绝不 FailFast；<c>ctx.Kit</c> 须为空。
        /// AsyncOutbox 订阅这两事件时跳过并 Warning。
        /// </summary>
        public void RunTxLifecycleHooks(FlowHookContext ctx, EventFireTypeEnum eventType)
        {
            if (ctx == null || Registry.Hooks.Count == 0)
                return;

            if (eventType != EventFireTypeEnum.OnTransactionCommitted
                && eventType != EventFireTypeEnum.OnTransactionFailed)
                return;

            ctx.EventType = eventType;
            ctx.Kit = null;
            EnsureProcessCode(null, ctx);

            var log = Sail.Log;
            var warnMs = Sail.CapabilityOptions?.SyncHookWarnMs ?? 0;

            foreach (var hook in Registry.Hooks)
            {
                if (!MatchesHook(hook, ctx, eventType))
                    continue;

                var hookLabel = CapabilityPluginNames.Display(hook.Name, hook.Title);

                if (hook.Mode == HookMode.AsyncOutbox)
                {
                    log?.Warning(
                        SailLogCategories.TxLifecycle,
                        "跳过 名称={0} 事件={1} 原因=事务生命周期不支持AsyncOutbox",
                        hookLabel,
                        eventType);
                    continue;
                }

                if (hook.Mode != HookMode.Sync)
                    continue;

                var timeoutMs = ResolveSyncHookTimeoutMs(hook);
                log?.Debug(
                    SailLogCategories.TxLifecycle,
                    "开始 名称={0} 事件={1} 同事务Kit=否 超时={2}毫秒 流程实例={3} 待办={4}",
                    hookLabel,
                    eventType,
                    timeoutMs,
                    ctx.ProcessInstanceId ?? "-",
                    ctx.TaskId ?? "-");

                var sw = Stopwatch.StartNew();
                try
                {
                    hook.Handler.Handle(ctx);
                    sw.Stop();
                    var elapsed = sw.ElapsedMilliseconds;

                    if (timeoutMs > 0 && elapsed > timeoutMs)
                    {
                        log?.Error(
                            SailLogCategories.TxLifecycle,
                            string.Format(
                                "失败 名称={0} 事件={1} 耗时={2}毫秒 原因=超时 超时={3}毫秒 处理=BestEffort继续",
                                hookLabel,
                                eventType,
                                elapsed,
                                timeoutMs));
                    }
                    else if (warnMs > 0 && elapsed > warnMs)
                    {
                        log?.Warning(
                            SailLogCategories.TxLifecycle,
                            "偏慢 名称={0} 事件={1} 耗时={2}毫秒 告警={3}毫秒",
                            hookLabel,
                            eventType,
                            elapsed,
                            warnMs);
                    }

                    log?.Debug(
                        SailLogCategories.TxLifecycle,
                        "结束 名称={0} 事件={1} 耗时={2}毫秒",
                        hookLabel,
                        eventType,
                        elapsed);
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    log?.Error(
                        SailLogCategories.TxLifecycle,
                        ex,
                        "失败 名称={0} 事件={1} 耗时={2}毫秒 处理=BestEffort继续",
                        hookLabel,
                        eventType,
                        sw.ElapsedMilliseconds);
                }
            }
        }

        /// <summary>
        /// 由命令袋构建事务生命周期上下文（Kit 恒空）。
        /// </summary>
        public FlowHookContext BuildTxLifecycleContext(
            FlowCommandContext context,
            EventFireTypeEnum eventType,
            WfExecutedResult result,
            Exception failureException)
        {
            var processInstanceId = context?.ProcessInstanceId;
            if (string.IsNullOrEmpty(processInstanceId))
                processInstanceId = result?.ProcessInstanceIdStarted;

            return new FlowHookContext
            {
                BizChannel = context?.BizChannel,
                BizType = context?.BizType,
                BizPK = context?.BizPK,
                ProcessId = context?.ProcessId,
                ProcessCode = context?.ProcessCode,
                Version = context?.Version,
                ProcessInstanceId = processInstanceId,
                ActivityInstanceId = context?.ActivityInstanceId,
                TaskId = context?.TaskId,
                EventType = eventType,
                Operation = context?.CommandOperation ?? FlowOperation.Run,
                Kit = null,
                ExecutedStatus = result?.Status,
                FailureException = failureException,
                FailureMessage = failureException?.Message
                    ?? (result != null && result.Status != WfExecutedStatus.Success ? result.Message : null),
            };
        }

        /// <summary>Async Hook 写入 Outbox（kit 非空时同事务）。</summary>
        public void EnqueueAsyncHooks(SQLBuilder kit, FlowHookContext ctx, EventFireTypeEnum eventType)
        {
            if (ctx == null || Registry.Hooks.Count == 0)
                return;

            ctx.EventType = eventType;
            EnsureProcessCode(kit, ctx);

            var om = Sail.ManagerFactory.HookOutbox;
            var log = Sail.Log;
            foreach (var hook in Registry.Hooks.Where(h => h.Mode == HookMode.AsyncOutbox))
            {
                if (!MatchesHook(hook, ctx, eventType))
                    continue;

                // 快照不含 Kit / 事务失败字段；SignId、Operation 作为事件事实保留。
                string payload;
                try
                {
                    payload = Sail.JsonSerializer.Serialize(FlowHookOutboxPayload.Capture(ctx));
                }
                catch (Exception ex)
                {
                    log?.Error(
                        SailLogCategories.AsyncHook,
                        ex,
                        "入队失败 名称={0} 事件={1} 流程实例={2}",
                        CapabilityPluginNames.Display(hook.Name, hook.Title),
                        eventType,
                        ctx.ProcessInstanceId ?? "-");
                    throw;
                }

                var row = new HookOutboxEntity
                {
                    Kind = HookOutboxKinds.Hook,
                    HandlerName = hook.Name,
                    EventType = eventType.ToString(),
                    ProcessId = ctx.ProcessId,
                    ProcessCode = ctx.ProcessCode,
                    ProcessInstanceId = ctx.ProcessInstanceId,
                    ActivityInstanceId = ctx.ActivityInstanceId,
                    TaskId = ctx.TaskId,
                    PayloadJson = payload,
                };

                if (kit != null)
                    om.InsertPending(kit, row);
                else
                {
                    using var own = Sail.UseRunSQL();
                    om.InsertPending(own, row);
                }

                Sail.CapabilityMetrics?.IncrementOutboxEnqueue();
                log?.Message(
                    SailLogCategories.AsyncHook,
                    "入队 名称={0} 事件={1} 流程实例={2}",
                    CapabilityPluginNames.Display(hook.Name, hook.Title),
                    eventType,
                    ctx.ProcessInstanceId ?? "-");
            }
        }

        /// <summary>待办 Notifier 默认 AsyncOutbox；有办理 Scope 时先暂存，提交前收成动作批。</summary>
        public void EnqueueTaskNotifiers(SQLBuilder kit, TaskNotifyContext ctx)
        {
            if (ctx == null)
                return;

            var hasAction = Registry.TasksNotifiers.Count > 0;
            var hasBatch = Registry.BatchNotifiers.Count > 0;
            if (!hasAction && !hasBatch)
                return;

            EnsureProcessCode(kit, ctx);

            var scope = NotifyBatchStageScope.Current;
            if (scope != null)
            {
                if (hasAction)
                    scope.StageActionItem(ctx);
            }
            else if (hasAction)
            {
                FlushTasksNotifyBatches(kit, new[] { ctx });
            }

            if (hasBatch)
                StageBatchTaskNotifiers(ctx);
        }

        /// <summary>办理事务提交前：把 Scope 内明细按 PI 收成动作批并写入 Outbox。</summary>
        public void FlushStagedTaskNotifiers(SQLBuilder kit, NotifyBatchStageScope scope)
        {
            if (scope == null || Registry.TasksNotifiers.Count == 0)
                return;

            var items = scope.SnapshotActionItems();
            if (items == null || items.Count == 0)
                return;

            FlushTasksNotifyBatches(kit, items);
        }

        void FlushTasksNotifyBatches(SQLBuilder kit, IEnumerable<TaskNotifyContext> items)
        {
            foreach (var batch in TasksNotifyContext.SplitByProcessInstance(items))
            {
                foreach (var notifier in Registry.TasksNotifiers)
                {
                    var filtered = FilterTasksNotifyItems(notifier, batch.Items);
                    if (filtered.Count == 0)
                        continue;
                    EnqueueTasksNotifyOutbox(kit, notifier, TasksNotifyContext.FromItems(filtered));
                }
            }
        }

        static List<TaskNotifyContext> FilterTasksNotifyItems(
            TasksNotifierRegistration notifier,
            IList<TaskNotifyContext> items)
        {
            var filtered = new List<TaskNotifyContext>();
            if (items == null)
                return filtered;
            foreach (var item in items)
            {
                if (item != null && MatchesTasksNotifier(notifier, item))
                    filtered.Add(item);
            }
            return filtered;
        }

        void EnqueueTasksNotifyOutbox(SQLBuilder kit, TasksNotifierRegistration notifier, TasksNotifyContext batch)
        {
            var om = Sail.ManagerFactory.HookOutbox;
            var log = Sail.Log;
            var first = batch.Items[0];
            var taskId = batch.Items.Count == 1 ? first.TaskId : null;
            var activityInstanceId = batch.Items.All(i =>
                string.Equals(i.ActivityInstanceId, first.ActivityInstanceId, StringComparison.OrdinalIgnoreCase))
                ? first.ActivityInstanceId
                : null;
            var eventType = batch.Items.Count == 1 ? first.Kind.ToString() : "Batch";

            try
            {
                var payload = Sail.JsonSerializer.Serialize(batch);
                var row = new HookOutboxEntity
                {
                    Kind = HookOutboxKinds.Notify,
                    HandlerName = notifier.Name,
                    EventType = eventType,
                    ProcessId = batch.ProcessId,
                    ProcessCode = batch.ProcessCode,
                    ProcessInstanceId = batch.ProcessInstanceId,
                    ActivityInstanceId = activityInstanceId,
                    TaskId = taskId,
                    PayloadJson = payload,
                };

                if (kit != null)
                    om.InsertPending(kit, row);
                else
                {
                    using var own = Sail.UseRunSQL();
                    om.InsertPending(own, row);
                }

                Sail.CapabilityMetrics?.IncrementOutboxEnqueue();
                log?.Message(
                    SailLogCategories.Notifier,
                    "入队 名称={0} 种类={1} 条数={2} 待办={3}",
                    CapabilityPluginNames.Display(notifier.Name, notifier.Title),
                    eventType,
                    batch.Items.Count,
                    taskId ?? "-");
            }
            catch (Exception ex)
            {
                log?.Error(
                    SailLogCategories.Notifier,
                    ex,
                    "入队失败 名称={0} 种类={1} 条数={2}",
                    CapabilityPluginNames.Display(notifier.Name, notifier.Title),
                    eventType,
                    batch.Items.Count);
                throw;
            }
        }

        /// <summary>批档：事务内暂存；无 Scope（裸 kit）则不入池。</summary>
        void StageBatchTaskNotifiers(TaskNotifyContext ctx)
        {
            var scope = NotifyBatchStageScope.Current;
            if (scope == null)
            {
                Sail.Log?.Warning(
                    SailLogCategories.Notifier,
                    "批档暂存跳过（无 CommitOnSuccess Scope）种类={0} 待办={1}",
                    ctx.Kind,
                    ctx.TaskId ?? "-");
                return;
            }

            foreach (var notifier in Registry.BatchNotifiers)
            {
                if (!MatchesBatchNotifier(notifier, ctx))
                    continue;

                scope.Stage(notifier.Name, ctx);
                Sail.Log?.Debug(
                    SailLogCategories.Notifier,
                    "批档暂存 名称={0} 种类={1} 待办={2}",
                    CapabilityPluginNames.Display(notifier.Name, notifier.Title),
                    ctx.Kind,
                    ctx.TaskId ?? "-");
            }
        }

        /// <summary>待办创建/完成：Sync/Async Hook + Notifier Outbox。</summary>
        public void FireTaskLifecycle(
            SQLBuilder kit,
            TaskEntity task,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            TaskNotifyKind kind)
        {
            if (task == null)
                return;

            var eventType = kind switch
            {
                TaskNotifyKind.Created => EventFireTypeEnum.OnTaskCreated,
                TaskNotifyKind.Reopened => EventFireTypeEnum.OnTaskReopened,
                TaskNotifyKind.Urged => EventFireTypeEnum.OnTaskUrged,
                TaskNotifyKind.Cancelled => EventFireTypeEnum.OnTaskCancelled,
                TaskNotifyKind.Entrusted => EventFireTypeEnum.OnTaskEntrusted,
                _ => EventFireTypeEnum.OnTaskCompleted
            };
            var operation = ResolveTaskHookOperation(kind, context);

            var version = ResolveNotifyVersion(kit, task.ProcessInstanceId);
            var hookCtx = BuildHookContextFromTask(task, activityInstance, eventType, operation, version);
            FlowHookContextFill.FillVerbScene(context, hookCtx);
            FlowHookContextFill.FillActivityIfMissing(Sail, kit, hookCtx);
            RunSyncHooks(kit, hookCtx, eventType);
            EnqueueAsyncHooks(kit, hookCtx, eventType);

            var notifyCtx = BuildNotifyContext(kit, task, activityInstance, kind, version, context);
            EnqueueTaskNotifiers(kit, notifyCtx);
        }

        /// <summary>抄送创建：可选 FlowHook（OnCopytoCreated）+ 独立 CopytoNotifier Outbox。</summary>
        public void FireCopytoLifecycle(SQLBuilder kit, CopytoNotifyContext ctx)
        {
            if (ctx == null)
                return;

            EnsureProcessCode(kit, ctx);

            var eventType = ctx.Kind == CopytoNotifyKind.Created
                ? EventFireTypeEnum.OnCopytoCreated
                : EventFireTypeEnum.OnCopytoCreated;

            var hookCtx = new FlowHookContext
            {
                BizChannel = ctx.BizChannel,
                BizType = ctx.BizType,
                BizPK = ctx.BizPK,
                ProcessId = ctx.ProcessId,
                ProcessCode = ctx.ProcessCode,
                Version = ctx.Version,
                ProcessInstanceId = ctx.ProcessInstanceId,
                TaskId = ctx.TaskId,
                SignId = ctx.UserId,
                SignName = ctx.UserName,
                EventType = eventType,
                Operation = FlowOperation.Copyto,
                Kit = kit
            };
            RunSyncHooks(kit, hookCtx, eventType);
            EnqueueAsyncHooks(kit, hookCtx, eventType);
            EnqueueCopytoNotifiers(kit, ctx);
        }

        /// <summary>抄送 Notifier 默认 AsyncOutbox（Kind=<see cref="HookOutboxKinds.CopytoNotify"/>）。</summary>
        public void EnqueueCopytoNotifiers(SQLBuilder kit, CopytoNotifyContext ctx)
        {
            if (ctx == null || Registry.CopytoNotifiers.Count == 0)
                return;

            EnsureProcessCode(kit, ctx);

            var om = Sail.ManagerFactory.HookOutbox;
            var log = Sail.Log;
            foreach (var notifier in Registry.CopytoNotifiers)
            {
                if (!MatchesCopytoNotifier(notifier, ctx))
                    continue;

                var payload = Sail.JsonSerializer.Serialize(ctx);
                var row = new HookOutboxEntity
                {
                    Kind = HookOutboxKinds.CopytoNotify,
                    HandlerName = notifier.Name,
                    EventType = ctx.Kind.ToString(),
                    ProcessId = ctx.ProcessId,
                    ProcessCode = ctx.ProcessCode,
                    ProcessInstanceId = ctx.ProcessInstanceId,
                    TaskId = ctx.TaskId,
                    PayloadJson = payload,
                };

                if (kit != null)
                    om.InsertPending(kit, row);
                else
                {
                    using var own = Sail.UseRunSQL();
                    om.InsertPending(own, row);
                }

                Sail.CapabilityMetrics?.IncrementOutboxEnqueue();
                log?.Message(
                    SailLogCategories.Notifier,
                    "入队 名称={0} 种类=抄送/{1} 流程实例={2}",
                    CapabilityPluginNames.Display(notifier.Name, notifier.Title),
                    ctx.Kind,
                    ctx.ProcessInstanceId ?? "-");
            }
        }

        /// <summary>认领并消费 Pending Outbox（Worker / 测试 drain）。</summary>
        public int DispatchPendingOutbox(
            SQLBuilder kit,
            int limit = 50,
            int maxAttempts = HookOutboxOptions.DefaultMaxAttempts,
            CancellationToken cancellationToken = default)
        {
            var om = Sail.ManagerFactory.HookOutbox;
            var claimed = om.TryClaimPending(kit, limit, maxAttempts);
            return DispatchClaimedOutbox(claimed, maxAttempts, cancellationToken);
        }

        /// <summary>处理已认领行（每条独立短事务）。</summary>
        public int DispatchClaimedOutbox(
            IList<HookOutboxEntity> rows,
            int maxAttempts = HookOutboxOptions.DefaultMaxAttempts,
            CancellationToken cancellationToken = default) =>
            DispatchClaimedOutboxAsync(rows, maxAttempts, cancellationToken).GetAwaiter().GetResult();

        /// <summary>
        /// DispatchClaimedOutboxAsync。
        /// </summary>
        public async Task<int> DispatchClaimedOutboxAsync(
            IList<HookOutboxEntity> rows,
            int maxAttempts = HookOutboxOptions.DefaultMaxAttempts,
            CancellationToken cancellationToken = default)
        {
            if (rows == null || rows.Count == 0)
                return 0;

            var om = Sail.ManagerFactory.HookOutbox;
            var processed = 0;
            // 配置了 InProcessThrottle 的 Notify：并行入车道，由 MaxDegree 限并发；其余仍串行
            List<Task<bool>> throttledNotifyTasks = null;

            foreach (var row in rows)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                if (row.Kind == HookOutboxKinds.Notify && NotifierHasInProcessThrottle(row.HandlerName))
                {
                    throttledNotifyTasks ??= new List<Task<bool>>();
                    throttledNotifyTasks.Add(ProcessOneOutboxRowAsync(om, row, maxAttempts, cancellationToken));
                    continue;
                }

                if (await ProcessOneOutboxRowAsync(om, row, maxAttempts, cancellationToken).ConfigureAwait(false))
                    processed++;
            }

            if (throttledNotifyTasks is { Count: > 0 })
            {
                var results = await Task.WhenAll(throttledNotifyTasks).ConfigureAwait(false);
                foreach (var ok in results)
                {
                    if (ok)
                        processed++;
                }
            }

            return processed;
        }

        private async Task<bool> ProcessOneOutboxRowAsync(
            IHookOutboxManager om,
            HookOutboxEntity row,
            int maxAttempts,
            CancellationToken cancellationToken)
        {
            try
            {
                await DispatchOutboxRowAsync(row, cancellationToken).ConfigureAwait(false);

                var marked = false;
                using (var kit = Sail.UseRunSQL())
                {
                    kit.beginTransaction();
                    marked = om.MarkSucceeded(kit, row);
                    kit.commit();
                }

                if (!marked)
                    return false;

                Sail.CapabilityMetrics?.IncrementOutboxSucceeded();
                return true;
            }
            catch (Exception ex)
            {
                using (var kit = Sail.UseRunSQL())
                {
                    kit.beginTransaction();
                    om.MarkFailed(kit, row, ex.Message, maxAttempts);
                    kit.commit();
                }

                Sail.CapabilityMetrics?.IncrementOutboxFailed();
                if (row.Status == HookOutboxStatus.Dead)
                {
                    Sail.CapabilityMetrics?.IncrementOutboxDead();
                    Sail.Log?.Error(
                        SailLogCategories.Outbox,
                        ex,
                        "死信 编号={0} 种类={1} 处理器={2}",
                        row.HookOutboxId ?? "-",
                        row.Kind,
                        row.HandlerName ?? "-");
                }
                else
                {
                    Sail.Log?.Warning(
                        SailLogCategories.Outbox,
                        "失败 编号={0} 种类={1} 处理器={2} 次数={3}: {4}",
                        row.HookOutboxId ?? "-",
                        row.Kind,
                        row.HandlerName ?? "-",
                        row.Attempt,
                        ex.Message);
                }

                return false;
            }
        }

        private bool NotifierHasInProcessThrottle(string handlerName)
        {
            if (string.IsNullOrEmpty(handlerName))
                return false;

            var tasks = Registry.TasksNotifiers.FirstOrDefault(n =>
                string.Equals(n.Name, handlerName, StringComparison.OrdinalIgnoreCase));
            if (tasks?.InProcessThrottle != null)
                return true;

            var notifier = Registry.Notifiers.FirstOrDefault(n =>
                string.Equals(n.Name, handlerName, StringComparison.OrdinalIgnoreCase));
            return notifier?.InProcessThrottle != null;
        }

        private async Task DispatchOutboxRowAsync(HookOutboxEntity row, CancellationToken cancellationToken)
        {
            if (row.Kind == HookOutboxKinds.Hook)
                DispatchHookOutboxRow(row);
            else if (row.Kind == HookOutboxKinds.Notify)
                await DispatchNotifyOutboxRow(row, cancellationToken).ConfigureAwait(false);
            else if (row.Kind == HookOutboxKinds.CopytoNotify)
                await DispatchCopytoNotifyOutboxRow(row, cancellationToken).ConfigureAwait(false);
            else
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException($"Unknown outbox kind '{row.Kind}'."),
                    "Unknown outbox kind={0} id={1}",
                    row.Kind,
                    row.HookOutboxId);
        }

        /// <summary>已注册 Notifier 同步调用（失败隔离）。</summary>
        public async Task DispatchNotifiersAsync(TaskNotifyContext ctx, CancellationToken cancellationToken = default)
        {
            if (ctx == null)
                return;

            EnsureProcessCode(null, ctx);

            foreach (var notifier in Registry.Notifiers)
            {
                if (!MatchesNotifier(notifier, ctx))
                    continue;

                try
                {
                    await notifier.Handler.NotifyAsync(ctx, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // Notifier 失败隔离：不阻断其它通道
                    Sail.Log?.Warning(
                        SailLogCategories.Notifier,
                        "隔离失败 名称={0} 种类={1}: {2}",
                        CapabilityPluginNames.Display(notifier.Name, notifier.Title),
                        ctx.Kind,
                        ex.Message);
                }
            }
        }

        /// <summary>
        /// BuildHookContextFromRuntime。
        /// </summary>
        public FlowHookContext BuildHookContextFromRuntime(
            FlowCommandContext context,
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId,
            EventFireTypeEnum eventType,
            FlowOperation operation)
        {
            return new FlowHookContext
            {
                BizChannel = context?.BizChannel,
                BizType = context?.BizType,
                BizPK = context?.BizPK,
                ProcessId = context?.ProcessId ?? activityInstance?.ProcessId,
                Version = context?.Version,
                ProcessInstanceId = processInstanceId,
                ActivityId = activityInstance?.ActivityId,
                ActivityCode = activityInstance?.ActivityCode,
                ActivityInstanceId = activityInstance?.ActivityInstanceId,
                TaskId = taskId,
                EventType = eventType,
                Operation = operation,
            };
        }

        static FlowOperation ResolveTaskHookOperation(TaskNotifyKind kind, FlowCommandContext context)
        {
            if (kind == TaskNotifyKind.Urged)
                return FlowOperation.Urge;
            if (context?.CommandOperation is FlowOperation op)
                return op;
            if (kind == TaskNotifyKind.Entrusted)
                return FlowOperation.Transfer;
            return FlowOperation.Run;
        }

        private void DispatchHookOutboxRow(HookOutboxEntity row)
        {
            var hook = Registry.Hooks.FirstOrDefault(h =>
                string.Equals(h.Name, row.HandlerName, StringComparison.OrdinalIgnoreCase));
            if (hook?.Handler == null)
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException($"Hook handler '{row.HandlerName}' not registered."),
                    "Hook handler not registered name={0} outboxId={1}",
                    row.HandlerName,
                    row.HookOutboxId);

            var ctx = Sail.JsonSerializer.Deserialize<FlowHookContext>(row.PayloadJson);
            if (ctx == null)
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException("Hook outbox payload is empty."),
                    "Hook outbox payload empty name={0} outboxId={1}",
                    row.HandlerName,
                    row.HookOutboxId);

            // 回放载荷是入队快照：Kit 恒空。SignId / Operation 保留，不作当前授权。
            FlowHookOutboxPayload.SanitizeReplay(ctx);

            Sail.Log?.Debug(
                SailLogCategories.Outbox,
                "分发 种类=钩子 名称={0} 流程实例={1}",
                CapabilityPluginNames.Display(hook.Name, hook.Title),
                ctx.ProcessInstanceId ?? "-");
            hook.Handler.Handle(ctx);
        }

        private async Task DispatchCopytoNotifyOutboxRow(HookOutboxEntity row, CancellationToken cancellationToken)
        {
            var notifier = Registry.CopytoNotifiers.FirstOrDefault(n =>
                string.Equals(n.Name, row.HandlerName, StringComparison.OrdinalIgnoreCase));
            if (notifier?.Handler == null)
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException($"CopytoNotifier '{row.HandlerName}' not registered."),
                    "CopytoNotifier not registered name={0} outboxId={1}",
                    row.HandlerName,
                    row.HookOutboxId);

            var ctx = Sail.JsonSerializer.Deserialize<CopytoNotifyContext>(row.PayloadJson);
            if (ctx == null)
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException("CopytoNotify outbox payload is empty."),
                    "CopytoNotify payload empty name={0} outboxId={1}",
                    row.HandlerName,
                    row.HookOutboxId);

            Sail.Log?.Debug(
                SailLogCategories.Notifier,
                "分发 名称={0} 种类=抄送/{1}",
                CapabilityPluginNames.Display(notifier.Name, notifier.Title),
                ctx.Kind);
            await notifier.Handler.NotifyAsync(ctx, cancellationToken).ConfigureAwait(false);
            Sail.CapabilityMetrics?.IncrementNotifierDispatch();
        }

        private async Task DispatchNotifyOutboxRow(HookOutboxEntity row, CancellationToken cancellationToken)
        {
            var tasksNotifier = Registry.TasksNotifiers.FirstOrDefault(n =>
                string.Equals(n.Name, row.HandlerName, StringComparison.OrdinalIgnoreCase));
            if (tasksNotifier?.Handler == null)
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException($"Notifier '{row.HandlerName}' not registered."),
                    "Notifier not registered name={0} outboxId={1}",
                    row.HandlerName,
                    row.HookOutboxId);

            var batch = ReadNotifyPayload(row);
            if (batch?.Items == null || batch.Items.Count == 0)
                throw SailFailLog.Throw(
                    Sail,
                    SailLogCategories.Outbox,
                    new InvalidOperationException("Notify outbox payload is empty."),
                    "Notify payload empty name={0} outboxId={1}",
                    row.HandlerName,
                    row.HookOutboxId);

            Sail.Log?.Debug(
                SailLogCategories.Notifier,
                "分发 名称={0} 种类={1} 条数={2} 待办={3}",
                CapabilityPluginNames.Display(tasksNotifier.Name, tasksNotifier.Title),
                row.EventType ?? "-",
                batch.Items.Count,
                row.TaskId ?? "-");

            if (tasksNotifier.SingleHandler != null)
            {
                foreach (var item in batch.Items)
                {
                    if (item == null)
                        continue;
                    await DispatchSingleNotifierAsync(
                            tasksNotifier.Name,
                            tasksNotifier.SingleHandler,
                            tasksNotifier.InProcessThrottle,
                            item,
                            cancellationToken)
                        .ConfigureAwait(false);
                }
            }
            else if (tasksNotifier.InProcessThrottle != null)
            {
                await Sail.NotifierThrottleHub
                    .RunAsync(
                        tasksNotifier.Name,
                        tasksNotifier.InProcessThrottle,
                        ct => tasksNotifier.Handler.NotifyAsync(batch, ct),
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                await tasksNotifier.Handler.NotifyAsync(batch, cancellationToken).ConfigureAwait(false);
            }

            Sail.CapabilityMetrics?.IncrementNotifierDispatch();
        }

        async Task DispatchSingleNotifierAsync(
            string name,
            ITaskNotifier handler,
            NotifyThrottleOptions throttle,
            TaskNotifyContext ctx,
            CancellationToken cancellationToken)
        {
            if (throttle != null)
            {
                await Sail.NotifierThrottleHub
                    .RunAsync(
                        name,
                        throttle,
                        ct => handler.NotifyAsync(ctx, ct),
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                await handler.NotifyAsync(ctx, cancellationToken).ConfigureAwait(false);
            }
        }

        TasksNotifyContext ReadNotifyPayload(HookOutboxEntity row)
        {
            var json = row?.PayloadJson;
            if (string.IsNullOrWhiteSpace(json))
                return null;

            var batch = Sail.JsonSerializer.Deserialize<TasksNotifyContext>(json);
            if (batch?.Items != null && batch.Items.Count > 0)
                return batch;

            var single = Sail.JsonSerializer.Deserialize<TaskNotifyContext>(json);
            if (single == null)
                return null;
            return TasksNotifyContext.FromSingle(single);
        }

        private string ResolveNotifyVersion(SQLBuilder kit, string processInstanceId)
        {
            if (string.IsNullOrWhiteSpace(processInstanceId))
                return null;
            try
            {
                var pi = kit != null
                    ? Sail.ProcessInstances.GetById(kit, processInstanceId.Trim())
                    : Sail.ProcessInstances.GetById(processInstanceId.Trim());
                return string.IsNullOrWhiteSpace(pi?.Version) ? null : pi.Version.Trim();
            }
            catch
            {
                return null;
            }
        }

        private static FlowHookContext BuildHookContextFromTask(
            TaskEntity task,
            ActivityInstanceEntity activityInstance,
            EventFireTypeEnum eventType,
            FlowOperation operation,
            string version = null) =>
            new()
            {
                BizChannel = task.BizChannel,
                BizPK = task.BizPK,
                ProcessId = task.ProcessId,
                Version = version,
                ProcessInstanceId = task.ProcessInstanceId,
                ActivityId = task.ActivityId,
                ActivityCode = activityInstance?.ActivityCode,
                ActivityInstanceId = task.ActivityInstanceId,
                TaskId = task.TaskId,
                SignId = task.SignId,
                SignName = task.SignName,
                EventType = eventType,
                Operation = operation,
            };

        TaskNotifyContext BuildNotifyContext(
            SQLBuilder kit,
            TaskEntity task,
            ActivityInstanceEntity activityInstance,
            TaskNotifyKind kind,
            string version,
            FlowCommandContext context)
        {
            var ctx = new TaskNotifyContext
            {
                BizChannel = task.BizChannel,
                BizType = context?.BizType,
                BizPK = task.BizPK,
                ProcessId = task.ProcessId,
                Version = version,
                ProcessInstanceId = task.ProcessInstanceId,
                ActivityId = task.ActivityId,
                ActivityCode = activityInstance?.ActivityCode,
                ActivityInstanceId = task.ActivityInstanceId,
                TaskId = task.TaskId,
                SignId = task.SignId,
                SignName = task.SignName,
                Kind = kind,
            };
            FillNotifyParties(kit, ctx, task, context, kind);
            return ctx;
        }

        void FillNotifyParties(
            SQLBuilder kit,
            TaskNotifyContext ctx,
            TaskEntity task,
            FlowCommandContext context,
            TaskNotifyKind kind)
        {
            if (ctx == null)
                return;
            ctx.OperatorId = context?.UserId;
            ctx.OperatorName = context?.UserName;
            ctx.SourceOperation = context?.CommandOperation
                ?? (kind == TaskNotifyKind.Urged ? FlowOperation.Urge
                    : kind == TaskNotifyKind.Entrusted ? FlowOperation.Transfer
                    : FlowOperation.Run);
            FillNotifyCounterpart(kit, ctx, task, context, kind);
        }

        void FillNotifyCounterpart(
            SQLBuilder kit,
            TaskNotifyContext ctx,
            TaskEntity task,
            FlowCommandContext context,
            TaskNotifyKind kind)
        {
            if (ctx == null)
                return;

            var op = ctx.SourceOperation;
            if (kind == TaskNotifyKind.Entrusted
                && op is FlowOperation.Transfer or FlowOperation.Delegate)
            {
                if (TryUniqueTarget(context, out var targetId, out var targetName))
                    SetCounterpart(ctx, targetId, targetName);
                return;
            }

            if (kind == TaskNotifyKind.Created
                && op is FlowOperation.Transfer or FlowOperation.Delegate)
            {
                SetCounterpart(ctx, context?.UserId, context?.UserName);
                return;
            }

            if (kind == TaskNotifyKind.Created && op == FlowOperation.Consult)
            {
                SetCounterpart(ctx, context?.UserId, context?.UserName);
                return;
            }

            if (op == FlowOperation.ChangeAssignee
                && kind is TaskNotifyKind.Created or TaskNotifyKind.Cancelled)
            {
                FillChangeAssigneeCounterpart(kit, ctx, task, context, kind);
                return;
            }

            if (kind == TaskNotifyKind.Reopened)
                SetCounterpart(ctx, context?.UserId, context?.UserName);
        }

        void FillChangeAssigneeCounterpart(
            SQLBuilder kit,
            TaskNotifyContext ctx,
            TaskEntity task,
            FlowCommandContext context,
            TaskNotifyKind kind)
        {
            if (kit == null || task == null || string.IsNullOrWhiteSpace(task.ActivityInstanceId)
                || string.IsNullOrWhiteSpace(task.ProcessInstanceId))
                return;

            var desired = DistinctTargets(context);
            if (desired.Count == 0)
                return;

            try
            {
                var tasks = Sail.ManagerFactory.Tasks;
                if (kind == TaskNotifyKind.Cancelled)
                {
                    var open = tasks.GetOpenApproverTasks(kit, task.ProcessInstanceId, task.ActivityInstanceId)
                        ?? new List<TaskEntity>();
                    var openIds = new HashSet<string>(
                        open.Where(t => t != null && !string.IsNullOrWhiteSpace(t.SignId)).Select(t => t.SignId),
                        StringComparer.OrdinalIgnoreCase);
                    var newcomers = desired.Where(kv => !openIds.Contains(kv.Key)).ToList();
                    if (newcomers.Count == 1)
                        SetCounterpart(ctx, newcomers[0].Key, newcomers[0].Value);
                    return;
                }

                var batch = context?.ChangeAssigneeRemovedThisRound;
                if (batch == null || batch.Count == 0)
                    return;
                var removed = batch
                    .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && !desired.ContainsKey(kv.Key))
                    .ToList();
                if (removed.Count == 1)
                    SetCounterpart(ctx, removed[0].Key, removed[0].Value);
            }
            catch
            {
                // 对方填不上留空
            }
        }

        static bool TryUniqueTarget(FlowCommandContext context, out string userId, out string userName)
        {
            userId = null;
            userName = null;
            var desired = DistinctTargets(context);
            if (desired.Count != 1)
                return false;
            var only = desired.First();
            userId = only.Key;
            userName = only.Value;
            return true;
        }

        static Dictionary<string, string> DistinctTargets(FlowCommandContext context)
        {
            var desired = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var next = context?.NextActivityPerformers;
            if (next == null)
                return desired;
            foreach (var kv in next)
            {
                if (kv.Value == null)
                    continue;
                foreach (var p in kv.Value)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.UserId) || desired.ContainsKey(p.UserId))
                        continue;
                    desired[p.UserId] = p.UserName;
                }
            }
            return desired;
        }

        static void SetCounterpart(TaskNotifyContext ctx, string userId, string userName)
        {
            if (ctx == null || string.IsNullOrWhiteSpace(userId))
                return;
            ctx.CounterpartId = userId;
            ctx.CounterpartName = userName;
        }

        private void EnsureProcessCode(SQLBuilder kit, FlowHookContext ctx) =>
            EnsureDefinitionFacets(kit, ctx);

        private void EnsureProcessCode(SQLBuilder kit, TaskNotifyContext ctx) =>
            EnsureDefinitionFacets(kit, ctx);

        private void EnsureProcessCode(SQLBuilder kit, CopytoNotifyContext ctx) =>
            EnsureDefinitionFacets(kit, ctx);

        void EnsureDefinitionFacets(SQLBuilder kit, FlowHookContext ctx)
        {
            if (ctx == null || string.IsNullOrEmpty(ctx.ProcessId))
                return;
            // null=未 Ensure；""=已解析但定义无值
            if (ctx.AppType != null && ctx.GroupCode != null && !string.IsNullOrEmpty(ctx.ProcessCode))
                return;

            var facet = ResolveDefinitionFacet(kit, ctx.ProcessId, ctx.Version);
            if (string.IsNullOrEmpty(ctx.ProcessCode))
                ctx.ProcessCode = facet.ProcessCode;
            if (ctx.AppType == null)
                ctx.AppType = facet.AppType ?? string.Empty;
            if (ctx.GroupCode == null)
                ctx.GroupCode = facet.GroupCode ?? string.Empty;
        }

        void EnsureDefinitionFacets(SQLBuilder kit, TaskNotifyContext ctx)
        {
            if (ctx == null || string.IsNullOrEmpty(ctx.ProcessId))
                return;
            if (ctx.AppType != null && ctx.GroupCode != null && !string.IsNullOrEmpty(ctx.ProcessCode))
                return;

            var facet = ResolveDefinitionFacet(kit, ctx.ProcessId, ctx.Version);
            if (string.IsNullOrEmpty(ctx.ProcessCode))
                ctx.ProcessCode = facet.ProcessCode;
            if (ctx.AppType == null)
                ctx.AppType = facet.AppType ?? string.Empty;
            if (ctx.GroupCode == null)
                ctx.GroupCode = facet.GroupCode ?? string.Empty;
        }

        void EnsureDefinitionFacets(SQLBuilder kit, CopytoNotifyContext ctx)
        {
            if (ctx == null || string.IsNullOrEmpty(ctx.ProcessId))
                return;
            if (ctx.AppType != null && ctx.GroupCode != null && !string.IsNullOrEmpty(ctx.ProcessCode))
                return;

            var facet = ResolveDefinitionFacet(kit, ctx.ProcessId, ctx.Version);
            if (string.IsNullOrEmpty(ctx.ProcessCode))
                ctx.ProcessCode = facet.ProcessCode;
            if (ctx.AppType == null)
                ctx.AppType = facet.AppType ?? string.Empty;
            if (ctx.GroupCode == null)
                ctx.GroupCode = facet.GroupCode ?? string.Empty;
        }

        private static bool MatchesGate(GateRegistration gate, FlowHookContext ctx) =>
            FlowCapabilityMatch.MatchesProcess(
                gate.Match, gate.ProcessCodes, gate.ProcessIds, ctx.ProcessCode, ctx.ProcessId,
                FlowCapabilityMatch.HasBizOrDefinitionFilter(gate.BizChannels, gate.BizTypes, gate.GroupCodes, gate.AppTypes))
            && FlowCapabilityMatch.MatchesActivity(gate.ActivityCodes, ctx.ActivityCode)
            && FlowCapabilityMatch.MatchesOptionalList(gate.BizChannels, ctx.BizChannel)
            && FlowCapabilityMatch.MatchesOptionalList(gate.BizTypes, ctx.BizType)
            && FlowCapabilityMatch.MatchesOptionalList(gate.GroupCodes, ctx.GroupCode)
            && FlowCapabilityMatch.MatchesOptionalList(gate.AppTypes, ctx.AppType);

        private static bool MatchesHook(HookRegistration hook, FlowHookContext ctx, EventFireTypeEnum eventType)
        {
            if (hook.Events == null || hook.Events.Length == 0 || !hook.Events.Contains(eventType))
                return false;
            return FlowCapabilityMatch.MatchesProcess(
                       hook.Match, hook.ProcessCodes, hook.ProcessIds, ctx.ProcessCode, ctx.ProcessId,
                       FlowCapabilityMatch.HasBizOrDefinitionFilter(hook.BizChannels, hook.BizTypes, hook.GroupCodes, hook.AppTypes))
                   && FlowCapabilityMatch.MatchesActivity(hook.ActivityCodes, ctx.ActivityCode)
                   && FlowCapabilityMatch.MatchesOptionalList(hook.BizChannels, ctx.BizChannel)
                   && FlowCapabilityMatch.MatchesOptionalList(hook.BizTypes, ctx.BizType)
                   && FlowCapabilityMatch.MatchesOptionalList(hook.GroupCodes, ctx.GroupCode)
                   && FlowCapabilityMatch.MatchesOptionalList(hook.AppTypes, ctx.AppType);
        }

        private static bool MatchesNotifier(NotifierRegistration notifier, TaskNotifyContext ctx)
        {
            if (notifier.TaskKinds == null || notifier.TaskKinds.Length == 0 || !notifier.TaskKinds.Contains(ctx.Kind))
                return false;
            return FlowCapabilityMatch.MatchesProcess(
                       notifier.Match, notifier.ProcessCodes, notifier.ProcessIds, ctx.ProcessCode, ctx.ProcessId,
                       FlowCapabilityMatch.HasBizOrDefinitionFilter(
                           notifier.BizChannels, notifier.BizTypes, notifier.GroupCodes, notifier.AppTypes))
                   && FlowCapabilityMatch.MatchesActivity(notifier.ActivityCodes, ctx.ActivityCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizChannels, ctx.BizChannel)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizTypes, ctx.BizType)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.GroupCodes, ctx.GroupCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.AppTypes, ctx.AppType);
        }

        private static bool MatchesTasksNotifier(TasksNotifierRegistration notifier, TaskNotifyContext ctx)
        {
            if (notifier.TaskKinds == null || notifier.TaskKinds.Length == 0 || !notifier.TaskKinds.Contains(ctx.Kind))
                return false;
            return FlowCapabilityMatch.MatchesProcess(
                       notifier.Match, notifier.ProcessCodes, notifier.ProcessIds, ctx.ProcessCode, ctx.ProcessId,
                       FlowCapabilityMatch.HasBizOrDefinitionFilter(
                           notifier.BizChannels, notifier.BizTypes, notifier.GroupCodes, notifier.AppTypes))
                   && FlowCapabilityMatch.MatchesActivity(notifier.ActivityCodes, ctx.ActivityCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizChannels, ctx.BizChannel)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizTypes, ctx.BizType)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.GroupCodes, ctx.GroupCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.AppTypes, ctx.AppType);
        }

        private static bool MatchesBatchNotifier(BatchNotifierRegistration notifier, TaskNotifyContext ctx)
        {
            if (notifier.TaskKinds == null || notifier.TaskKinds.Length == 0 || !notifier.TaskKinds.Contains(ctx.Kind))
                return false;
            return FlowCapabilityMatch.MatchesProcess(
                       notifier.Match, notifier.ProcessCodes, notifier.ProcessIds, ctx.ProcessCode, ctx.ProcessId,
                       FlowCapabilityMatch.HasBizOrDefinitionFilter(
                           notifier.BizChannels, notifier.BizTypes, notifier.GroupCodes, notifier.AppTypes))
                   && FlowCapabilityMatch.MatchesActivity(notifier.ActivityCodes, ctx.ActivityCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizChannels, ctx.BizChannel)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizTypes, ctx.BizType)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.GroupCodes, ctx.GroupCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.AppTypes, ctx.AppType);
        }

        private static bool MatchesCopytoNotifier(CopytoNotifierRegistration notifier, CopytoNotifyContext ctx)
        {
            if (notifier.CopytoKinds == null || notifier.CopytoKinds.Length == 0
                || !notifier.CopytoKinds.Contains(ctx.Kind))
                return false;
            return FlowCapabilityMatch.MatchesProcess(
                       notifier.Match, notifier.ProcessCodes, notifier.ProcessIds, ctx.ProcessCode, ctx.ProcessId,
                       FlowCapabilityMatch.HasBizOrDefinitionFilter(
                           notifier.BizChannels, notifier.BizTypes, notifier.GroupCodes, notifier.AppTypes))
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizChannels, ctx.BizChannel)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.BizTypes, ctx.BizType)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.GroupCodes, ctx.GroupCode)
                   && FlowCapabilityMatch.MatchesOptionalList(notifier.AppTypes, ctx.AppType);
        }
    }
}
