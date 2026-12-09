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
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IVariableDefinitionStorage"/>。
/// </summary>
public interface IVariableManager
{
    /// <summary>按流程/版本/活动取变量定义列表。</summary>
    IList<VariableEntity> GetList(string processId, string version, string activityId);

    /// <summary>按主键取变量定义。</summary>
    VariableEntity GetById(string id);

    /// <summary>插入变量定义，返回主键（自开连接）。</summary>
    string Insert(VariableEntity entity);

    /// <summary>插入变量定义，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, VariableEntity entity);

    /// <summary>更新变量定义（自开连接）。</summary>
    void Update(VariableEntity entity);

    /// <summary>更新变量定义（共用事务 kit）。</summary>
    void Update(SQLBuilder kit, VariableEntity entity);

    /// <summary>按主键删除（自开连接）。</summary>
    void Delete(string id);

    /// <summary>按主键删除（共用事务 kit）。</summary>
    void Delete(SQLBuilder kit, string id);

    /// <summary>删除某流程版本下某活动的全部变量定义。</summary>
    void DeleteByProcessActivity(string processId, string version, string activityId);

    /// <summary>整表替换保存某活动的变量定义列表（自开连接）。</summary>
    void SaveList(string processId, string version, string activityId, IList<VariableEntity> list);

    /// <summary>整表替换保存某活动的变量定义列表（共用事务 kit）。</summary>
    void SaveList(SQLBuilder kit, string processId, string version, string activityId, IList<VariableEntity> list);
}
