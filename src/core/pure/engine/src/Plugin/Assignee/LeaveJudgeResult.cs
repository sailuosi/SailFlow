namespace sailflow.assignee
{
    /// <summary>流出判定结果。Decision 使用 <see cref="LeaveDecisions"/> 字符串常量。</summary>
    public class LeaveJudgeResult
    {
        /// <summary><see cref="LeaveDecisions"/>：Passed / NotPassed / Waiting。</summary>
        public string Decision { get; set; }

        /// <summary>
        /// 获取或设置 ReasonCode。
        /// </summary>
        public string ReasonCode { get; set; }
        /// <summary>
        /// 获取或设置 Message。
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Allow。
        /// </summary>
        public bool Allow => string.Equals(Decision, LeaveDecisions.Passed, System.StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Passed。
        /// </summary>
        public static LeaveJudgeResult Passed(string reasonCode = null, string message = null) =>
            new LeaveJudgeResult
            {
                Decision = LeaveDecisions.Passed,
                ReasonCode = reasonCode,
                Message = message
            };

        /// <summary>
        /// NotPassed。
        /// </summary>
        public static LeaveJudgeResult NotPassed(string reasonCode = null, string message = null) =>
            new LeaveJudgeResult
            {
                Decision = LeaveDecisions.NotPassed,
                ReasonCode = reasonCode,
                Message = message
            };

        /// <summary>
        /// Waiting。
        /// </summary>
        public static LeaveJudgeResult Waiting(string reasonCode = null, string message = null) =>
            new LeaveJudgeResult
            {
                Decision = LeaveDecisions.Waiting,
                ReasonCode = reasonCode,
                Message = message
            };
    }

    /// <summary>流出决策码（string，禁止 enum 分发）。</summary>
    public static class LeaveDecisions
    {
        /// <summary>
        /// Passed。
        /// </summary>
        public const string Passed = "Passed";
        /// <summary>
        /// NotPassed。
        /// </summary>
        public const string NotPassed = "NotPassed";
        /// <summary>
        /// Waiting。
        /// </summary>
        public const string Waiting = "Waiting";
    }
}
