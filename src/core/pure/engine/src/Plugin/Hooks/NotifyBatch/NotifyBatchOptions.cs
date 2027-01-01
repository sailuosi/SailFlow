using System;
using sailflow.events;

namespace sailflow.hooks
{
    /// <summary>
    /// 批档通知注册与池参数（C11/C23）。
    /// 过滤字段语义同 <see cref="HookRegistrationOptions"/>；池参数默认 FlushSize=50、Idle=2s、Capacity=2000、MaxInFlight=2。
    /// </summary>
    public sealed class NotifyBatchOptions
    {
        /// <summary>凑批条数托底；默认 50。</summary>
        public int FlushSize { get; set; } = 50;

        /// <summary>Idle 窗：距上次入队达到该间隔则释放；默认 2s。</summary>
        public TimeSpan FlushInterval { get; set; } = TimeSpan.FromSeconds(2);

        /// <summary>池软容量；≥ 此值加速并发分发（C32）。默认 2000。</summary>
        public int PoolCapacity { get; set; } = 2000;

        /// <summary>常态最大飞行批次数；默认 2。压力档可抬高。</summary>
        public int MaxInFlight { get; set; } = 2;

        /// <summary>可选 Periodic 轮询；null 则仅靠 FlushSize / Idle 与入队触发。</summary>
        public TimeSpan? PeriodicInterval { get; set; }

        /// <summary>匹配模式；默认白名单。</summary>
        public HookMatch Match { get; set; } = HookMatch.Whitelist;

        /// <summary>按流程编码过滤。</summary>
        public string[] ProcessCodes { get; set; }

        /// <summary>按流程 Id 过滤。</summary>
        public string[] ProcessIds { get; set; }

        /// <summary>按活动编码过滤。</summary>
        public string[] ActivityCodes { get; set; }

        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; set; }

        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; set; }

        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; set; }

        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; set; }

        /// <summary>须声明 TaskKinds；未配则不推送。</summary>
        public TaskNotifyKind[] TaskKinds { get; set; }

        /// <summary>调度顺序。</summary>
        public int Order { get; set; }

        /// <summary>中文显示名覆盖。</summary>
        public string Title { get; set; }

        /// <summary>规范化：下限与默认。</summary>
        public NotifyBatchOptions Normalized()
        {
            if (FlushSize < 1)
                FlushSize = 1;
            if (PoolCapacity < 1)
                PoolCapacity = 1;
            if (MaxInFlight < 1)
                MaxInFlight = 1;
            if (FlushInterval < TimeSpan.Zero)
                FlushInterval = TimeSpan.Zero;
            return this;
        }
    }
}
