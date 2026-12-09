using System;
using System.IO;
using System.Xml;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
//using System.Diagnostics;
using sailflow.data;
using mooSQL.data;
using sailflow.hub.Form;
using sailflow.hub.Resource;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 已发布流程模型（结构层）：活动/连线遍历、条件演算与下一步活动树。
    /// 不含运行期办理人解析；业务/UI 下一跳请优先 <see cref="sailflow.service.IWorkflowService"/> / <see cref="sailflow.run.INextStepParser"/>。
    /// </summary>
    public interface IProcessModel
    {
        /// <summary>解析后的流程实体图。</summary>
        Process Process { get; }
        /// <summary>对应的流程定义元数据行。</summary>
        ProcessEntity ProcessEntity { get; set; }
        /// <summary>开始活动。</summary>
        sailflow.xml.Activity GetStartActivity();
        /// <summary>开始之后的首个人工/业务活动。</summary>
        sailflow.xml.Activity GetFirstActivity();
        /// <summary>从开始活动按条件演算得到的第一步匹配结果。</summary>
        NextActivityMatchedResult GetFirstActivityList(sailflow.xml.Activity startActivity, IDictionary<string, string> conditionKeyValuePair, FlowCommandContext context = null);
        /// <summary>结束活动。</summary>
        sailflow.xml.Activity GetEndActivity();
        /// <summary>按活动 Id 取设计活动。</summary>
        sailflow.xml.Activity GetActivity(string activityId);
        /// <summary>全部活动列表。</summary>
        IList<sailflow.xml.Activity> GetActivityList();
        /// <summary>活动输出变量名列表。</summary>
        IList<string> GetActivityOutputVarialbeNameList(sailflow.xml.Activity activity);
        /// <summary>无条件取下一活动（简单出边）。</summary>
        sailflow.xml.Activity GetNextActivity(string activityId);
        /// <summary>
        /// 结构层：仅根据流程模型计算下一步活动树（不含实际办理人）。
        /// 业务/界面请优先 <c>WorkflowService.GetNextStepInfo</c>。
        /// </summary>
        IList<NodeView> GetNextActivityTreeView(string currentActivityId);

        /// <summary>结构层下一步活动树（带条件变量），语义同无参重载。</summary>
        IList<NodeView> GetNextActivityTreeView(string currentActivityId, IDictionary<string, string> conditions);
        /// <summary>结构层：从开始活动计算“第一步”可达活动树。</summary>
        IList<NodeView> GetFirstActivityTreeView(sailflow.xml.Activity startActivity, IDictionary<string, string> conditions);
        /// <summary>下一步活动列表视图（含运行上下文；常规业务仍推荐统一 NextStep 入口）。</summary>
        NextActivityListViewResult GetNextActivityListView(string currentActivityId,
            string activityInstanceId,
            IDictionary<string, string> conditions,
            SQLBuilder kit,
            FlowCommandContext context = null);
        /// <summary>
        /// 引擎内部用：结构演算 + 资源表达式过滤（回退/特殊测试）。
        /// 常规下一步请走 <c>WorkflowService.GetNextStepInfo</c> / <see cref="sailflow.run.INextStepParser"/>。
        /// </summary>
        NextActivityMatchedResult GetNextActivityTreeListRuntime(string currentActivityId,
            string activityInstanceId,
            IDictionary<string, string> conditionKeyValuePair,
            ActivityResource activityResource,
            Expression<Func<ActivityResource, sailflow.xml.Activity, bool>> expression,
            SQLBuilder kit);
        /// <summary>忽略连线条件的下一活动列表。</summary>
        IList<sailflow.xml.Activity> GetNextActivityListWithoutCondition(string activityId);

        /// <summary>上一跳活动树（结构层）。</summary>
        IList<NodeView> GetPreviousActivityTree(string currentActivityId);
        /// <summary>上一跳活动列表。</summary>
        IList<sailflow.xml.Activity> GetPreviousActivityList(string currentActivityId);
        /// <summary>上一跳活动列表；<paramref name="hasGatewayPassed"/> 标是否越过网关。</summary>
        IList<sailflow.xml.Activity> GetPreviousActivityList(string currentActivityId, out bool hasGatewayPassed);
        /// <summary>指向目标活动的来源活动列表。</summary>
        IList<sailflow.xml.Activity> GetFromActivityList(string toActivityId);

        /// <summary>沿反向寻找配对网关，累计 join/split 计数。</summary>
        sailflow.xml.Activity GetBackwardGatewayActivity(sailflow.xml.Activity gatewayActivity, 
            ref int joinCount, ref int splitCount);
        /// <summary>入边（反向转移）数量。</summary>
        Int32 GetBackwardTransitionListCount(string activityId);
        /// <summary>取 from→to 的前向转移。</summary>
        Transition GetForwardTransition(string fromActivityId, string toActivityId);
        /// <summary>活动出边列表。</summary>
        IList<Transition> GetForwardTransitionList(string activityId);
        /// <summary>按条件过滤后的出边列表。</summary>
        IList<Transition> GetForwardTransitionList(string activityId, IDictionary<string, string> conditionKeyValuePair);
        /// <summary>活动入边列表。</summary>
        IList<Transition> GetBackwardTransitionList(string toActivityId);
        /// <summary>判断转移在给定条件下是否有效。</summary>
        Boolean IsValidTransition(Transition transition, IDictionary<string, string> conditionValuePair);
        /// <summary>任务类活动列表（不含自动节点等）。</summary>
        IList<sailflow.xml.Activity> GetTaskActivityList();
        /// <summary>全部任务类活动。</summary>
        IList<sailflow.xml.Activity> GetAllTaskActivityList();
        /// <summary>Split–Join 区间内的任务活动。</summary>
        IList<sailflow.xml.Activity> GetAllTaskActivityList(sailflow.xml.Activity splitActivity, sailflow.xml.Activity joinActivity);

        /// <summary>EOrJoin 前强制支数量及对应转移列表。</summary>
        int GetForcedBranchesCountBeforeEOrJoin(sailflow.xml.Activity gatewayActivity, out IList<Transition> forcedTransitionList);

        /// <summary>是否并行多实例。</summary>
        Boolean IsMIParallel(sailflow.xml.Activity activity);
        /// <summary>是否串行多实例。</summary>
        Boolean IsMISequence(sailflow.xml.Activity activity);
        /// <summary>是否多实例节点。</summary>
        Boolean IsMINode(sailflow.xml.Activity activity);
        /// <summary>运行实例是否多实例节点。</summary>
        Boolean IsMINode(ActivityInstanceEntity activityInstance);
        /// <summary>是否人工任务节点。</summary>
        Boolean IsTaskNode(sailflow.xml.Activity activity);
        /// <summary>运行实例是否人工任务节点。</summary>
        Boolean IsTaskNode(ActivityInstanceEntity activityInstance);
        /// <summary>是否 AndSplitMI（按活动复制的并行分裂）。</summary>
        Boolean IsAndSplitMI(sailflow.xml.Activity activity);

        /// <summary>流程级角色列表。</summary>
        IList<Role> GetRoles();
        /// <summary>活动绑定角色。</summary>
        IList<Role> GetActivityRoles(string activityId);
        /// <summary>活动设计态办理人列表（按活动 Id）。</summary>
        IDictionary<string, PerformerList> GetActivityPerformers(string activityId);
        /// <summary>下一步树各节点的设计态办理人。</summary>
        IDictionary<string, PerformerList> GetActivityPerformers(IList<NodeView> nextActivityTree);
        /// <summary>流程表单列表。</summary>
        IList<Form> GetFormList();

        /// <summary>活动知会/通知用户列表。</summary>
        IList<User> GetActivityNotifications(string activityId);
    }
}
