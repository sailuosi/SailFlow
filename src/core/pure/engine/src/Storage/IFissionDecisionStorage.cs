using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>裂变决策史纯库交互。P0 与明细同一默认表路由。</summary>
    public interface IFissionDecisionStorage
    {
        /// <summary>插入并返回主键。</summary>
        string Insert(SQLBuilder kit, FissionDecisionEntity entity, string physicalTable = null);

        /// <summary>按明细列出决策史。</summary>
        IList<FissionDecisionEntity> ListByItem(SQLBuilder kit, string itemId, string physicalTable = null);

        /// <summary>按批次实例列出决策史。</summary>
        IList<FissionDecisionEntity> ListByProcessInstance(SQLBuilder kit, string processInstanceId, string physicalTable = null);
    }
}
