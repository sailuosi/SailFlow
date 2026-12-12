using mooSQL.data;
using SleveenAdmin.Business.Erp.DBLayer;

namespace SleveenAdmin.Business.Erp.Service;

/// <summary>查询/序列化行（Alias=mtb）。</summary>
[SooTable(Name = ErpSchema.TableUnit, Alias = "mtb", Type = DBTableType.Select)]
public class BizSaErpUnitRow : Sa_ErpUnit
{
}
