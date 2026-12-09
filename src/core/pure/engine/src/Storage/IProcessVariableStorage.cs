using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 流程变量表纯库交互（kit 首参、无状态）。
    /// 物理表名由 Manager/Router 解析后传入，Storage 不持分片策略。
    /// </summary>
    public interface IProcessVariableStorage
    {
        /// <summary>从指定物理表按主键读取变量。</summary>
        ProcessVariableEntity GetById(SQLBuilder kit, string physicalTable, string variableId);

        /// <summary>插入变量行并返回主键；<paramref name="physicalTable"/> 为空时用默认表。</summary>
        string Insert(SQLBuilder kit, ProcessVariableEntity entity, string physicalTable = null);

        /// <summary>整行更新变量；<paramref name="physicalTable"/> 为空时用默认表。</summary>
        void Update(SQLBuilder kit, ProcessVariableEntity entity, string physicalTable = null);

        /// <summary>从指定物理表按主键删除。</summary>
        void DeleteById(SQLBuilder kit, string physicalTable, string variableId);

        /// <summary>从指定物理表按流程实例删除全部变量。</summary>
        void DeleteByProcessInstance(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>从指定物理表按流程实例列出变量，按活动排序。</summary>
        IList<ProcessVariableEntity> ListByProcessInstance(
            SQLBuilder kit,
            string physicalTable,
            string processInstanceId);

        /// <summary>从指定物理表按流程实例与活动实例列出变量。</summary>
        IList<ProcessVariableEntity> ListByActivityInstance(
            SQLBuilder kit,
            string physicalTable,
            string processInstanceId,
            string activityInstanceId);

        /// <summary>从指定物理表按流程作用域与名称列出变量。</summary>
        IList<ProcessVariableEntity> ListByProcessScopeName(
            SQLBuilder kit,
            string physicalTable,
            string processInstanceId,
            string name);

        /// <summary>从指定物理表按活动作用域、活动实例与名称列出变量。</summary>
        IList<ProcessVariableEntity> ListByActivityScopeName(
            SQLBuilder kit,
            string physicalTable,
            string processInstanceId,
            string activityInstanceId,
            string name);

        /// <summary>从指定物理表按活动作用域、活动实例与名称集合列出变量。</summary>
        IList<ProcessVariableEntity> ListByActivityScopeNames(
            SQLBuilder kit,
            string physicalTable,
            string processInstanceId,
            string activityInstanceId,
            IList<string> names);
    }
}
