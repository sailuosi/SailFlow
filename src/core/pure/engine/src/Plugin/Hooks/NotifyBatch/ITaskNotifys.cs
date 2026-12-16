using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace sailflow.hooks
{
    /// <summary>待办旁路批档：Client 池凑批后整包调用；与 <see cref="ITaskNotifier"/> 分档，不双挂。</summary>
    public interface ITaskNotifys
    {
        /// <summary>注册名，调度与日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>整批通知；返回 Outcome 后再结案（C14/C15）。</summary>
        Task<NotifyResult> NotifyAsync(List<TaskNotifyContext> items, CancellationToken ct);
    }
}
