using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using sailflow.events;

namespace sailflow.hooks
{
    /// <summary>发送前闸门：仅 Sync；用结果拒绝，不抛业务校验异常。</summary>
    public interface IFlowGate
    {
        /// <summary>注册名，调度与日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>同步校验；用结果拒绝，不抛业务校验异常。</summary>
        HookResult Validate(FlowHookContext ctx);
    }

    /// <summary>
    /// 业务钩子：Sync 当场调；Async 由 Outbox Worker 调同一方法。
    /// </summary>
    /// <remarks>
    /// <para><b>【严重 · 同事务自锁】</b>当注册为 <see cref="HookMode.Sync"/> 且调度传入
    /// <see cref="FlowHookContext.Kit"/>（发起/办理主路径几乎总是如此）时，本方法与流转
    /// <b>共用同一数据库事务</b>。此时若再调用 <c>Sail.UseRunSQL()</c>，或无 kit 重载的
    /// <c>WorkflowService</c>/<c>*Manager</c> 去读写引擎库中刚插入、尚未提交的行，
    /// 将形成「第二连接等锁 ↔ 主事务等钩子返回」的自锁，表现为请求闷锅无响应、
    /// SQLite Error 5/6、或 SQL 命令超时。强制终止调试后还可能污染连接，导致后续查询全挂。</para>
    /// <para><b>正确做法</b>：读写 <c>sf_*</c> 流程表一律使用原 <see cref="FlowHookContext.Kit"/>
    /// 及带 kit 的 API；业务链式拼 SQL 自行 <c>clear</c>/<c>useSQL()</c>；可延后的副作用改用 <see cref="HookMode.AsyncOutbox"/>。
    /// 详见 theme《专题-Bug治理-Sync钩子同事务自锁》《专题-钩子治理与同事务可观测》。</para>
    /// <para><b>事务生命周期</b>：订阅 <c>OnTransactionCommitted</c> / <c>OnTransactionFailed</c> 时必须
    /// <see cref="HookMode.Sync"/> BestEffort（异常不回滚、不改返回值）；<c>ctx.Kit</c> 恒空，
    /// 读已提交数据请自开连接。仅挂在 Service 自管事务（<c>XxxProcess</c>）路径。</para>
    /// </remarks>
    public interface IFlowHook
    {
        /// <summary>注册名，调度与日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>
        /// 执行钩子逻辑。Sync 模式下勿在实现中另开引擎库连接（见接口 remarks）。
        /// 事务生命周期事件下 Kit 为空，异常只记日志。
        /// </summary>
        void Handle(FlowHookContext ctx);
    }

    /// <summary>待办旁路：默认异步 Outbox 后再调业务实现。</summary>
    public interface ITaskNotifier
    {
        /// <summary>注册名，调度与日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>发送待办通知。</summary>
        Task NotifyAsync(TaskNotifyContext ctx, CancellationToken ct);
    }

    /// <summary>
    /// 动作批待办旁路：一次办理事务提交前收成的 <see cref="TasksNotifyContext"/>。
    /// 与单条 <see cref="ITaskNotifier"/> 兼容并存；与传输窗批档 <see cref="ITaskNotifys"/> 不是同一接口。
    /// 同一业务 <c>Name</c> 禁止同时挂本接口与 <see cref="ITaskNotifier"/>。
    /// </summary>
    public interface ITasksNotifier
    {
        /// <summary>注册名，调度与日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>发送一次办理动作内的待办通知批。</summary>
        Task NotifyAsync(TasksNotifyContext ctx, CancellationToken ct);
    }

    /// <summary>抄送旁路：独立于待办 Notifier；默认异步 Outbox。</summary>
    public interface ICopytoNotifier
    {
        /// <summary>注册名，调度与日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>发送抄送通知。</summary>
        Task NotifyAsync(CopytoNotifyContext ctx, CancellationToken ct);
    }
}
