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
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.data;

/// <summary>
/// 流程变量<strong>定义</strong>业务门面（表 <c>sf_variable</c>）：按流程/版本/活动维护设计期变量元数据。
/// 与运行期实例变量 <see cref="IProcessVariableManager"/> 分离。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="IVariableDefinitionStorage"/>。
/// </summary>
public interface IVariableManager
{
    IList<VariableEntity> GetList(string processId, string version, string activityId);

    VariableEntity GetById(string id);

    string Insert(VariableEntity entity);

    string Insert(SQLBuilder kit, VariableEntity entity);

    void Update(VariableEntity entity);

    void Update(SQLBuilder kit, VariableEntity entity);

    void Delete(string id);

    void Delete(SQLBuilder kit, string id);

    void DeleteByProcessActivity(string processId, string version, string activityId);

    void SaveList(string processId, string version, string activityId, IList<VariableEntity> list);

    void SaveList(SQLBuilder kit, string processId, string version, string activityId, IList<VariableEntity> list);
}
