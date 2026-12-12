namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>ERP 单据 FormCode。与 Sa_Erp* 分表一一对应。</summary>
public static class ErpBillFormCodes
{
    public const string ErpPo = "ErpPo";
    public const string ErpPin = "ErpPin";
    public const string ErpPr = "ErpPr";
    public const string ErpSo = "ErpSo";
    public const string ErpSout = "ErpSout";
    public const string ErpSr = "ErpSr";
    public const string ErpMove = "ErpMove";
    public const string ErpCheck = "ErpCheck";
    public const string ErpPay = "ErpPay";
    public const string ErpCollect = "ErpCollect";

    /// <summary>其它入/出库沿用既有页面，不在采购销售链路上过账订单数量。</summary>
    public const string ErpXin = "ErpXin";
    public const string ErpXout = "ErpXout";
}
