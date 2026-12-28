using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>裂变群表纯库交互。群表首版单表。</summary>
    public interface IFissionCohortStorage
    {
        /// <summary>按主键读取。</summary>
        FissionCohortEntity GetById(SQLBuilder kit, string cohortId);

        /// <summary>插入并返回主键。</summary>
        string Insert(SQLBuilder kit, FissionCohortEntity entity);

        /// <summary>整行更新。</summary>
        void Update(SQLBuilder kit, FissionCohortEntity entity);

        /// <summary>按批次实例列出群。</summary>
        IList<FissionCohortEntity> ListByProcessInstance(SQLBuilder kit, string processInstanceId);

        /// <summary>按活动实例取群。</summary>
        FissionCohortEntity GetByActivityInstance(SQLBuilder kit, string activityInstanceId);
    }
}
