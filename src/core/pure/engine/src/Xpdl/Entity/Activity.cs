using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// Activity
    /// </summary>
    public class Activity
    {
        /// <summary>
        /// ActivityId
        /// </summary>
        public string ActivityId { get; set; }
        /// <summary>
        /// Activity Name
        /// </summary>
        public string ActivityName { get; set; }

        /// <summary>
        /// Activity Code
        /// </summary>
        public string ActivityCode { get; set; }

        /// <summary>
        /// URL of the activity associated page
        /// 活动关联页面的URL
        /// </summary>
        public string ActivityUrl { get; set; }

        /// <summary>
        /// Description
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// ProcessId
        /// </summary>
        public string ProcessId { get; set; }

        /// <summary>
        /// Activity Type
        /// </summary>
        public ActivityTypeEnum ActivityType{ get; set; }

        /// <summary>
        /// WorkItem Type
        /// </summary>
        public WorkItemTypeEnum WorkItemType { get; set; }

        /// <summary>
        /// Trigger Detail
        /// </summary>
        public TriggerDetail TriggerDetail { get; set; }

        /// <summary>
        /// Gateway Detail
        /// </summary>
        public GatewayDetail GatewayDetail { get; set; }

        /// <summary>
        /// Mutiple Instance Detail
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
        /// BPMN sf:leaveJudge@params（JSON 对象字符串）。
        /// </summary>
        public string LeaveJudgeParams { get; set; }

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

        /// <summary>节点业务状态码（BPMN sf:bizState；引擎不解释）。</summary>
        public int BizState { get; set; }

        /// <summary>节点业务编码（BPMN sf:bizCode；与实例 BizCode 不同命名空间）。</summary>
        public string BizCode { get; set; }

        /// <summary>
        /// Skip Detail
        /// </summary>
        public SkipDetail SkipDetail { get; set; }

        /// <summary>
        /// Node
        /// </summary>
        public NodeBase Node { get; set; }

        /// <summary>
        /// Section List
        /// </summary>
        public List<SectionDetail> SectionList { get; set; }

        /// <summary>
        /// Custom attributes associated with activities
        /// JSON data format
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
        /// Action List
        /// </summary>
        public List<Action> ActionList { get; set; }

        /// <summary>
        /// Variable List
        /// </summary>
        public List<VariableDetail> VariableList { get; set; }

        /// <summary>
        /// Rule task config detail
        /// </summary>
        public RuleConfigDetail RuleConfigDetail { get; set; }

        /// <summary>
        /// Service List
        /// </summary>
        public List<ServiceDetail> ServiceList { get; set; }

        /// <summary>
        /// AI Service List
        /// </summary>
        public List<AiServiceDetail> AIServiceList { get; set; }

        /// <summary>
        /// Script List
        /// </summary>
        public List<ScriptDetail> ScriptList { get; set; }

        /// <summary>
        /// Boundary List
        /// </summary>
        public List<Boundary> BoundaryList { get; set; }

        /// <summary>
        /// Partaker List
        /// </summary>
        public List<Partaker> PartakerList { get; set; }

        /// <summary>
        /// Notification List
        /// </summary>
        public List<Partaker> NotificationList { get; set; }

        /// <summary>
        /// BPMN <c>sf:opinionPolicy</c>（批示策略；落轨时可带 GroupKey）。
        /// </summary>
        public OpinionPolicyDefinition OpinionPolicy { get; set; }
    }
}
