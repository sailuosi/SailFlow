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
/// 下一跳业务解析器：在结构演算之上合并 NextStepRoute 管道（Prepare/求值/Filter）与办理人树。
/// 预览与发送须同源（见《特性说明-下一节点过滤器》）；业务/UI 优先本接口而非裸 <see cref="sailflow.xml.IProcessModel"/>。
/// 契约位于 pure；默认实现在 sailflow.runtime。
/// </summary>
public interface INextStepParser
{
    /// <summary>解析下一跳业务信息（含 Route 管道与办理人解析）。</summary>
    NextStepInfo GetNextStepInfo(IResourceService resourceService, FlowCommandContext context, IDictionary<string, string> condition = null);

    /// <summary>下一跳活动-角色-用户树（办理页选人/预览）。</summary>
    NextActivityListViewResult GetNextActivityRoleUserTree(IResourceService resourceService, FlowCommandContext context, IDictionary<string, string> condition);
}
