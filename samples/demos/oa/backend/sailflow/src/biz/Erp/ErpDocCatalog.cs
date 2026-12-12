namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>FormCode → Sa_Erp* 分表映射（弃用统一 erp_bill）。</summary>
public static class ErpDocCatalog
{
    public sealed record DocMeta(
        string FormCode,
        string Kind,
        string Title,
        string HeaderTable,
        string HeaderOid,
        string LineTable,
        string LineOid,
        PostingKind Posting);

    public enum PostingKind
    {
        None,
        Pin,
        Pr,
        Sout,
        Sr,
        Xin,
        Xout,
        Move,
        Check,
        Pay,
        Collect
    }

    public static readonly IReadOnlyList<DocMeta> All =
    [
        new(ErpBillFormCodes.ErpPo, "po", "采购订单", "Sa_ErpPo", "Sa_ErpPoOID", "Sa_ErpPoLine", "Sa_ErpPoLineOID", PostingKind.None),
        new(ErpBillFormCodes.ErpPin, "pin", "采购入库", "Sa_ErpPin", "Sa_ErpPinOID", "Sa_ErpPinLine", "Sa_ErpPinLineOID", PostingKind.Pin),
        new(ErpBillFormCodes.ErpPr, "pr", "采购退货", "Sa_ErpPr", "Sa_ErpPrOID", "Sa_ErpPrLine", "Sa_ErpPrLineOID", PostingKind.Pr),
        new(ErpBillFormCodes.ErpSo, "so", "销售订单", "Sa_ErpSo", "Sa_ErpSoOID", "Sa_ErpSoLine", "Sa_ErpSoLineOID", PostingKind.None),
        new(ErpBillFormCodes.ErpSout, "sout", "销售出库", "Sa_ErpSout", "Sa_ErpSoutOID", "Sa_ErpSoutLine", "Sa_ErpSoutLineOID", PostingKind.Sout),
        new(ErpBillFormCodes.ErpSr, "sr", "销售退货", "Sa_ErpSr", "Sa_ErpSrOID", "Sa_ErpSrLine", "Sa_ErpSrLineOID", PostingKind.Sr),
        new(ErpBillFormCodes.ErpXin, "xin", "其它入库", "Sa_ErpXin", "Sa_ErpXinOID", "Sa_ErpXinLine", "Sa_ErpXinLineOID", PostingKind.Xin),
        new(ErpBillFormCodes.ErpXout, "xout", "其它出库", "Sa_ErpXout", "Sa_ErpXoutOID", "Sa_ErpXoutLine", "Sa_ErpXoutLineOID", PostingKind.Xout),
        new(ErpBillFormCodes.ErpMove, "move", "调拨", "Sa_ErpMove", "Sa_ErpMoveOID", "Sa_ErpMoveLine", "Sa_ErpMoveLineOID", PostingKind.Move),
        new(ErpBillFormCodes.ErpCheck, "check", "盘点", "Sa_ErpCheck", "Sa_ErpCheckOID", "Sa_ErpCheckLine", "Sa_ErpCheckLineOID", PostingKind.Check),
        new(ErpBillFormCodes.ErpPay, "pay", "付款单", "Sa_ErpPay", "Sa_ErpPayOID", "Sa_ErpPayLine", "Sa_ErpPayLineOID", PostingKind.Pay),
        new(ErpBillFormCodes.ErpCollect, "collect", "收款单", "Sa_ErpCollect", "Sa_ErpCollectOID", "Sa_ErpCollectLine", "Sa_ErpCollectLineOID", PostingKind.Collect),
    ];

    public static DocMeta Require(string formCode)
        => ByFormCode(formCode) ?? throw new InvalidOperationException("unknown formCode " + formCode);

    public static DocMeta? ByFormCode(string? formCode)
        => All.FirstOrDefault(x => string.Equals(x.FormCode, formCode, StringComparison.OrdinalIgnoreCase));

    public static DocMeta? ByKind(string? kind)
        => All.FirstOrDefault(x => string.Equals(x.Kind, kind, StringComparison.OrdinalIgnoreCase));
}
