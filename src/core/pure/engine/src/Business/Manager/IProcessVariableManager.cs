using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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
using sailflow.events;
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.data;

/// <summary>
/// 流程<strong>实例变量</strong>业务门面：按实例读写运行期变量（可热表白名单分表）。
/// 与设计期变量定义 <see cref="IVariableManager"/> 不同；物理表名由 Router 解析后传入 Storage。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IProcessVariableStorage"/>。
/// </summary>
public interface IProcessVariableManager
{
    /// <summary>按主键取运行期变量（自开连接）。</summary>
    ProcessVariableEntity GetVariableById(string processId, string variableId);

    /// <summary>按主键取运行期变量（共用事务 kit）。</summary>
    ProcessVariableEntity GetVariableById(SQLBuilder kit, string processId, string variableId);

    /// <summary>按作用域取值：活动域读当前节点令牌，否则读流程实例（共用事务 kit）。</summary>
    string GetVariable( SQLBuilder kit, ProcessVariableScopeEnum variableType, string name, EventContext eventContext);

    /// <summary>先读节点令牌变量，没有再读流程实例变量（共用事务 kit）。</summary>
    string GetVariableByScopePriority(SQLBuilder kit, string name, EventContext eventContext);

    /// <summary>把该办理待办所在节点的变量补进条件表，已有键不覆盖（共用事务 kit）。</summary>
    IDictionary<string, string> GetVariableByTask( SQLBuilder kit, TaskViewEntity taskView, IDictionary<string, string> condition);

    /// <summary>取流程实例的全部运行期变量（自开连接）。</summary>
    IList<ProcessVariableEntity> GetVariableList(string processInstanceId);

    /// <summary>取流程实例的全部运行期变量（共用事务 kit）。</summary>
    IList<ProcessVariableEntity> GetVariableList(SQLBuilder kit, string processInstanceId);

    /// <summary>取该节点令牌上的运行期变量（共用事务 kit）。</summary>
    IList<ProcessVariableEntity> GetVariableList( SQLBuilder kit, string processInstanceId, string activityInstanceId);

    /// <summary>按查询条件取一条运行期变量（自开连接）。</summary>
    ProcessVariableEntity GetVariableEntity(ProcessVariableQuery query);

    /// <summary>按查询条件取一条运行期变量（共用事务 kit）。</summary>
    ProcessVariableEntity GetVariableEntity(SQLBuilder kit, ProcessVariableQuery query);

    /// <summary>按名称取流程实例作用域变量（共用事务 kit）。</summary>
    ProcessVariableEntity GetVariableByProcess(SQLBuilder kit, string processInstanceId, string name);

    /// <summary>按名称取节点令牌作用域变量（共用事务 kit）。</summary>
    ProcessVariableEntity GetVariableByActivity( SQLBuilder kit, string processInstanceId, string activityInstanceId, string name);

    /// <summary>按名称列表取节点令牌作用域变量（共用事务 kit）。</summary>
    IList<ProcessVariableEntity> GetVariableListByActivity( SQLBuilder kit, string processInstanceId, string activityInstanceId, IList<string> variableNameList);

    /// <summary>同范围同名则更新，否则插入，返回主键（自开连接）。</summary>
    string SaveVariable(ProcessVariableEntity entity);

    /// <summary>同范围同名则更新，否则插入，返回主键（共用事务 kit）。</summary>
    string SaveVariable(SQLBuilder kit, ProcessVariableEntity entity);

    /// <summary>用流程实例变量代入表达式并求值是否成立（自开连接）。</summary>
    bool ValidateProcessVariable(string processInstanceId, string expression);

    /// <summary>用流程实例变量代入表达式并求值是否成立（共用事务 kit）。</summary>
    bool ValidateProcessVariable(SQLBuilder kit, string processInstanceId, string expression);

    /// <summary>按主键删除运行期变量（自开连接）。</summary>
    void DeleteVariable(string processId, string variableId);

    /// <summary>按主键删除运行期变量（共用事务 kit）。</summary>
    void DeleteVariable(SQLBuilder kit, string processId, string variableId);
}
