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
/// 规则集定义业务门面（表 <c>sf_rule_set</c>）：按编码维护规则内容与 <c>mode</c>。
/// 实际执行/校验走 <see cref="IRuleSetExecutionManager"/> 与可替换 <see cref="sailflow.rules.IRuleEngine"/>。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IRuleSetStorage"/>。
/// </summary>
public interface IRuleSetManager
{
    /// <summary>列出全部规则集。</summary>
    IList<RuleSetEntity> GetAll();

    /// <summary>按编码取规则集。</summary>
    RuleSetEntity GetByCode(string ruleSetCode);

    /// <summary>插入规则集，返回主键（自开连接）。</summary>
    string Insert(RuleSetEntity entity);

    /// <summary>插入规则集，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, RuleSetEntity entity);

    /// <summary>更新规则集（自开连接）。</summary>
    void Update(RuleSetEntity entity);

    /// <summary>更新规则集（共用事务 kit）。</summary>
    void Update(SQLBuilder kit, RuleSetEntity entity);

    /// <summary>按编码删除（自开连接）。</summary>
    void DeleteByCode(string ruleSetCode);

    /// <summary>按编码删除（共用事务 kit）。</summary>
    void DeleteByCode(SQLBuilder kit, string ruleSetCode);
}
