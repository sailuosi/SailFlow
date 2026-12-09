using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 流程变量<strong>定义</strong>表纯库（<c>sf_variable</c>；kit 首参）。
    /// 与运行时 <see cref="IProcessVariableStorage"/>（实例变量）不同。
    /// </summary>
    public interface IVariableDefinitionStorage
    {
        /// <summary>按流程、版本与活动列变量定义，按排序号。</summary>
        IList<VariableEntity> ListByActivity(
            SQLBuilder kit,
            string processId,
            string version,
            string activityId);

        /// <summary>按主键读取变量定义。</summary>
        VariableEntity GetById(SQLBuilder kit, string variableId);

        /// <summary>插入变量定义，返回主键。</summary>
        string Insert(SQLBuilder kit, VariableEntity entity);

        /// <summary>整行更新变量定义。</summary>
        void Update(SQLBuilder kit, VariableEntity entity);

        /// <summary>按主键删除变量定义。</summary>
        void DeleteById(SQLBuilder kit, string variableId);

        /// <summary>按流程、版本与活动删除变量定义。</summary>
        void DeleteByProcessActivity(
            SQLBuilder kit,
            string processId,
            string version,
            string activityId);
    }
}
