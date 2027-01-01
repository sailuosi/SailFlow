using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using sailflow.utils;
using sailflow.result;
using sailflow.events;
using sailflow.run;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.log;
using mooSQL.data;
using mooSQL.data.context;

using sailflow.lanes;

namespace sailflow.service
{
    /// <summary>
    /// Workflow Service - Process Execution
    /// 工作流服务 - 流程执行部分
    /// </summary>
    public partial class WorkflowService : IWorkflowService
    {
        /// <summary>办理入口缺 ProcessInstanceId 时的 ReasonCode（禁回落 biz: 锁）。</summary>
        public const string ProcessInstanceIdRequiredReason = "ProcessInstanceIdRequired";

        /// <summary>Start 入口缺 BizPK（且无 PI）时的 ReasonCode；避免 Acquire(null) 抛 ArgumentException。</summary>
        public const string BizPKRequiredReason = "BizPKRequired";

        /// <summary>kit 重载入口要求调用方已 beginTransaction。</summary>
        public const string KitNotInTransactionReason = "KitNotInTransaction";

        /// <summary>办理谓词提交前发现事务已不存在。</summary>
        public const string TransactionMissingBeforeCommitReason = "TransactionMissingBeforeCommit";

        /// <summary>
        /// 无状态：开事务执行，成功才 commit。
        /// 提交后 / 未提交失败时唤起事务生命周期钩子（BestEffort）。
        /// 提交后批档入池失败只打日志，不改办理 Success。
        /// </summary>
        /// <param name="requireProcessInstanceId">true=办理路径强制 PI 且锁键仅 pi:；false=Start 可用 biz:</param>
        private WfExecutedResult CommitOnSuccess(
            FlowCommandContext context,
            Func<SQLBuilder, WfExecutedResult> action,
            bool requireProcessInstanceId = true)
        {
            SanitizeUntrustedAdminOps(context);
            if (requireProcessInstanceId)
            {
                var missing = FailIfProcessInstanceMissing(context);
                if (missing != null)
                    return missing;
            }
            else
            {
                var missingBiz = FailIfStartBizKeyMissing(context);
                if (missingBiz != null)
                    return missingBiz;
            }

            using var batchStage = NotifyBatchStageScope.Begin();
            using var completedHooks = FlowCapabilityPipeline.BeginCompletedHookScope();
            // 锁只包住办理+提交/回滚；提交后副作用在锁外，避免钩子回调用办理 API 死锁
            IDisposable lease = null;
            SQLBuilder kit = null;
            WfExecutedResult result = null;
            var committed = false;
            try
            {
                lease = InstanceExecutionLock.Acquire(
                    ResolveInstanceLockKey(context, allowBizFallback: !requireProcessInstanceId));
                kit = Sail.UseRunSQL();
                kit.beginTransaction();
                try
                {
                    result = action(kit);
                    if (result.Status == WfExecutedStatus.Success)
                    {
                        Sail.CapabilityDispatcher.FlushStagedTaskNotifiers(kit, batchStage);
                        EnsureLiveTransactionBeforeCommit(kit, context);
                        kit.commit();
                        committed = true;
                    }
                    else
                    {
                        batchStage.Discard();
                        SafeRollback(kit);
                    }
                }
                catch (Exception ex)
                {
                    batchStage.Discard();
                    SafeRollback(kit);
                    lease.Dispose();
                    lease = null;
                    FireTxLifecycle(context, EventFireTypeEnum.OnTransactionFailed, result, ex);
                    throw;
                }
            }
            finally
            {
                try
                {
                    kit?.Dispose();
                }
                finally
                {
                    lease?.Dispose();
                }
            }

            if (committed)
            {
                AfterCommitBestEffort(batchStage, context, result);
            }
            else
            {
                FireTxLifecycle(context, EventFireTypeEnum.OnTransactionFailed, result, null);
            }

            return result;
        }

        private async Task<WfExecutedResult> CommitOnSuccessAsync(
            FlowCommandContext context,
            Func<SQLBuilder, Task<WfExecutedResult>> action,
            CancellationToken cancellationToken = default,
            bool requireProcessInstanceId = true)
        {
            SanitizeUntrustedAdminOps(context);
            if (requireProcessInstanceId)
            {
                var missing = FailIfProcessInstanceMissing(context);
                if (missing != null)
                    return missing;
            }
            else
            {
                var missingBiz = FailIfStartBizKeyMissing(context);
                if (missingBiz != null)
                    return missingBiz;
            }

            using var batchStage = NotifyBatchStageScope.Begin();
            using var completedHooks = FlowCapabilityPipeline.BeginCompletedHookScope();
            IDisposable lease = null;
            SQLBuilder kit = null;
            WfExecutedResult result = null;
            var committed = false;
            try
            {
                lease = await InstanceExecutionLock
                    .AcquireAsync(
                        ResolveInstanceLockKey(context, allowBizFallback: !requireProcessInstanceId),
                        cancellationToken)
                    .ConfigureAwait(false);
                kit = Sail.UseRunSQL();
                kit.beginTransaction();
                try
                {
                    result = await action(kit).ConfigureAwait(false);
                    if (result.Status == WfExecutedStatus.Success)
                    {
                        Sail.CapabilityDispatcher.FlushStagedTaskNotifiers(kit, batchStage);
                        EnsureLiveTransactionBeforeCommit(kit, context);
                        kit.commit();
                        committed = true;
                    }
                    else
                    {
                        batchStage.Discard();
                        SafeRollback(kit);
                    }
                }
                catch (Exception ex)
                {
                    batchStage.Discard();
                    SafeRollback(kit);
                    lease.Dispose();
                    lease = null;
                    FireTxLifecycle(context, EventFireTypeEnum.OnTransactionFailed, result, ex);
                    throw;
                }
            }
            finally
            {
                try
                {
                    kit?.Dispose();
                }
                finally
                {
                    lease?.Dispose();
                }
            }

            if (committed)
            {
                AfterCommitBestEffort(batchStage, context, result);
            }
            else
            {
                FireTxLifecycle(context, EventFireTypeEnum.OnTransactionFailed, result, null);
            }

            return result;
        }

        /// <summary>
        /// 提交前核对 kit 仍持有进行中的数据库事务。
        /// kit.InTransaction 只表示 Executor 还在；SQL 失败 RollbackAndBreak 后 Executor 可能仍在，但事务已释放。
        /// </summary>
        static void EnsureLiveTransactionBeforeCommit(SQLBuilder kit, FlowCommandContext context)
        {
            var exe = kit?.Executor;
            var session = exe?.Context?.session;
            var transState = session?.transState;
            var hasDbTransaction = session?.transaction != null;
            var live = kit != null
                && kit.InTransaction
                && exe != null
                && exe.KeepOpen
                && session != null
                && hasDbTransaction
                && transState == ExeSessionTransState.Executing;
            if (live)
                return;

            throw new InvalidOperationException(
                TransactionMissingBeforeCommitReason
                + ": 办理事务提交前诊断失败，事务不存在或已结束。"
                + " InTransaction=" + (kit?.InTransaction == true)
                + ", KeepOpen=" + (exe?.KeepOpen == true)
                + ", Context=" + (exe?.Context != null)
                + ", Session=" + (session != null)
                + ", TransState=" + (transState?.ToString() ?? "-")
                + ", HasDbTransaction=" + hasDbTransaction
                + ", PI=" + (context?.ProcessInstanceId ?? "-")
                + ", BizPK=" + (context?.BizPK ?? "-")
                + ", ProcessId=" + (context?.ProcessId ?? "-")
                + "。常见原因：流转中 SQL 失败已回滚、共享 kit 被 Dispose/commit/rollback，或事务会话被提前释放。");
        }

        static void SafeRollback(SQLBuilder kit)
        {
            try
            {
                if (kit != null && kit.InTransaction)
                    kit.rollback();
            }
            catch
            {
                // dispose 仍会尽力收尾
            }
        }

        /// <summary>
        /// 提交后旁路：批档入池与事务生命周期钩子互不影响。失败只打日志，办理结果仍为 Success。
        /// </summary>
        void AfterCommitBestEffort(
            NotifyBatchStageScope batchStage,
            FlowCommandContext context,
            WfExecutedResult result)
        {
            var staged = batchStage?.Count ?? 0;
            try
            {
                batchStage.AcceptToPool(Sail.NotifyBatchPool);
            }
            catch (Exception postEx)
            {
                Sail.Log?.Warning(
                    SailLogCategories.Transition,
                    "提交后批档入池失败（库已提交） PI={0} 暂存={1}: {2}",
                    context?.ProcessInstanceId ?? "-",
                    staged,
                    postEx.Message);
            }

            try
            {
                FireTxLifecycle(context, EventFireTypeEnum.OnTransactionCommitted, result, null);
            }
            catch (Exception postEx)
            {
                Sail.Log?.Warning(
                    SailLogCategories.Transition,
                    "提交后事务生命周期钩子失败（库已提交） PI={0}: {1}",
                    context?.ProcessInstanceId ?? "-",
                    postEx.Message);
            }
        }

        void FireTxLifecycle(
            FlowCommandContext context,
            EventFireTypeEnum eventType,
            WfExecutedResult result,
            Exception failureException)
        {
            var dispatcher = Sail.CapabilityDispatcher;
            if (dispatcher == null || Sail.Capabilities?.Hooks == null || Sail.Capabilities.Hooks.Count == 0)
                return;

            var ctx = dispatcher.BuildTxLifecycleContext(context, eventType, result, failureException);
            try
            {
                using var kit = Sail.UseRunSQL();
                FlowHookContextFill.ApplyCommandFields(Sail, kit, context, ctx, ctx.Operation);
            }
            catch
            {
                FlowHookContextFill.FillVerbScene(context, ctx);
            }
            ctx.Kit = null;
            dispatcher.RunTxLifecycleHooks(ctx, eventType);
        }

        /// <summary>
        /// 实例锁键：办理路径仅 pi:；Start 允许 biz: 回落。禁止退到流程定义 ProcessId。
        /// </summary>
        static string ResolveInstanceLockKey(FlowCommandContext context, bool allowBizFallback = false)
        {
            if (!string.IsNullOrEmpty(context?.ProcessInstanceId))
                return "pi:" + context.ProcessInstanceId;
            if (allowBizFallback && !string.IsNullOrEmpty(context?.BizPK))
                return "biz:" + context.BizPK;
            return null;
        }

        WfExecutedResult FailIfProcessInstanceMissing(FlowCommandContext context)
        {
            if (!string.IsNullOrWhiteSpace(context?.ProcessInstanceId))
                return null;
            return new WfExecutedResult
            {
                Status = WfExecutedStatus.Failed,
                ReasonCode = ProcessInstanceIdRequiredReason,
                ExceptionType = ProcessInstanceIdRequiredReason,
                Message = Sail.Messages.GetEngineMessage("workflowservice.handle.processinstanceid.required")
            };
        }

        /// <summary>
        /// Start 锁键：无 PI 时必须有 BizPK（P2-R1-1）；有 PI 则可走 pi:（少见）。
        /// </summary>
        WfExecutedResult FailIfStartBizKeyMissing(FlowCommandContext context)
        {
            if (!string.IsNullOrWhiteSpace(context?.ProcessInstanceId))
                return null;
            if (!string.IsNullOrWhiteSpace(context?.BizPK))
                return null;
            return new WfExecutedResult
            {
                Status = WfExecutedStatus.Failed,
                ReasonCode = BizPKRequiredReason,
                ExceptionType = BizPKRequiredReason,
                Message = Sail.Messages.GetEngineMessage("workflowservice.start.bizpk.required")
            };
        }

        WfExecutedResult FailIfKitNotInTransaction(SQLBuilder kit)
        {
            if (kit != null && kit.InTransaction)
                return null;
            return new WfExecutedResult
            {
                Status = WfExecutedStatus.Failed,
                ReasonCode = KitNotInTransactionReason,
                ExceptionType = KitNotInTransactionReason,
                Message = Sail.Messages.GetEngineMessage("workflowservice.kit.transaction.required")
            };
        }

        /// <summary>kit 办理入口：缺 PI / 无事务立即失败；锁键仅 pi:（同键可重入）。</summary>
        WfExecutedResult FailOrAcquireHandle(
            SQLBuilder kit,
            FlowCommandContext context,
            Func<WfExecutedResult> execute)
        {
            SanitizeUntrustedAdminOps(context);
            var missing = FailIfProcessInstanceMissing(context);
            if (missing != null)
                return missing;
            var notTx = FailIfKitNotInTransaction(kit);
            if (notTx != null)
                return notTx;
            using (InstanceExecutionLock.Acquire(ResolveInstanceLockKey(context, allowBizFallback: false)))
            using (FlowCapabilityPipeline.BeginCompletedHookScope())
                return execute();
        }

        /// <summary>
        /// P2-N22：RequireTrustedAdminOps 时剥离未 Elevate 的 AdminOps（防 HTTP 直绑伪造）。
        /// </summary>
        void SanitizeUntrustedAdminOps(FlowCommandContext context)
        {
            if (context?.AdminOps != true)
                return;
            if (Sail?.RequireTrustedAdminOps != true)
                return;
            if (context.AdminOpsTrusted)
                return;

            Sail.Log?.Warning(
                SailLogCategories.Guard,
                "AdminOps stripped: RequireTrustedAdminOps=true but AdminOpsTrusted=false. Use ElevateAdminOps / ToManageContext.");
            context.ClearAdminOps();
        }

        /// <summary>
        /// 办理动词 Async 共用：实例锁包住事务提交（见 <see cref="CommitOnSuccessAsync"/>）。
        /// </summary>
        async Task<WfExecutedResult> RunVerbAsync(
            FlowCommandContext context,
            CancellationToken cancellationToken,
            Func<SQLBuilder, FlowCommandContext, WfExecutedResult> core)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await CommitOnSuccessAsync(
                context,
                kit =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return Task.FromResult(core(kit, context));
                },
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// A1：动作骨架入口——事务 + 实例锁在 Service；Action 只吃已开 kit（无事务语义）。办理强制 PI。
        /// </summary>
        WfExecutedResult RunAction(FlowCommandContext context, Func<SQLBuilder, FlowCommandContext, WfExecutedResult> execute) =>
            CommitOnSuccess(context, kit => execute(kit, context), requireProcessInstanceId: true);

        /// <summary>Start / StartByMessage：尚无实例，允许 biz: 锁，不强制 PI。</summary>
        WfExecutedResult RunStartAction(FlowCommandContext context, Func<SQLBuilder, FlowCommandContext, WfExecutedResult> execute) =>
            CommitOnSuccess(context, kit => execute(kit, context), requireProcessInstanceId: false);

        Task<WfExecutedResult> RunActionAsync(
            FlowCommandContext context,
            CancellationToken cancellationToken,
            Func<SQLBuilder, FlowCommandContext, WfExecutedResult> execute) =>
            RunVerbAsync(context, cancellationToken, execute);

        Task<WfExecutedResult> RunStartActionAsync(
            FlowCommandContext context,
            CancellationToken cancellationToken,
            Func<SQLBuilder, FlowCommandContext, WfExecutedResult> execute) =>
            CommitOnSuccessAsync(
                context,
                kit =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return Task.FromResult(execute(kit, context));
                },
                cancellationToken,
                requireProcessInstanceId: false);

        #region Process Startup
        /// <summary>在已有事务 kit 上启动（带锁）。Transition 族 <see cref="StartLane"/>。Start 允许 biz:。</summary>
        public WfExecutedResult Start(SQLBuilder kit, FlowCommandContext context)
        {
            var missingBiz = FailIfStartBizKeyMissing(context);
            if (missingBiz != null)
                return missingBiz;
            var notTx = FailIfKitNotInTransaction(kit);
            if (notTx != null)
                return notTx;
            using (InstanceExecutionLock.Acquire(ResolveInstanceLockKey(context, allowBizFallback: true)))
            using (FlowCapabilityPipeline.BeginCompletedHookScope())
                return new StartLane(Sail, kit, context).Execute();
        }

        /// <summary>Start process — Transition 族 <see cref="StartLane"/>。</summary>
        public WfExecutedResult StartProcess(FlowCommandContext context)
            => RunStartAction(context, (kit, r) => new StartLane(Sail, kit, r).Execute());

        /// <summary>
        /// StartProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> StartProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunStartActionAsync(context, cancellationToken, (kit, r) => new StartLane(Sail, kit, r).Execute());

        #endregion

        #region Process Startup by Message
        /// <summary>
        /// Start by Message
        /// 消息启动流程
        /// </summary>

        public WfExecutedResult StartByMessage(SQLBuilder kit, FlowCommandContext context)
        {
            BindMessageStartup(context);
            return Start(kit, context);
        }

        /// <summary>消息启动：解析定义后走同一 <see cref="StartLane"/>。</summary>
        public WfExecutedResult StartProcessByMessage(FlowCommandContext context)
            => RunStartAction(context, (kit, r) =>
            {
                BindMessageStartup(r);
                return new StartLane(Sail, kit, r).Execute();
            });

        /// <summary>
        /// StartProcessByMessageAsync。
        /// </summary>
        public Task<WfExecutedResult> StartProcessByMessageAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunStartActionAsync(context, cancellationToken, (kit, r) =>
            {
                BindMessageStartup(r);
                return new StartLane(Sail, kit, r).Execute();
            });

        void BindMessageStartup(FlowCommandContext context)
        {
            var entity = Sail.ManagerFactory.Processes.GetByMessage(context.MessageTopic);
            context.ProcessId = entity.ProcessId;
            context.ProcessCode = entity.ProcessCode;
            context.Version = entity.Version;
            context.UserId = WfDefine.SYSTEM_INTERNAL_USER_ID;
            context.UserName = WfDefine.SYSTEM_INTERNAL_USER_NAME;
        }

        #endregion

        #region Process Run
        /// <summary>
        /// Running process
        /// Coding example:
        /// var wfResult = sail.CreateRunBuilder(...).UseBiz(...).UseProcess(...).Run();
        /// 或 workflow.RunProcess(context);
        /// </summary>

        public WfExecutedResult Run(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new RunLane(Sail, kit, context).Execute());

        /// <summary>Process Run — Transition 族 <see cref="RunLane"/>。</summary>
        public WfExecutedResult RunProcessApp(FlowCommandContext context)
            => RunAction(context, (kit, r) => new RunLane(Sail, kit, r).Execute());

        /// <summary>
        /// RunProcess。
        /// </summary>
        public WfExecutedResult RunProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new RunLane(Sail, kit, r).Execute());

        /// <summary>Run async：可取消等锁；Factory 仍 IO-await，Gate/Hook 走 RunAction.ExecuteWithRuntime。</summary>
        public async Task<WfExecutedResult> RunProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await CommitOnSuccessAsync(context, async kit =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (runtime, factoryResult) = await Runtimes
                    .CreateRuntimeInstanceAppRunningAsync(context, kit, cancellationToken)
                    .ConfigureAwait(false);
                return new RunLane(Sail, kit, context).ExecuteWithRuntime(runtime, factoryResult);
            }, cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Process Run Auto
        /// <summary>宿主在已有事务 kit 上自动推进（带锁，无办理 Gate）。Transition 族 <see cref="RunAutoLane"/>。</summary>
        public WfExecutedResult RunAuto(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new RunAutoLane(Sail, kit, context).Execute());

        /// <inheritdoc />
        public WfExecutedResult RunProcessAuto(FlowCommandContext context)
            => RunAction(context, (kit, r) => new RunAutoLane(Sail, kit, r).Execute());

        /// <inheritdoc />
        public async Task<WfExecutedResult> RunProcessAutoAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await CommitOnSuccessAsync(context, async kit =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (runtime, factoryResult) = await Runtimes
                    .CreateRuntimeInstanceRunAutoAsync(context, kit, cancellationToken)
                    .ConfigureAwait(false);
                return new RunAutoLane(Sail, kit, context).ExecuteWithRuntime(runtime, factoryResult);
            }, cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Process Withdraw
        /// <summary>在已有事务 kit 上撤回（带锁）。Transition 族 <see cref="WithdrawLane"/>。</summary>
        public WfExecutedResult Withdraw(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new WithdrawLane(Sail, kit, context).Execute());

        /// <summary>流程撤回 → Transition 族动作骨架。</summary>
        public WfExecutedResult WithdrawProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new WithdrawLane(Sail, kit, r).Execute());

        /// <summary>Process withdraw async：可取消等待实例锁；Action/Mediator 仍同步。</summary>
        public Task<WfExecutedResult> WithdrawProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new WithdrawLane(Sail, kit, r).Execute());

        #endregion

        #region Process Sendback
        /// <summary>
        /// 在已有事务 kit 上退回（带锁）。A3：横切由 <see cref="SendBackLane"/> / Transition 族固化。
        /// </summary>
        public WfExecutedResult SendBack(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new SendBackLane(Sail, kit, context).Execute());

        /// <summary>流程退回 → Transition 族动作骨架。</summary>
        public WfExecutedResult SendBackProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new SendBackLane(Sail, kit, r).Execute());

        /// <summary>Process sendback async：可取消等待实例锁；Action/Mediator 仍同步。</summary>
        public Task<WfExecutedResult> SendBackProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new SendBackLane(Sail, kit, r).Execute());

        #endregion

        #region Process Resend
        /// <summary>
        /// Resend。
        /// </summary>
        public WfExecutedResult Resend(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new ResendLane(Sail, kit, context).Execute());

        /// <summary>
        /// ResendProcess。
        /// </summary>
        public WfExecutedResult ResendProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new ResendLane(Sail, kit, r).Execute());

        /// <summary>
        /// ResendProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> ResendProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new ResendLane(Sail, kit, r).Execute());

        #endregion

        #region Process Revise
        /// <summary>
        /// Revise。
        /// </summary>
        public WfExecutedResult Revise(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new ReviseLane(Sail, kit, context).Execute());

        /// <summary>
        /// ReviseProcess。
        /// </summary>
        public WfExecutedResult ReviseProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new ReviseLane(Sail, kit, r).Execute());

        /// <summary>
        /// ReviseProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> ReviseProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new ReviseLane(Sail, kit, r).Execute());

        #endregion

        #region Process Reverse
        /// <summary>
        /// Reverse。
        /// </summary>
        public WfExecutedResult Reverse(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new ReverseLane(Sail, kit, context).Execute());

        /// <summary>
        /// ReverseProcess。
        /// </summary>
        public WfExecutedResult ReverseProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new ReverseLane(Sail, kit, r).Execute());

        /// <summary>
        /// ReverseProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> ReverseProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new ReverseLane(Sail, kit, r).Execute());

        #endregion

        #region Process Reject
        /// <summary>
        /// Reject。
        /// </summary>
        public WfExecutedResult Reject(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new RejectLane(Sail, kit, context).Execute());

        /// <summary>
        /// RejectProcess。
        /// </summary>
        public WfExecutedResult RejectProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new RejectLane(Sail, kit, r).Execute());

        /// <summary>
        /// RejectProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> RejectProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new RejectLane(Sail, kit, r).Execute());

        #endregion

        #region Process Close
        /// <summary>
        /// Close。
        /// </summary>
        public WfExecutedResult Close(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new CloseLane(Sail, kit, context).Execute());

        /// <summary>
        /// CloseProcess。
        /// </summary>
        public WfExecutedResult CloseProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new CloseLane(Sail, kit, r).Execute());

        /// <summary>
        /// CloseProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> CloseProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new CloseLane(Sail, kit, r).Execute());

        #endregion

        #region Process Jump
        /// <summary>
        /// Jump。
        /// </summary>
        public WfExecutedResult Jump(SQLBuilder kit, JumpOptionEnum jumpOption, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new JumpLane(Sail, kit, context, jumpOption).Execute());

        /// <summary>
        /// JumpProcess。
        /// </summary>
        public WfExecutedResult JumpProcess(FlowCommandContext context, JumpOptionEnum jumpOption = JumpOptionEnum.Default)
            => RunAction(context, (kit, r) => new JumpLane(Sail, kit, r, jumpOption).Execute());

        /// <summary>
        /// JumpProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> JumpProcessAsync(
            FlowCommandContext context,
            JumpOptionEnum jumpOption = JumpOptionEnum.Default,
            CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new JumpLane(Sail, kit, r, jumpOption).Execute());

        #endregion

        #region Process Signforward
        /// <summary>
        /// SignForward。
        /// </summary>
        public WfExecutedResult SignForward(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new SignForwardLane(Sail, kit, context).Execute());

        /// <summary>
        /// SignForwardProcess。
        /// </summary>
        public WfExecutedResult SignForwardProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new SignForwardLane(Sail, kit, r).Execute());

        /// <summary>
        /// SignForwardProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> SignForwardProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new SignForwardLane(Sail, kit, r).Execute());

        #endregion

        #region Process Transfer
        /// <summary>
        /// 转办：结束本人待办 + 本节点交给他人，不推进下一节点。
        /// A1：横切由 <see cref="TransferLane"/> / <see cref="AssigneeLaneBase"/> 固化；本方法只包事务与锁。
        /// </summary>
        public WfExecutedResult TransferProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new TransferLane(Sail, kit, r).Execute());

        /// <summary>
        /// Transfer async：可取消等待实例锁；Action 仍同步（阶段 2 续）。
        /// </summary>
        public Task<WfExecutedResult> TransferProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new TransferLane(Sail, kit, r).Execute());

        /// <summary>在已有事务 kit 上转办（调用方负责锁时可直接用；带锁请走 <see cref="TransferProcess"/>）。</summary>
        public WfExecutedResult Transfer(SQLBuilder kit, FlowCommandContext context)
            => FailOrAcquireHandle(kit, context, () => new TransferLane(Sail, kit, context).Execute());

        /// <summary>A4：减签（Assignee 族）；事务+锁由 <see cref="RunAction"/>。Host 办理条待产品码表。</summary>
        public WfExecutedResult RemoveAssigneeProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new RemoveAssigneeLane(Sail, kit, r).Execute());

        /// <summary>
        /// RemoveAssigneeProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> RemoveAssigneeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new RemoveAssigneeLane(Sail, kit, r).Execute());

        /// <summary>认领/承办（Assignee 族）：或签独占，不推进。</summary>
        public WfExecutedResult TakeOnProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new TakeOnLane(Sail, kit, r).Execute());

        /// <summary>
        /// TakeOnProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> TakeOnProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new TakeOnLane(Sail, kit, r).Execute());

        /// <summary>A4 续：改派（Assignee 族）。Host 办理条待产品。</summary>
        public WfExecutedResult ChangeAssigneeProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new ChangeAssigneeLane(Sail, kit, r).Execute());

        /// <summary>
        /// ChangeAssigneeProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> ChangeAssigneeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new ChangeAssigneeLane(Sail, kit, r).Execute());

        /// <summary>加人（Assignee 族）：扁节点追加普通办理人；不压加签栈。</summary>
        public WfExecutedResult AddAssigneeProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new AddAssigneeLane(Sail, kit, r).Execute());

        /// <summary>
        /// AddAssigneeProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> AddAssigneeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new AddAssigneeLane(Sail, kit, r).Execute());

        /// <summary>协办（Assignee 族）：扁节点追加协办席；不锁主办、不压加签栈。</summary>
        public WfExecutedResult AddAssistProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new AddAssistLane(Sail, kit, r).Execute());

        /// <summary>
        /// AddAssistProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> AddAssistProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new AddAssistLane(Sail, kit, r).Execute());

        /// <summary>知会（Assignee 族）：扁节点追加知会席；不锁主办、不压加签栈。</summary>
        public WfExecutedResult AddInformProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new AddInformLane(Sail, kit, r).Execute());

        /// <summary>
        /// AddInformProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> AddInformProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new AddInformLane(Sail, kit, r).Execute());

        /// <summary>A4 续：催办（Assignee 族）；仅 Notifier/Hook，不改待办状态。</summary>
        public WfExecutedResult UrgeProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new UrgeLane(Sail, kit, r).Execute());

        /// <summary>
        /// UrgeProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> UrgeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new UrgeLane(Sail, kit, r).Execute());

        /// <summary>委派（Assignee 族）；受托人办结经 Mediator 自动回转原人。</summary>
        public WfExecutedResult DelegateProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new DelegateLane(Sail, kit, r).Execute());

        /// <summary>
        /// DelegateProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> DelegateProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new DelegateLane(Sail, kit, r).Execute());

        /// <summary>沟通（Assignee 族）：建参与者待办并锁定发起人审批。</summary>
        public WfExecutedResult ConsultProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new ConsultLane(Sail, kit, r).Execute());

        /// <summary>
        /// ConsultProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> ConsultProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new ConsultLane(Sail, kit, r).Execute());

        /// <summary>阅办（Assignee 族）：参与者关闭自己的沟通待办。</summary>
        public WfExecutedResult AcknowledgeProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new AcknowledgeLane(Sail, kit, r).Execute());

        /// <summary>
        /// AcknowledgeProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> AcknowledgeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new AcknowledgeLane(Sail, kit, r).Execute());

        /// <summary>收回沟通（Assignee 族）。</summary>
        public WfExecutedResult RecallConsultProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new RecallConsultLane(Sail, kit, r).Execute());

        /// <summary>
        /// RecallConsultProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> RecallConsultProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new RecallConsultLane(Sail, kit, r).Execute());

        #endregion

        #region Process Resume Suspend Cancel Discard Terminate
        /// <summary>A2：挂起（Lifecycle 族）；事务+锁由 <see cref="RunAction"/>。</summary>
        public WfExecutedResult SuspendProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new SuspendLane(Sail, kit, r).Execute());

        /// <summary>
        /// SuspendProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> SuspendProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new SuspendLane(Sail, kit, r).Execute());

        /// <summary>A2：恢复（Lifecycle 族）。</summary>
        public WfExecutedResult ResumeProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new ResumeLane(Sail, kit, r).Execute());

        /// <summary>
        /// ResumeProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> ResumeProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new ResumeLane(Sail, kit, r).Execute());

        /// <summary>兼容 bool：按 taskId 挂起。</summary>
        public bool SuspendProcess(string taskId, FlowCommandContext context)
        {
            var result = RunAction(context, (kit, r) => new SuspendLane(Sail, kit, r, taskId).Execute());
            return result.Status == WfExecutedStatus.Success;
        }

        /// <summary>兼容 bool：按 processInstanceId 恢复。（历史参数名 activityInstanceId，实为流程实例 Id）</summary>
        public bool ResumeProcess(string processInstanceId, FlowCommandContext context)
        {
            var result = RunAction(context, (kit, r) => new ResumeLane(Sail, kit, r, processInstanceId).Execute());
            return result.Status == WfExecutedStatus.Success;
        }

        /// <summary>取消（Lifecycle 族）；事务+锁由 <see cref="RunAction"/>；写库走同一 kit。</summary>
        public WfExecutedResult CancelProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new CancelLane(Sail, kit, r).Execute());

        /// <summary>
        /// CancelProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> CancelProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new CancelLane(Sail, kit, r).Execute());

        /// <summary>作废（Lifecycle 族）。</summary>
        public WfExecutedResult DiscardProcess(FlowCommandContext context)
            => RunAction(context, (kit, r) => new DiscardLane(Sail, kit, r).Execute());

        /// <summary>
        /// DiscardProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> DiscardProcessAsync(FlowCommandContext context, CancellationToken cancellationToken = default)
            => RunActionAsync(context, cancellationToken, (kit, r) => new DiscardLane(Sail, kit, r).Execute());

        /// <summary>终止（Lifecycle 族）；PIM 级联收口待办并发 Cancelled Notifier。</summary>
        public WfExecutedResult TerminateProcess(FlowCommandContext terminator)
            => RunAction(terminator, (kit, r) => new TerminateLane(Sail, kit, r).Execute());

        /// <summary>
        /// TerminateProcessAsync。
        /// </summary>
        public Task<WfExecutedResult> TerminateProcessAsync(FlowCommandContext terminator, CancellationToken cancellationToken = default)
            => RunActionAsync(terminator, cancellationToken, (kit, r) => new TerminateLane(Sail, kit, r).Execute());

        #endregion
    }
}
