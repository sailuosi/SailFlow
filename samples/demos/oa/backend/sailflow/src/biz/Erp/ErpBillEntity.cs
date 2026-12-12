using mooSQL.data;
using SleveenAdmin.Sailflow.Biz.Crm;

namespace SleveenAdmin.Sailflow.Biz.Erp;

/// <summary>
/// ERP 审批单据统一表（按 BillKind 区分；FormCode 仍按种类拆分）。
/// </summary>
[SooTable(Name = "erp_bill", Caption = "ERP单据", Type = DBTableType.Table)]
public class ErpBillEntity
{
    [SooColumn(Name = "bill_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? BillId { get; set; }

    /// <summary>见 <see cref="ErpBillKinds"/>。</summary>
    [SooColumn(Name = "bill_kind", Length = 32)]
    public string BillKind { get; set; } = "";

    [SooColumn(Name = "bill_no", Length = 64)]
    public string BillNo { get; set; } = "";

    [SooColumn(Name = "title", Length = 200)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "partner_id", Tag = "sail.id")]
    public Guid? PartnerId { get; set; }

    [SooColumn(Name = "partner_name", Length = 200)]
    public string PartnerName { get; set; } = "";

    [SooColumn(Name = "wh_id", Tag = "sail.id")]
    public Guid? WhId { get; set; }

    [SooColumn(Name = "wh_name", Length = 128)]
    public string WhName { get; set; } = "";

    [SooColumn(Name = "account_id", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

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
    public int DocStatus { get; set; } = BizDocStatus.Draft;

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

[SooTable(Name = "erp_bill_line", Caption = "ERP单据明细", Type = DBTableType.Table)]
public class ErpBillLineEntity
{
    [SooColumn(Name = "line_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? LineId { get; set; }

    [SooColumn(Name = "bill_id", Tag = "sail.id")]
    public Guid? BillId { get; set; }

    [SooColumn(Name = "item_id", Tag = "sail.id")]
    public Guid? ItemId { get; set; }

    [SooColumn(Name = "item_name", Length = 200)]
    public string ItemName { get; set; } = "";

    [SooColumn(Name = "qty")]
    public decimal Qty { get; set; }

    [SooColumn(Name = "price")]
    public decimal Price { get; set; }

    [SooColumn(Name = "amount")]
    public decimal Amount { get; set; }

    [SooColumn(Name = "wh_name", Length = 128)]
    public string WhName { get; set; } = "";

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "sort_no")]
    public int SortNo { get; set; }
}

public static class ErpBillKinds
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
            [Po] = ("ErpPo", "采购订单"),
            [Pin] = ("ErpPin", "采购入库"),
            [Prt] = ("ErpPr", "采购退货"),
            [So] = ("ErpSo", "销售订单"),
            [Sout] = ("ErpSout", "销售出库"),
            [Srt] = ("ErpSr", "销售退货"),
            [Xin] = ("ErpXin", "其它入库"),
            [Xout] = ("ErpXout", "其它出库"),
            [Xmove] = ("ErpMove", "调拨"),
            [Xcheck] = ("ErpCheck", "盘点"),
            [Pay] = ("ErpPay", "付款单"),
            [Collect] = ("ErpCollect", "收款单"),
        };

    public static string FormCodeOf(string kind)
        => Catalog.TryGetValue(kind, out var x) ? x.FormCode : "";

    public static string TitleOf(string kind)
        => Catalog.TryGetValue(kind, out var x) ? x.Title : kind;
}
