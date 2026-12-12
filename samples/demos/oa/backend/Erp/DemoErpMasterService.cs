using System.Linq;
using mooSQL.data;
using sailflow.hosting;

namespace sailflow.demo.oa.Erp;

public sealed class DemoErpMasterService(SailClient sail)
{
    public List<DemoErpVendorEntity> ListVendors()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoErpVendorEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<DemoErpCustomerEntity> ListCustomers()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoErpCustomerEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<DemoErpWarehouseEntity> ListWarehouses()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoErpWarehouseEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<DemoErpItemEntity> ListItems()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoErpItemEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<DemoErpAccountEntity> ListAccounts()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<DemoErpAccountEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public DemoErpVendorEntity SaveVendor(DemoErpVendorEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoErpVendorEntity>();
        if (row.VendorId == null || row.VendorId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public DemoErpCustomerEntity SaveCustomer(DemoErpCustomerEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoErpCustomerEntity>();
        if (row.CustomerId == null || row.CustomerId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public DemoErpWarehouseEntity SaveWarehouse(DemoErpWarehouseEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoErpWarehouseEntity>();
        if (row.WhId == null || row.WhId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public DemoErpItemEntity SaveItem(DemoErpItemEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoErpItemEntity>();
        if (row.ItemId == null || row.ItemId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            if (string.IsNullOrWhiteSpace(row.ItemCode))
                row.ItemCode = "I" + DateTime.Now.ToString("HHmmss");
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public DemoErpAccountEntity SaveAccount(DemoErpAccountEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<DemoErpAccountEntity>();
        if (row.AccountId == null || row.AccountId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public void EnsureSeed()
    {
        if (ListVendors().Count == 0)
            SaveVendor(new DemoErpVendorEntity { VendorName = "华信供应", Contact = "张工" });
        if (ListCustomers().Count == 0)
            SaveCustomer(new DemoErpCustomerEntity { CustomerName = "远航客户", Contact = "李总" });
        if (ListWarehouses().Count == 0)
            SaveWarehouse(new DemoErpWarehouseEntity { WhName = "主仓" });
        if (ListItems().Count == 0)
            SaveItem(new DemoErpItemEntity { ItemCode = "SKU-001", ItemName = "演示物料", Uom = "件" });
        if (ListAccounts().Count == 0)
            SaveAccount(new DemoErpAccountEntity { AccountName = "基本户" });
    }
}
