using mooSQL.data;
using SleveenAdmin.Business.Erp.DBLayer;

namespace SleveenAdmin.Business.Erp.Service;

/// <summary>查询/序列化行（Alias=mtb）。</summary>
[SooTable(Name = ErpSchema.TableCategory, Alias = "mtb", Type = DBTableType.Select)]
public class BizSaErpCategoryRow : Sa_ErpCategory
{
}
