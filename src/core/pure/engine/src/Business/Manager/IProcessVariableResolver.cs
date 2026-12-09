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
/// 节点进出变量校验：对照活动定义检查必填变量是否已在条件袋/实例中就绪。
/// 供发送与下一跳演算前使用；不负责持久化（持久化见 <see cref="IProcessVariableManager"/>）。
/// 契约位于 pure；默认实现在 sailflow.runtime。
/// </summary>
public interface IProcessVariableResolver
{
    /// <summary>检查活动必填变量是否已在条件袋/实例中就绪；未就绪返回 false。</summary>
    bool CheckVariableRequired( SQLBuilder kit, TaskViewEntity taskView, Activity activity, IDictionary<string, string> conditions);
}
