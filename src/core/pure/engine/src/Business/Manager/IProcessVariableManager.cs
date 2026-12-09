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
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="IProcessVariableStorage"/>。
/// </summary>
public interface IProcessVariableManager
{
    ProcessVariableEntity GetVariableById(string processId, string variableId);

    ProcessVariableEntity GetVariableById(SQLBuilder kit, string processId, string variableId);

    string GetVariable( SQLBuilder kit, ProcessVariableScopeEnum variableType, string name, EventContext eventContext);

    string GetVariableByScopePriority(SQLBuilder kit, string name, EventContext eventContext);

    IDictionary<string, string> GetVariableByTask( SQLBuilder kit, TaskViewEntity taskView, IDictionary<string, string> condition);

    IList<ProcessVariableEntity> GetVariableList(string processInstanceId);

    IList<ProcessVariableEntity> GetVariableList(SQLBuilder kit, string processInstanceId);

    IList<ProcessVariableEntity> GetVariableList( SQLBuilder kit, string processInstanceId, string activityInstanceId);

    ProcessVariableEntity GetVariableEntity(ProcessVariableQuery query);

    ProcessVariableEntity GetVariableEntity(SQLBuilder kit, ProcessVariableQuery query);

    ProcessVariableEntity GetVariableByProcess(SQLBuilder kit, string processInstanceId, string name);

    ProcessVariableEntity GetVariableByActivity( SQLBuilder kit, string processInstanceId, string activityInstanceId, string name);

    IList<ProcessVariableEntity> GetVariableListByActivity( SQLBuilder kit, string processInstanceId, string activityInstanceId, IList<string> variableNameList);

    string SaveVariable(ProcessVariableEntity entity);

    string SaveVariable(SQLBuilder kit, ProcessVariableEntity entity);

    bool ValidateProcessVariable(string processInstanceId, string expression);

    bool ValidateProcessVariable(SQLBuilder kit, string processInstanceId, string expression);

    void DeleteVariable(string processId, string variableId);

    void DeleteVariable(SQLBuilder kit, string processId, string variableId);
}
