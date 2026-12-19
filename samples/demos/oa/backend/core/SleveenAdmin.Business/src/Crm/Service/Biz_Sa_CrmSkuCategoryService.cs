using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Foundation.Models;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmSkuCategoryService : BizServiceBase<BizSaCrmSkuCategoryRow>
{
    public override string BizName => "Biz_Sa_CrmSkuCategory";
    protected override string TableName => "Sa_CrmSkuCategory";
    protected override string OidColumn => "Sa_CrmSkuCategoryOID";
    protected override string DefaultOrderBy => "mtb.CategoryName";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.CategoryName"], input.Keyword.Trim());
    }

    public override PagedResult<BizSaCrmSkuCategoryRow> LoadPageList(BizQueryInput input)
    {
        var kit = Db.useSQL();
        kit.select("mtb.*").from($"{TableName} as mtb");
        WhenQueryWhere(kit, input);
        var rows = Db.toList<BizSaCrmSkuCategoryRow>(kit.orderBy(DefaultOrderBy).query());
        FillParentNames(rows);
        return PagedResult<BizSaCrmSkuCategoryRow>.Create(rows, 1, Math.Max(rows.Count, 1), rows.Count);
    }

    public override BizSaCrmSkuCategoryRow? LoadRowById(Guid id)
    {
        var row = base.LoadRowById(id);
        if (row != null) FillParentNames([row]);
        return row;
    }

    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmSkuCategoryOID as id, mtb.CategoryName as code, mtb.CategoryName as name")
            .from("Sa_CrmSkuCategory as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.CategoryName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

    public List<BizSaCrmSkuCategoryRow> LoadSelector(string? keyword, int top = 50, Guid? excludeOid = null)
    {
        if (top <= 0) top = 50;
        if (top > 500) top = 500;
        var kit = Db.useSQL();
        kit.select("mtb.Sa_CrmSkuCategoryOID, mtb.CategoryName, mtb.ParentOID")
            .from("Sa_CrmSkuCategory as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0);
        if (!string.IsNullOrWhiteSpace(keyword))
            kit.whereLikes(["mtb.CategoryName"], keyword.Trim());
        var rows = Db.toList<BizSaCrmSkuCategoryRow>(kit.orderBy("mtb.CategoryName").top(top).query());
        if (excludeOid is Guid skip && skip != Guid.Empty)
        {
            var blocked = CollectSelfAndDescendants(skip);
            rows = rows.Where(r => r.Sa_CrmSkuCategoryOID is not Guid id || !blocked.Contains(id)).ToList();
        }
        FillParentNames(rows);
        return rows;
    }

    protected override void OnBeforeSave(BizSaCrmSkuCategoryRow row)
    {
        if (row.ParentOID == Guid.Empty) row.ParentOID = null;
        var parent = row.ParentOID;
        if (parent is null) return;
        var self = row.Sa_CrmSkuCategoryOID ?? Guid.Empty;
        if (self != Guid.Empty && parent == self)
            throw new InvalidOperationException("上级分类不能选择自己");
        if (self != Guid.Empty && CollectSelfAndDescendants(self).Contains(parent.Value))
            throw new InvalidOperationException("上级分类不能选择自己的下级");
        if (LoadRowById(parent.Value) is null)
            throw new InvalidOperationException("上级分类不存在");
    }

    protected override void OnBeforeDelete(Guid id)
    {
        var hasChild = LoadAllCategories().Any(r => r.ParentOID == id);
        if (hasChild)
            throw new InvalidOperationException("请先删除下级分类");
    }

    void FillParentNames(IEnumerable<BizSaCrmSkuCategoryRow> rows)
    {
        var list = rows as IList<BizSaCrmSkuCategoryRow> ?? rows.ToList();
        if (list.Count == 0) return;
        var names = LoadAllCategories().ToDictionary(
            r => r.Sa_CrmSkuCategoryOID ?? Guid.Empty,
            r => r.CategoryName ?? "");
        foreach (var row in list)
        {
            if (row.ParentOID is Guid pid && pid != Guid.Empty && names.TryGetValue(pid, out var name))
                row.ParentName = name;
            else
                row.ParentName = null;
        }
    }

    HashSet<Guid> CollectSelfAndDescendants(Guid root)
    {
        var all = LoadAllCategories();
        var children = all
            .Where(r => r.ParentOID is Guid p && p != Guid.Empty && r.Sa_CrmSkuCategoryOID is Guid)
            .GroupBy(r => r.ParentOID!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Sa_CrmSkuCategoryOID!.Value).ToList());
        var set = new HashSet<Guid> { root };
        var stack = new Stack<Guid>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var id = stack.Pop();
            if (!children.TryGetValue(id, out var kids)) continue;
            foreach (var kid in kids)
            {
                if (set.Add(kid)) stack.Push(kid);
            }
        }
        return set;
    }

    List<BizSaCrmSkuCategoryRow> LoadAllCategories()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmSkuCategoryOID, mtb.CategoryName, mtb.ParentOID")
            .from("Sa_CrmSkuCategory as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .query();
        return Db.toList<BizSaCrmSkuCategoryRow>(dt);
    }
}
