using System;
using System.Threading;
using sailflow.utils;

namespace sailflow.hooks
{
    /// <summary>当前办理命令上下文。活动 Insert 点火取真实动词时使用。</summary>
    internal static class FlowCommandAmbient
    {
        static readonly AsyncLocal<FlowCommandContext> Slot = new();

        internal static FlowCommandContext Current
        {
            get => Slot.Value;
            set => Slot.Value = value;
        }

        internal static IDisposable Push(FlowCommandContext context)
        {
            var previous = Slot.Value;
            Slot.Value = context;
            return new Pop(previous);
        }

        sealed class Pop : IDisposable
        {
            readonly FlowCommandContext _previous;
            bool _disposed;

            internal Pop(FlowCommandContext previous) => _previous = previous;

            public void Dispose()
            {
                if (_disposed)
                    return;
                _disposed = true;
                Slot.Value = _previous;
            }
        }
    }
}
