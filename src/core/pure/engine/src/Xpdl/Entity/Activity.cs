using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 活动
    /// </summary>
    public class Activity
    {
        /// <summary>
        /// 活动标识
        /// </summary>
        public string ActivityId { get; set; }
        /// <summary>
        /// 活动名称
        /// </summary>
        public string ActivityName { get; set; }

        /// <summary>
        /// 活动编码
        /// </summary>
        public string ActivityCode { get; set; }

        /// <summary>
        /// 活动关联页面的URL
        /// </summary>
        public string ActivityUrl { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// 流程标识
        /// </summary>
        public string ProcessId { get; set; }

        /// <summary>
        /// 活动类型
        /// </summary>
        public ActivityTypeEnum ActivityType{ get; set; }

        /// <summary>
        /// 工作项类型
        /// </summary>
        public WorkItemTypeEnum WorkItemType { get; set; }

        /// <summary>
        /// 触发明细
        /// </summary>
        public TriggerDetail TriggerDetail { get; set; }

        /// <summary>
        /// 网关明细
        /// </summary>
        public GatewayDetail GatewayDetail { get; set; }

        /// <summary>
        /// 多实例明细
        /// </summary>
        public MultiSignDetail MultiSignDetail { get; set; }

        /// <summary>
        /// BPMN sf:assigneeResolve@type（主办 Scope；空或 AnyMan = 任意选人）。
        /// 与 <see cref="AssigneeResolveSpecs"/> 中 Role=0 同步。
        /// </summary>
        public string AssigneeResolveType { get; set; }

        /// <summary>
        /// BPMN sf:assigneeResolve@selectModel（主办 Fixed|Pick|Preselect）。
        /// </summary>
        public string AssigneeSelectModel { get; set; }

        /// <summary>
        /// BPMN sf:assigneeResolve@params（主办 Params JSON）。
        /// </summary>
        public string AssigneeResolveParams { get; set; }

        /// <summary>
        /// 办理人解析规格列表：父 Resolve=主办；可选子 <c>assist</c>/<c>inform</c>。
        /// 无子节点时通常仅含 Host 一条。
        /// </summary>
        public IList<AssigneeResolveSpec> AssigneeResolveSpecs { get; set; }

        /// <summary>
        /// BPMN sf:leaveJudge@type（流出判定 Type 字符串）。
        /// </summary>
        public string LeaveJudgeType { get; set; }

        /// <summary>
        /// Leave 判定 Params（JSON 对象字符串）。
        /// 设计 XML 为 <c>sf:leaveJudge</c> closed-set 属性（completeRate/vetoPolicy 等）；
        /// 导入合并后存于此；旧 <c>@params</c> 仅作只读兼容。运行时 AI 快照同形态。
        /// </summary>
        public string LeaveJudgeParams { get; set; }

        /// <summary>
        /// 节点设计驳回落点：Terminate|Previous|Starter|Specified。
        /// 来自 BPMN <c>sf:NodePolicy</c> json 的 <c>rejectHandlerType</c>；Leave NotPassed 以此为准。
        /// </summary>
        public string RejectMode { get; set; }

        /// <summary>
        /// 仅 <see cref="RejectMode"/>=Specified：设计期回跳目标活动 Id（NodePolicy.returnNodeId）。
        /// </summary>
        public string RejectReturnActivityId { get; set; }

        /// <summary>
        /// BPMN sf:roleLeave@assist（Cancel|Complete|Keep；空=默认 Cancel）。
        /// </summary>
        public string RoleLeaveAssist { get; set; }

        /// <summary>
        /// BPMN sf:roleLeave@inform（Cancel|Complete|Keep；空=默认 Keep）。
        /// </summary>
        public string RoleLeaveInform { get; set; }

        /// <summary>BPMN sf:joinActivate@type（汇聚激活判定 Type）。</summary>
        public string JoinActivateType { get; set; }

        /// <summary>BPMN sf:joinActivate@params（JSON；含 threshold 等）。</summary>
        public string JoinActivateParams { get; set; }

        /// <summary>BPMN sf:joinLeave@type（汇聚离开判定 Type）。</summary>
        public string JoinLeaveType { get; set; }

        /// <summary>BPMN sf:joinLeave@params（JSON；含 threshold 等）。</summary>
        public string JoinLeaveParams { get; set; }

        /// <summary>节点业务阶段标识（BPMN sf:bizStage；引擎不解释）。</summary>
        public string BizStage { get; set; }
        public bool? FissionEnabled { get; set; }
        public bool FissionJoin { get; set; }
        public string UnnamedDefault { get; set; }

        /// <summary>节点业务状态码（BPMN sf:bizState；引擎不解释）。</summary>
        public int BizState { get; set; }

        /// <summary>节点业务编码（BPMN sf:bizCode；与实例 BizCode 不同命名空间）。</summary>
        public string BizCode { get; set; }

        /// <summary>
        /// 跳过明细
        /// </summary>
        public SkipDetail SkipDetail { get; set; }

        /// <summary>
        /// 节点
        /// </summary>
        public NodeBase Node { get; set; }

        /// <summary>
        /// 区段列表
        /// </summary>
        public List<SectionDetail> SectionList { get; set; }

        /// <summary>
        /// 活动关联的自定义属性
        /// JSON数据格式
        /// </summary>
        public string MyProperties
        {
            get
            {
                var myProperties = string.Empty;
                if (SectionList != null && SectionList.Count() > 0)
                {
                    var section = SectionList.First(s => s.Name == "myProperties");
                    myProperties = section.Value;
                }
                return myProperties;
            }
        }

        /// <summary>
        /// 动作列表
        /// </summary>
        public List<Action> ActionList { get; set; }

        /// <summary>
        /// 变量列表
        /// </summary>
        public List<VariableDetail> VariableList { get; set; }

        /// <summary>
        /// 规则任务配置明细
        /// </summary>
        public RuleConfigDetail RuleConfigDetail { get; set; }

        /// <summary>
        /// 服务列表
        /// </summary>
        public List<ServiceDetail> ServiceList { get; set; }

        /// <summary>
        /// AI 服务列表
        /// </summary>
        public List<AiServiceDetail> AIServiceList { get; set; }

        /// <summary>
        /// 脚本列表
        /// </summary>
        public List<ScriptDetail> ScriptList { get; set; }

        /// <summary>
        /// 边界列表
        /// </summary>
        public List<Boundary> BoundaryList { get; set; }

        /// <summary>
        /// 参与者列表
        /// </summary>
        public List<Partaker> PartakerList { get; set; }

        /// <summary>
        /// 通知列表
        /// </summary>
        public List<Partaker> NotificationList { get; set; }

        /// <summary>
        /// BPMN <c>sf:opinionPolicy</c>（批示策略；落轨时可带 GroupKey）。
        /// </summary>
        public OpinionPolicyDefinition OpinionPolicy { get; set; }
    }
}
