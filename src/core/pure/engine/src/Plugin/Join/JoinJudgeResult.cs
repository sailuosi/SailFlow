namespace sailflow.join;

/// <summary>汇聚 Activate/Depart 判定结果。</summary>
public class JoinJudgeResult
{
    /// <summary><see cref="JoinDecisions"/>：Waiting / Activate / Depart / Reject。</summary>
    public string Decision { get; set; }

    /// <summary>
    /// 获取或设置 ReasonCode。
    /// </summary>
    public string ReasonCode { get; set; }
    /// <summary>
    /// 获取或设置 Message。
    /// </summary>
    public string Message { get; set; }

    /// <summary>P0 可读；引擎阻断余支 P1 再生效。默认 false。</summary>
    public bool CancelRemainingBranches { get; set; }

    /// <summary>
    /// 获取或设置 IsWaiting。
    /// </summary>
    public bool IsWaiting =>
        string.Equals(Decision, JoinDecisions.Waiting, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 获取或设置 IsActivate。
    /// </summary>
    public bool IsActivate =>
        string.Equals(Decision, JoinDecisions.Activate, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 获取或设置 IsDepart。
    /// </summary>
    public bool IsDepart =>
        string.Equals(Decision, JoinDecisions.Depart, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 获取或设置 IsReject。
    /// </summary>
    public bool IsReject =>
        string.Equals(Decision, JoinDecisions.Reject, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Waiting。
    /// </summary>
    public static JoinJudgeResult Waiting(string reasonCode = null, string message = null) =>
        new JoinJudgeResult
        {
            Decision = JoinDecisions.Waiting,
            ReasonCode = reasonCode,
            Message = message
        };

    /// <summary>
    /// Activate。
    /// </summary>
    public static JoinJudgeResult Activate(string reasonCode = null, string message = null) =>
        new JoinJudgeResult
        {
            Decision = JoinDecisions.Activate,
            ReasonCode = reasonCode,
            Message = message
        };

    /// <summary>
    /// Depart。
    /// </summary>
    public static JoinJudgeResult Depart(string reasonCode = null, string message = null) =>
        new JoinJudgeResult
        {
            Decision = JoinDecisions.Depart,
            ReasonCode = reasonCode,
            Message = message
        };

    /// <summary>
    /// Reject。
    /// </summary>
    public static JoinJudgeResult Reject(string reasonCode = null, string message = null) =>
        new JoinJudgeResult
        {
            Decision = JoinDecisions.Reject,
            ReasonCode = reasonCode,
            Message = message
        };
}
