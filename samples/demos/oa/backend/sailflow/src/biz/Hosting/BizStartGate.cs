namespace SleveenAdmin.Sailflow.Biz.Hosting;

/// <summary>业务单据再次发起闸门：仅草稿 / 已驳回可启流；草稿上的启流痕迹也拦住。</summary>
public static class BizStartGate
{
    public const int Draft = 0;
    public const int Running = 10;
    public const int Rejected = 30;

    public static string? DenyReason(string noun, int docStatus, int? flowStarted, Guid? procInstId)
    {
        if (docStatus == Rejected)
            return null;
        if (docStatus != Draft)
            return $"{noun}已进入审批，不能再次发起";
        if (flowStarted == 1 || (procInstId != null && procInstId != Guid.Empty))
            return $"{noun}已发起审批，不能再次发起";
        return null;
    }

    public static string? DenyBind(string noun, int docStatus, Guid? currentInst, Guid processInstanceId)
    {
        if (currentInst == processInstanceId)
            return null;
        if (docStatus is Draft or Rejected)
            return null;
        if (docStatus == Running && (currentInst == null || currentInst == Guid.Empty))
            return null;
        return $"{noun}已进入审批，不能再次发起";
    }
}
