using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>
    /// 动作骨架共同父类：横切工具箱（Gate/Hook/诊断能力），不排统一时序。
    /// 事务与实例锁由 <see cref="sailflow.service.WorkflowService"/> 外壳独占。
    /// </summary>
    public abstract class FlowLaneBase
    {
        /// <summary>
        /// 初始化 FlowLaneBase 的新实例。
        /// </summary>
        protected FlowLaneBase(SailClient sail, SQLBuilder kit, FlowCommandContext context)
        {
            Sail = sail ?? throw new System.ArgumentNullException(nameof(sail));
            Kit = kit ?? throw new System.ArgumentNullException(nameof(kit));
            Context = context;
        }

        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        protected SailClient Sail { get; }
        /// <summary>
        /// 获取或设置 Kit。
        /// </summary>
        protected SQLBuilder Kit { get; }
        /// <summary>
        /// 获取或设置 Context。
        /// </summary>
        protected FlowCommandContext Context { get; }

        /// <summary>Gate / Hook / 审计身份。</summary>
        public abstract FlowOperation Operation { get; }

        /// <summary>
        /// BuildGateContext。
        /// </summary>
        protected FlowHookContext BuildGateContext(
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId) =>
            FlowCapabilityPipeline.BuildGateContext(
                Sail, Kit, Context, processInstanceId, activityInstance, taskId, Operation);

        /// <summary>
        /// BuildHookContext。
        /// </summary>
        protected FlowHookContext BuildHookContext(
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId,
            EventFireTypeEnum eventType) =>
            FlowCapabilityPipeline.BuildHookContext(
                Sail, Kit, Context, processInstanceId, activityInstance, taskId, eventType, Operation);

        /// <summary>适配现有 TryGate；Reject 时写入 <paramref name="result"/>。</summary>
        protected bool TryGate(FlowHookContext gateCtx, WfExecutedResult result) =>
            FlowCapabilityPipeline.TryGate(Sail, Kit, gateCtx, result);

        /// <summary>成功后同步 + 异步 Hook（对齐 AfterSuccess）。</summary>
        protected void OnFireFlowHook(
            FlowHookContext hookCtx,
            EventFireTypeEnum successEvent) =>
            FlowCapabilityPipeline.AfterSuccess(Sail, Kit, hookCtx, successEvent);

        /// <summary>动词成功 Hook 之后补发流程办结事件。</summary>
        protected void FlushCompletedAfterVerb(
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string taskId) =>
            FlowCapabilityPipeline.FlushCompletedAfterVerb(
                Sail, Kit, Context, processInstanceId, activityInstance, taskId);
    }
}
