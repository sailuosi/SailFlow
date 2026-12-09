namespace sailflow.nextStep;
/// <summary>
/// 下一跳管道调用相位：预览与发送必须同源共用同一 Prepare/Filter 链。
/// </summary>
public enum NextStepRoutePhase
{
    /// <summary>办理页/查询预览下一跳。</summary>
    Preview = 0,
    /// <summary>真正发送/同意前的下一跳裁剪。</summary>
    Send = 1
}
