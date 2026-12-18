using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 流程<strong>定义</strong>元数据表纯库（<c>ProcessEntity</c>；kit 首参）。
    /// 不含 XPDL 文件侧（见 <c>IXPDLStorage</c>）；抛业务异常留 Manager。
    /// </summary>
    public interface IProcessDefinitionStorage
    {
        /// <summary>按定义行主键读取。</summary>
        ProcessEntity GetById(SQLBuilder kit, string processDefId);

        /// <summary>按流程设计键与版本列出。</summary>
        IList<ProcessEntity> ListByProcessIdVersion(SQLBuilder kit, string processId, string version);

        /// <summary>按流程设计键与状态列出。</summary>
        IList<ProcessEntity> ListByProcessIdStatus(SQLBuilder kit, string processId, byte status);

        /// <summary>按名称列出；<paramref name="version"/> 非空时再按版本过滤。</summary>
        IList<ProcessEntity> ListByName(SQLBuilder kit, string processName, string version);

        /// <summary>按编码列出；<paramref name="version"/> 非空时再按版本过滤。</summary>
        IList<ProcessEntity> ListByCode(SQLBuilder kit, string processCode, string version);

        /// <summary>StartType=Message 且 StartExpression=topic。</summary>
        IList<ProcessEntity> ListByMessage(SQLBuilder kit, string topic);

        /// <summary>按应用类型列出。</summary>
        IList<ProcessEntity> ListByAppType(SQLBuilder kit, string appType);

        /// <summary>列出全部流程定义。</summary>
        IList<ProcessEntity> GetAll(SQLBuilder kit);

        /// <summary>按包主键列出子流程。</summary>
        IList<ProcessEntity> ListByPackageId(SQLBuilder kit, string packageId);

        /// <summary>按包主键列出 PackageType=Pool 的泳道流程。</summary>
        IList<ProcessEntity> ListPoolsByPackageId(SQLBuilder kit, string packageId);

        /// <summary>插入流程定义，返回主键。</summary>
        string Insert(SQLBuilder kit, ProcessEntity entity);

        /// <summary>整行更新流程定义。</summary>
        void Update(SQLBuilder kit, ProcessEntity entity);

        /// <summary>仅更新启用状态 Status。</summary>
        int UpdateStatus(SQLBuilder kit, string processDefId, byte status);

        /// <summary>按定义行主键删除。</summary>
        void DeleteById(SQLBuilder kit, string processDefId);

        /// <summary>按实体删除。</summary>
        void Delete(SQLBuilder kit, ProcessEntity entity);

        /// <summary>按流程设计键删除全部版本。</summary>
        void DeleteByProcessId(SQLBuilder kit, string processId);

        /// <summary>按流程设计键与版本删除。</summary>
        void DeleteByProcessIdVersion(SQLBuilder kit, string processId, string version);

        /// <summary>删除 PackageId 下全部子行（DeleteProcess 包级清理）。</summary>
        void DeleteByPackageId(SQLBuilder kit, string packageId);

        /// <summary>删除 PackageId 下 PackageType=Pool 的泳道流程。</summary>
        void DeletePoolsByPackageId(SQLBuilder kit, string packageId);

        /// <summary>按包主键与给定定义行主键删除。</summary>
        void DeletePoolsByPackageIdAndDefIds(
            SQLBuilder kit,
            string packageId,
            IList<string> processDefIds);

        /// <summary>按 PackageId 批量更新子流程 Status（主包流程状态联动）。</summary>
        void UpdateStatusByPackageId(SQLBuilder kit, string packageProcessDefId, byte status);
    }
}
