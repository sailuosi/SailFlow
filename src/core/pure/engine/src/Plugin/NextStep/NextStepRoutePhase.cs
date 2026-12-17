namespace sailflow.nextStep;
/// <summary>
/// 下一跳管道调用相位：预览与发送必须同源共用同一 Prepare/Filter 链与条件语义。
/// 条件边求值（ParseCondition）统一打 <see cref="Send"/>，避免 Preview/Send 分叉。
/// </summary>
public enum NextStepRoutePhase
{
    /// <summary>办理页/查询预览下一跳（路由管道相位；条件求值仍用 Send）。</summary>
    Preview = 0,
    /// <summary>真正发送/同意前的下一跳裁剪；条件表达式求值统一用此相。</summary>
    Send = 1
}
