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
/// 实际执行/校验走 <see cref="IRuleSetExecutionManager"/> 与可替换 <see cref="sailflow.plugin.IRuleEngine"/>。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="IRuleSetStorage"/>。
/// </summary>
public interface IRuleSetManager
{
    IList<RuleSetEntity> GetAll();

    RuleSetEntity GetByCode(string ruleSetCode);

    string Insert(RuleSetEntity entity);

    string Insert(SQLBuilder kit, RuleSetEntity entity);

    void Update(RuleSetEntity entity);

    void Update(SQLBuilder kit, RuleSetEntity entity);

    void DeleteByCode(string ruleSetCode);

    void DeleteByCode(SQLBuilder kit, string ruleSetCode);
}
