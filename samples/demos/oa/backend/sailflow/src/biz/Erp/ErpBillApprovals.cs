using sailflow.hosting;

namespace SleveenAdmin.Sailflow.Biz.Erp;

static class ErpHandlers
{
    static ErpDocStore Store(SailClient c) => new(c);
    static ErpStockPosting Posting(SailClient c) => new(Store(c));

    public static ErpPoApproval Po(SailClient c) => new(Store(c), Posting(c));
    public static ErpPinApproval Pin(SailClient c) => new(Store(c), Posting(c));
    public static ErpPrApproval Pr(SailClient c) => new(Store(c), Posting(c));
    public static ErpSoApproval So(SailClient c) => new(Store(c), Posting(c));
    public static ErpSoutApproval Sout(SailClient c) => new(Store(c), Posting(c));
    public static ErpSrApproval Sr(SailClient c) => new(Store(c), Posting(c));
    public static ErpMoveApproval Move(SailClient c) => new(Store(c), Posting(c));
    public static ErpCheckApproval Check(SailClient c) => new(Store(c), Posting(c));
    public static ErpPayApproval Pay(SailClient c) => new(Store(c), Posting(c));
    public static ErpCollectApproval Collect(SailClient c) => new(Store(c), Posting(c));
    public static ErpXinApproval Xin(SailClient c) => new(Store(c), Posting(c));
    public static ErpXoutApproval Xout(SailClient c) => new(Store(c), Posting(c));
}

public sealed class ErpPoApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpPo));

public sealed class ErpPinApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpPin));

public sealed class ErpPrApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpPr));

public sealed class ErpSoApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpSo));

public sealed class ErpSoutApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpSout));

public sealed class ErpSrApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpSr));

public sealed class ErpMoveApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpMove));

public sealed class ErpCheckApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpCheck));

public sealed class ErpPayApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpPay));

public sealed class ErpCollectApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpCollect));

public sealed class ErpXinApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpXin));

public sealed class ErpXoutApproval(ErpDocStore docs, ErpStockPosting posting)
    : ErpDocApprovalHandler(docs, posting, ErpDocCatalog.Require(ErpBillFormCodes.ErpXout));
