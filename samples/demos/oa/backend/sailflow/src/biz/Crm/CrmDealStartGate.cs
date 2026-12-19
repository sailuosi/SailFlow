namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>合同再次发起闸门：仅草稿 / 已驳回可启流；已启流痕迹也拦住。</summary>
public static class CrmDealStartGate
{
    public static string? DenyReason(int docStatus, int? flowStarted, Guid? procInstId)
    {
        if (docStatus == BizDocStatus.Rejected)
            return null;
        if (docStatus != BizDocStatus.Draft)
            return "合同已进入审批，不能再次发起";
        if (flowStarted == 1 || (procInstId != null && procInstId != Guid.Empty))
            return "合同已发起审批，不能再次发起";
        return null;
    }
}
