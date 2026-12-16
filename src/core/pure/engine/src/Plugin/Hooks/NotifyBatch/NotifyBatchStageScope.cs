using System;
using System.Collections.Generic;
using System.Threading;

namespace sailflow.hooks
{
    /// <summary>
    /// 办理事务内批档通知暂存袋（C8b）：仅 <see cref="AcceptToPool"/> 在 commit 成功后入池；失败路径 <see cref="Discard"/>。
    /// </summary>
    public sealed class NotifyBatchStageScope : IDisposable
    {
        private static readonly AsyncLocal<NotifyBatchStageScope> CurrentLocal = new();

        private readonly List<StagedNotifyItem> _items = new();
        private readonly NotifyBatchStageScope _previous;
        private bool _disposed;

        NotifyBatchStageScope(NotifyBatchStageScope previous)
        {
            _previous = previous;
        }

        /// <summary>当前异步流上的暂存袋；无则 null（裸 kit 调用不入池）。</summary>
        public static NotifyBatchStageScope Current => CurrentLocal.Value;

        /// <summary>开启一层暂存；嵌套时内层 Accept/Discard 只影响本层。</summary>
        public static NotifyBatchStageScope Begin()
        {
            var scope = new NotifyBatchStageScope(CurrentLocal.Value);
            CurrentLocal.Value = scope;
            return scope;
        }

        /// <summary>暂存一条；须在活跃 Scope 内调用。</summary>
        public void Stage(string notifierName, TaskNotifyContext context)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(NotifyBatchStageScope));
            if (string.IsNullOrWhiteSpace(notifierName))
                throw new ArgumentException("Notifier name is required.", nameof(notifierName));
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            _items.Add(new StagedNotifyItem(notifierName, CloneContext(context)));
        }

        /// <summary>提交成功后移交 Client 池；清空本层。</summary>
        public void AcceptToPool(NotifyBatchPool pool)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(NotifyBatchStageScope));
            if (pool == null)
                throw new ArgumentNullException(nameof(pool));

            foreach (var item in _items)
                pool.Enqueue(item.NotifierName, item.Context);
            _items.Clear();
        }

        /// <summary>回滚 / 失败：丢弃暂存，不入池。</summary>
        public void Discard() => _items.Clear();

        /// <summary>当前层暂存条数（测试/诊断）。</summary>
        public int Count => _items.Count;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            if (ReferenceEquals(CurrentLocal.Value, this))
                CurrentLocal.Value = _previous;
        }

        static TaskNotifyContext CloneContext(TaskNotifyContext src) =>
            new()
            {
                BizChannel = src.BizChannel,
                BizPK = src.BizPK,
                ProcessId = src.ProcessId,
                ProcessCode = src.ProcessCode,
                Version = src.Version,
                ProcessInstanceId = src.ProcessInstanceId,
                ActivityId = src.ActivityId,
                ActivityCode = src.ActivityCode,
                ActivityInstanceId = src.ActivityInstanceId,
                ActivityBizStage = src.ActivityBizStage,
                ActivityBizState = src.ActivityBizState,
                ActivityBizCode = src.ActivityBizCode,
                TaskId = src.TaskId,
                SignId = src.SignId,
                SignName = src.SignName,
                Kind = src.Kind,
            };

        readonly struct StagedNotifyItem
        {
            public StagedNotifyItem(string notifierName, TaskNotifyContext context)
            {
                NotifierName = notifierName;
                Context = context;
            }

            public string NotifierName { get; }
            public TaskNotifyContext Context { get; }
        }
    }
}
