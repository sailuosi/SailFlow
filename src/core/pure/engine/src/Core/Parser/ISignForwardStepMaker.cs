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

namespace sailflow.run;
/// <summary>
/// 加签步骤构造器：汇总加签席位信息与可选办理人树，供改签/加签命令与办理页使用。
/// 加签拓扑（主+子 AI）见《专题-节点实例临时子规则》；本接口只做步骤信息组装。
/// 契约位于 pure；默认实现在 sailflow.runtime。
/// </summary>
public interface ISignForwardStepMaker
{
    /// <summary>汇总当前加签步骤信息（席位/规则等）。</summary>
    SignForwardStepInfo GetSignForwardStepInfo(FlowCommandContext context);

    /// <summary>加签可选角色-用户树。</summary>
    NextActivityListViewResult GetSignForwardRoleUserTree(FlowCommandContext context);
}
