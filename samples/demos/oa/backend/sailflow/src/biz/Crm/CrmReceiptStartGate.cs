namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>回款再次发起闸门：仅草稿 / 已驳回可启流；已启流痕迹也拦住。</summary>
public static class CrmReceiptStartGate
{
    public static string? DenyReason(int docStatus, int? flowStarted, Guid? procInstId)
    {
        if (docStatus == BizDocStatus.Rejected)
            return null;
        if (docStatus != BizDocStatus.Draft)
            return "回款已进入审批，不能再次发起";
        if (flowStarted == 1 || (procInstId != null && procInstId != Guid.Empty))
            return "回款已发起审批，不能再次发起";
        return null;
    }
}
