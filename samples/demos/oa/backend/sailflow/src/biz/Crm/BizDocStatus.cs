namespace SleveenAdmin.Sailflow.Biz.Crm;

/// <summary>CRM/ERP 单据状态（与请假 10/20/30/40 对齐，另加草稿 0）。</summary>
public static class BizDocStatus
{
    public const int Draft = 0;
    public const int Running = 10;
    public const int Approved = 20;
    public const int Rejected = 30;
    public const int Aborted = 40;

    public static string Label(int status) => status switch
    {
        Draft => "草稿",
        Running => "审批中",
        Approved => "已通过",
        Rejected => "已驳回",
        Aborted => "已撤销",
        _ => status.ToString()
    };
}
