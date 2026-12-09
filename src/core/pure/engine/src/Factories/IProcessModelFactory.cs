using mooSQL.data;
using sailflow.utils;
using sailflow.data;
using sailflow.xml;

namespace sailflow.factory;
/// <summary>
/// A · ProcessModel 工厂槽：每 Client 一套；缓存属本实例。
/// 在途 B 沿用创建时模型引用；失效只影响之后的 Create。
/// </summary>
public interface IProcessModelFactory
{
    /// <summary>按 Client.Config 创建外部 XPDL 存储（无配置则 null）。</summary>
    IXPDLStorage CreateXpdlStorage();

    /// <summary>按定义实体创建/取缓存模型。</summary>
    IProcessModel CreateByProcess(ProcessEntity entity);

    /// <summary>按流程设计键与版本创建/取缓存模型。</summary>
    IProcessModel CreateByProcess(string processId, string version);

    /// <summary>按流程设计键与版本创建/取缓存模型（带 kit）。</summary>
    IProcessModel CreateByProcess(SQLBuilder kit, string processId, string version);

    /// <summary>按流程实例解析其发布快照模型。</summary>
    IProcessModel CreateByProcessInstance(ProcessInstanceEntity processInstance);

    /// <summary>按流程实例解析其发布快照模型（带 kit）。</summary>
    IProcessModel CreateByProcessInstance(SQLBuilder kit, ProcessInstanceEntity processInstance);

    /// <summary>按待办视图解析所属流程模型。</summary>
    IProcessModel CreateByTask(TaskViewEntity taskView);

    /// <summary>按待办视图解析所属流程模型（带 kit）。</summary>
    IProcessModel CreateByTask(SQLBuilder kit, TaskViewEntity taskView);

    /// <summary>按子流程节点定义创建子流程模型。</summary>
    IProcessModel CreateSubByNode(SQLBuilder kit, SubProcessNode subProcessNode);

    /// <summary>清除指定流程版本缓存（不影响在途 B 已持有的引用）。</summary>
    void ClearCache(string processId, string version);

    /// <summary>清除本 Client 全部模型缓存。</summary>
    void ClearAllCache();

    /// <summary>使指定流程版本缓存失效。</summary>
    void Invalidate(string processId, string version);

    /// <summary>引擎内部：网关下一步调度。</summary>
    internal NextActivityScheduleBase CreateActivityScheduleGateway(
        IProcessModel processModel,
        GatewaySplitJoinTypeEnum splitJoinType,
        string activityInstanceId = null);
}
