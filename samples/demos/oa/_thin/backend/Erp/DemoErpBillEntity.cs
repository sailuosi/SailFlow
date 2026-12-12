using mooSQL.data;
using sailflow.demo.oa.Crm;

namespace sailflow.demo.oa.Erp;

/// <summary>
/// ERP 审批单据统一表（按 BillKind 区分；语义对齐规划中的 demo_erp_po/so/… 分表）。
/// </summary>
[SooTable(Name = "demo_erp_bill", Caption = "ERP单据", Type = DBTableType.Table)]
public class DemoErpBillEntity
{
    [SooColumn(Name = "bill_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? BillId { get; set; }

    /// <summary>见 <see cref="DemoErpBillKinds"/>。</summary>
    [SooColumn(Name = "bill_kind", Length = 32)]
    public string BillKind { get; set; } = "";

    [SooColumn(Name = "bill_no", Length = 64)]
    public string BillNo { get; set; } = "";

    [SooColumn(Name = "title", Length = 200)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "partner_name", Length = 200)]
    public string PartnerName { get; set; } = "";

    [SooColumn(Name = "wh_name", Length = 128)]
    public string WhName { get; set; } = "";

    [SooColumn(Name = "amount")]
    public decimal Amount { get; set; }

    [SooColumn(Name = "qty")]
    public decimal Qty { get; set; }

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "doc_status")]
    public int DocStatus { get; set; } = DemoDocStatus.Draft;

    [SooColumn(Name = "proc_def_id", Tag = "sail.id")]
    public Guid? ProcDefId { get; set; }

    [SooColumn(Name = "proc_ver", Length = 32)]
    public string ProcVer { get; set; } = "1";

    [SooColumn(Name = "proc_inst_id", Tag = "sail.id")]
    public Guid? ProcInstId { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }

    [SooColumn(Name = "updated_at")]
    public DateTime? UpdatedAt { get; set; }
}

public static class DemoErpBillKinds
{
    public const string Po = "po";
    public const string Pin = "pin";
    public const string Prt = "prt";
    public const string So = "so";
    public const string Sout = "sout";
    public const string Srt = "srt";
    public const string Xin = "xin";
    public const string Xout = "xout";
    public const string Xmove = "xmove";
    public const string Xcheck = "xcheck";
    public const string Pay = "pay";
    public const string Collect = "collect";

    public static readonly IReadOnlyDictionary<string, (string FormCode, string Title)> Catalog =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            [Po] = ("DemoErpPo", "采购订单"),
            [Pin] = ("DemoErpPin", "采购入库"),
            [Prt] = ("DemoErpPrt", "采购退货"),
            [So] = ("DemoErpSo", "销售订单"),
            [Sout] = ("DemoErpSout", "销售出库"),
            [Srt] = ("DemoErpSrt", "销售退货"),
            [Xin] = ("DemoErpXin", "其它入库"),
            [Xout] = ("DemoErpXout", "其它出库"),
            [Xmove] = ("DemoErpXmove", "调拨"),
            [Xcheck] = ("DemoErpXcheck", "盘点"),
            [Pay] = ("DemoErpPay", "付款单"),
            [Collect] = ("DemoErpCollect", "收款单"),
        };

    public static string FormCodeOf(string kind)
        => Catalog.TryGetValue(kind, out var x) ? x.FormCode : "";

    public static string TitleOf(string kind)
        => Catalog.TryGetValue(kind, out var x) ? x.Title : kind;
}
