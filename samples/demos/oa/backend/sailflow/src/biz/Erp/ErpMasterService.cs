using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Biz.Erp;

[Scoped]
public sealed class ErpMasterService(SailClient sail)
{
    public List<ErpVendorEntity> ListVendors()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpVendorEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<ErpCustomerEntity> ListCustomers()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpCustomerEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<ErpWarehouseEntity> ListWarehouses()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpWarehouseEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<ErpItemEntity> ListItems()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpItemEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public List<ErpAccountEntity> ListAccounts()
    {
        var clip = sail.UseRunSQL().useClip();
        clip.from<ErpAccountEntity>(out var t).orderByDesc(() => t.CreatedAt);
        return clip.select(t).top(100).queryList()?.ToList() ?? new();
    }

    public ErpVendorEntity SaveVendor(ErpVendorEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<ErpVendorEntity>();
        if (row.VendorId == null || row.VendorId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public ErpCustomerEntity SaveCustomer(ErpCustomerEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<ErpCustomerEntity>();
        if (row.CustomerId == null || row.CustomerId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public ErpWarehouseEntity SaveWarehouse(ErpWarehouseEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<ErpWarehouseEntity>();
        if (row.WhId == null || row.WhId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public ErpItemEntity SaveItem(ErpItemEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<ErpItemEntity>();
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

    public ErpAccountEntity SaveAccount(ErpAccountEntity row)
    {
        var repo = sail.UseRunSQL().useRepo<ErpAccountEntity>();
        if (row.AccountId == null || row.AccountId == Guid.Empty)
        {
            row.CreatedAt = DateTime.Now;
            repo.Insert(row);
        }
        else repo.Update(row);
        return row;
    }

    public bool DeleteVendor(string id) => Delete<ErpVendorEntity>(id);
    public bool DeleteCustomer(string id) => Delete<ErpCustomerEntity>(id);
    public bool DeleteWarehouse(string id) => Delete<ErpWarehouseEntity>(id);
    public bool DeleteItem(string id) => Delete<ErpItemEntity>(id);
    public bool DeleteAccount(string id) => Delete<ErpAccountEntity>(id);

    public void EnsureSeed()
    {
        if (ListVendors().Count == 0)
            SaveVendor(new ErpVendorEntity { VendorName = "华信供应", Contact = "张工" });
        if (ListCustomers().Count == 0)
            SaveCustomer(new ErpCustomerEntity { CustomerName = "远航客户", Contact = "李总" });
        if (ListWarehouses().Count == 0)
            SaveWarehouse(new ErpWarehouseEntity { WhName = "主仓", WhCode = "WH01" });
        if (ListItems().Count == 0)
            SaveItem(new ErpItemEntity { ItemCode = "SKU-001", ItemName = "演示物料", Uom = "件" });
        if (ListAccounts().Count == 0)
            SaveAccount(new ErpAccountEntity { AccountName = "基本户" });
    }

    bool Delete<T>(string id) where T : class, new()
    {
        if (!Guid.TryParse(id, out var gid)) return false;
        var repo = sail.UseRunSQL().useRepo<T>();
        var row = repo.GetById(gid);
        if (row == null) return false;
        repo.Delete(row);
        return true;
    }
}
