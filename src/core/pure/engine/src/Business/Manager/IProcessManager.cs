using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.assignee;
using sailflow.utils;
using sailflow.hooks;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.data;

/// <summary>
/// 流程<strong>定义</strong>元数据业务门面：按 Id/版本/启用中定义查询与维护（非运行实例）。
/// 不含 XPDL 文件体读写（见 <see cref="IXPDLStorage"/>）；抛业务异常留本层。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IProcessDefinitionStorage"/>。
/// </summary>
public interface IProcessManager
{
    /// <summary>按主键取流程定义（自开连接）。</summary>
    ProcessEntity GetById(string id);

    /// <summary>按主键取流程定义（共用事务 kit）。</summary>
    ProcessEntity GetById(SQLBuilder kit, string id);

    /// <summary>按流程与版本取定义；找不到时是否抛错由参数决定（自开连接）。</summary>
    ProcessEntity GetByVersion(string processId, string version, bool throwException = true);

    /// <summary>按流程与版本取定义；找不到时是否抛错由参数决定（共用事务 kit）。</summary>
    ProcessEntity GetByVersion(SQLBuilder kit, string processId, string version, bool throwException = true);

    /// <summary>取当前启用版本的流程定义；找不到默认不抛错（自开连接）。</summary>
    ProcessEntity GetVersionUsing(string processId, bool isNotThrownException = true);

    /// <summary>取当前启用版本的流程定义；参数为真时找不到不抛错（共用事务 kit）。</summary>
    ProcessEntity GetVersionUsing(SQLBuilder kit, string processId, bool isNotThrownException);

    /// <summary>按名称与版本取流程定义，版本空则按 1（自开连接）。</summary>
    ProcessEntity GetByName(string processName, string version = null);

    /// <summary>按编码与版本取流程定义，版本空则按 1（自开连接）。</summary>
    ProcessEntity GetByCode(string processCode, string version = null);

    /// <summary>按流程与版本取定义，没有则空，多于一条则抛出（共用事务 kit）。</summary>
    ProcessEntity GetByVersionInternal(SQLBuilder kit, string processId, string version);

    /// <summary>按消息主题取流程定义（自开连接）。</summary>
    ProcessEntity GetByMessage(string topic);

    /// <summary>按应用类型取唯一流程定义（自开连接）。</summary>
    ProcessEntity GetSingleByAppType(string appType);

    /// <summary>按应用类型取唯一流程定义（共用事务 kit）。</summary>
    ProcessEntity GetSingleByAppType(SQLBuilder kit, string appType);

    /// <summary>取全部流程定义（自开连接）。</summary>
    List<ProcessEntity> GetAll();

    /// <summary>插入流程定义，返回主键（自开连接）。</summary>
    string Insert(ProcessEntity entity);

    /// <summary>插入流程定义，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, ProcessEntity entity);

    /// <summary>更新流程定义（自开连接）。</summary>
    void Update(ProcessEntity entity);

    /// <summary>更新流程定义（共用事务 kit）。</summary>
    void Update(SQLBuilder kit, ProcessEntity entity);

    /// <summary>更新某版本流程定义的启用状态（自开连接）。</summary>
    void UpdateUsingState(string processId, string version, byte usingState);

    /// <summary>复制为新版本；包流程同时升级泳道（自开连接）。</summary>
    string Upgrade(string processId, string version, string newVersion);

    /// <summary>升级包内泳道流程定义（共用事务 kit）。</summary>
    void UpgradePoolProcess(SQLBuilder kit, string originProcessId, string newProcessId, string newVersion);

    /// <summary>按主键删除流程定义（自开连接）。</summary>
    void Delete(string id);

    /// <summary>按流程与版本删除定义（自开连接）。</summary>
    void Delete(string processId, string version);

    /// <summary>删除该流程全部版本定义（共用事务 kit）。</summary>
    void Delete(SQLBuilder kit, string processId);

    /// <summary>删除该版本定义；包流程连同泳道一起删（自开连接）。</summary>
    void DeleteProcess(string processId, string version);

    /// <summary>新建流程定义，缺省版本为 1 且启用（自开连接）。</summary>
    string CreateProcess(ProcessEntity entity);

    /// <summary>由 XML 新建单流程定义并返回文件实体（自开连接）。</summary>
    ProcessFileEntity CreateProcessByXML(string xmlContent);

    /// <summary>保存流程文件：无协作节点存单流程，有则含泳道（自开连接）。</summary>
    void SaveProcessFile(ProcessFileEntity entity);

    /// <summary>保存单流程 XML 定义（自开连接）。</summary>
    void SaveProcessFileSingle(ProcessFileEntity entity);

    /// <summary>保存含泳道的流程 XML（自开连接）。</summary>
    void SaveProcessFileWithPool(ProcessFileEntity entity, XmlDocument xmlDoc, XmlNode xmlNodeCollaboration);

    /// <summary>按定义上的定时边界回写流程定时类型（自开连接）。</summary>
    void SetProcessTimerType(string processId, string version);

    /// <summary>导入 XML 并生成流程定义（自开连接）。</summary>
    void ImportProcess(string xmlContent);

    /// <summary>读取流程定义 XML 文件（自开连接）。</summary>
    ProcessFileEntity GetProcessFile(string processId, string version, IXPDLStorage extStorage = null);

    /// <summary>同事务读取流程定义 XML（共用事务 kit）。</summary>
    ProcessFileEntity GetProcessFile(SQLBuilder kit, string processId, string version, IXPDLStorage extStorage = null);

    /// <summary>按主键读取流程定义 XML（自开连接）。</summary>
    ProcessFileEntity GetProcessFileById(string id, IXPDLStorage extStorage = null);

    /// <summary>读取流程定义的 XML 文档（自开连接）。</summary>
    XmlDocument GetProcessXmlDocument(string processId, string version, IXPDLStorage extStorage = null);
}
