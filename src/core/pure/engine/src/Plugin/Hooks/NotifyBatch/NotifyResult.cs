namespace sailflow.hooks
{
    /// <summary>批档通知整批结案（C14 / C28 袋 B）。</summary>
    public enum NotifyOutcomeKind
    {
        /// <summary>整批成功。</summary>
        Success = 0,

        /// <summary>可再投；池按 C24 退避重试，超次转 Permanent。</summary>
        RetryableFailure = 1,

        /// <summary>永久失败；只记录，不回队。</summary>
        PermanentFailure = 2,
    }

    /// <summary>批档 <c>NotifyAsync(list)</c> 返回值；不含 Exception。</summary>
    public sealed class NotifyResult
    {
        /// <summary>整批 Outcome。</summary>
        public NotifyOutcomeKind Outcome { get; init; }

        /// <summary>非 Success 建议必填；写入 C22 日志。</summary>
        public string Message { get; init; }

        /// <summary>可选宿主短码；引擎不解释。</summary>
        public string ErrorCode { get; init; }

        /// <summary>成功。</summary>
        public static NotifyResult Ok() => new() { Outcome = NotifyOutcomeKind.Success };

        /// <summary>可再投。</summary>
        public static NotifyResult Retryable(string message, string errorCode = null) =>
            new()
            {
                Outcome = NotifyOutcomeKind.RetryableFailure,
                Message = message,
                ErrorCode = errorCode,
            };

        /// <summary>永久失败。</summary>
        public static NotifyResult Permanent(string message, string errorCode = null) =>
            new()
            {
                Outcome = NotifyOutcomeKind.PermanentFailure,
                Message = message,
                ErrorCode = errorCode,
            };
    }
}
