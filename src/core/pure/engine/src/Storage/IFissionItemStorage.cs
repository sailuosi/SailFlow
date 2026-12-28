using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>裂变明细表纯库交互。物理表名由 Manager/Router 解析后传入。</summary>
    public interface IFissionItemStorage
    {
        /// <summary>按主键读取；physicalTable 空则默认表。</summary>
        FissionItemEntity GetById(SQLBuilder kit, string itemId, string physicalTable = null);

        /// <summary>插入并返回主键。</summary>
        string Insert(SQLBuilder kit, FissionItemEntity entity, string physicalTable = null);

        /// <summary>整行更新。</summary>
        void Update(SQLBuilder kit, FissionItemEntity entity, string physicalTable = null);

        /// <summary>按批次实例列出明细。</summary>
        IList<FissionItemEntity> ListByProcessInstance(SQLBuilder kit, string processInstanceId, string physicalTable = null);

        /// <summary>按群列出明细。</summary>
        IList<FissionItemEntity> ListByCohort(SQLBuilder kit, string cohortId, string physicalTable = null);
    }
}
