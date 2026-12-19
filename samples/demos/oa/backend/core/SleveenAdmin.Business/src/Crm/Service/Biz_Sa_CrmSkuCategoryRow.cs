using mooSQL.data;
using SleveenAdmin.Business.Crm.DBLayer;
namespace SleveenAdmin.Business.Crm.Service;
[SooTable(Name = "Sa_CrmSkuCategory", Alias = "mtb", Type = DBTableType.Select)]
public class BizSaCrmSkuCategoryRow : Sa_CrmSkuCategory
{
    /// <summary>上级分类名称，仅列表/选择器展示。</summary>
    public string? ParentName { get; set; }
}
