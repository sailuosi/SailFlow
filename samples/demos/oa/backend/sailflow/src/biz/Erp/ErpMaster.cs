using mooSQL.data;

namespace SleveenAdmin.Sailflow.Biz.Erp;

[SooTable(Name = "erp_vendor", Caption = "供应商", Type = DBTableType.Table)]
public class ErpVendorEntity
{
    [SooColumn(Name = "vendor_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? VendorId { get; set; }

    [SooColumn(Name = "vendor_name", Length = 200)]
    public string VendorName { get; set; } = "";

    [SooColumn(Name = "contact", Length = 64)]
    public string Contact { get; set; } = "";

    [SooColumn(Name = "mobile", Length = 32)]
    public string Mobile { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "erp_customer", Caption = "ERP客户", Type = DBTableType.Table)]
public class ErpCustomerEntity
{
    [SooColumn(Name = "customer_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? CustomerId { get; set; }

    [SooColumn(Name = "customer_name", Length = 200)]
    public string CustomerName { get; set; } = "";

    [SooColumn(Name = "contact", Length = 64)]
    public string Contact { get; set; } = "";

    [SooColumn(Name = "mobile", Length = 32)]
    public string Mobile { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "erp_warehouse", Caption = "仓库", Type = DBTableType.Table)]
public class ErpWarehouseEntity
{
    [SooColumn(Name = "wh_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? WhId { get; set; }

    [SooColumn(Name = "wh_name", Length = 128)]
    public string WhName { get; set; } = "";

    [SooColumn(Name = "wh_code", Length = 32)]
    public string WhCode { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "erp_item", Caption = "物料", Type = DBTableType.Table)]
public class ErpItemEntity
{
    [SooColumn(Name = "item_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? ItemId { get; set; }

    [SooColumn(Name = "item_code", Length = 64)]
    public string ItemCode { get; set; } = "";

    [SooColumn(Name = "item_name", Length = 200)]
    public string ItemName { get; set; } = "";

    [SooColumn(Name = "uom", Length = 16)]
    public string Uom { get; set; } = "件";

    [SooColumn(Name = "price")]
    public decimal Price { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "erp_account", Caption = "结算账户", Type = DBTableType.Table)]
public class ErpAccountEntity
{
    [SooColumn(Name = "account_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

    [SooColumn(Name = "account_name", Length = 128)]
    public string AccountName { get; set; } = "";

    [SooColumn(Name = "account_no", Length = 64)]
    public string AccountNo { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
