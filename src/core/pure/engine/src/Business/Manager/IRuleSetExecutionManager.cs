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
/// 规则集执行门面：按规则集 <c>mode</c> 调用已注册 <see cref="sailflow.plugin.IRuleEngine"/> 执行或校验内容。
/// 不持规则引擎实现；具体 NRules 等由业务侧注册。
/// 契约位于 pure；默认实现在 sailflow.runtime。
/// </summary>
public interface IRuleSetExecutionManager
{
    /// <summary>按规则集 mode 执行规则，传入变量袋。</summary>
    RuleExecutionResultEntity Execute(RuleSetEntity ruleSet, IDictionary<string, object> variables);

    /// <summary>校验规则内容是否合法；失败时 <paramref name="message"/> 为原因。</summary>
    bool ValidateRuleContent(string mode, string ruleContent, out string message);
}
