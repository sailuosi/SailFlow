
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using sailflow.hooks;

namespace sailflow.utils
{
    /// <summary>
    /// B · 命令入参袋（请求级 / L-Cmd）。
    /// 可由 <c>SailClient.CreateRunBuilder(...).Build()</c> 产出；勿挂在 Client/Service 字段。
    /// <para>
    /// 边界：本袋是入参；<c>WfRuntimeManager*</c> / <c>NodeMediator*</c> 是另一次工厂 Create 的执行编排袋。
    /// </para>
    /// Json 形状示例：
    /// {
    ///     "UserId":"10",
    ///     "UserName":"Long",
    ///     "BizChannel":"SamplePrice",
    ///     "BizPK":"100",
    ///     "ProcessId":"072af8c3-482a-4b1c-890b-685ce2fcc75d"
    /// }
    /// </summary>
    public class FlowCommandContext
    {
        /// <summary>业务通道（路由/FormCode）。</summary>
        public string BizChannel { get; set; }

        /// <summary>业务主键。</summary>
        public string BizPK { get; set; }

        /// <summary>业务编码。</summary>
        public string BizCode { get; set; }

        /// <summary>业务类型。</summary>
        public string BizType { get; set; }

        /// <summary>业务名称。</summary>
        public string BizName { get; set; }

        /// <summary>业务数据袋；调用 <see cref="ApplyBizData"/> 写入上方扁平字段。</summary>
        public BizDataDto BizData { get; set; }

        /// <summary>将 <paramref name="data"/>（或已挂的 <see cref="BizData"/>）写入扁平 Biz* 字段；空入参不改。</summary>
        public void ApplyBizData(BizDataDto data = null)
        {
            var src = data ?? BizData;
            if (src == null) return;
            BizData = src;
            if (!string.IsNullOrWhiteSpace(src.BizPK)) BizPK = src.BizPK;
            if (!string.IsNullOrWhiteSpace(src.BizType)) BizType = src.BizType;
            if (!string.IsNullOrWhiteSpace(src.BizCode)) BizCode = src.BizCode;
            if (!string.IsNullOrWhiteSpace(src.BizChannel)) BizChannel = src.BizChannel;
            if (!string.IsNullOrWhiteSpace(src.BizName)) BizName = src.BizName;
        }

        /// <summary>
        /// 流程数据：流程GUID
        /// </summary>
        public string ProcessId { get; set; }

        /// <summary>
        /// 流程数据：流程代码
        /// </summary>
        public string ProcessCode { get; set; }

        /// <summary>
        /// 流程数据：流程版本
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// 用户数据：用户Id
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// 用户数据：用户名称
        /// </summary>
        public string UserName { get; set; }

        /// <summary>
        /// 公司Id
        /// </summary>
        public string CompanyId { get; set; }

        /// <summary>发起单位（写入流程实例 StartUnit*；可空）。未填时可用 CompanyId 回落为 StartUnitId。</summary>
        public string StartUnitId { get; set; }

        /// <summary>
        /// 获取或设置 StartUnitCode。
        /// </summary>
        public string StartUnitCode { get; set; }

        /// <summary>
        /// 获取或设置 StartUnitName。
        /// </summary>
        public string StartUnitName { get; set; }

        /// <summary>
        /// 流程数据：待办任务 Id（用于在当前用户的活动实例列表中区分唯一任务）
        /// </summary>
        public string TaskId { get; set; }

        /// <summary>
        /// 流程数据：流程实例Id（管理端强制结束等按 Id 精准定位时使用）
        /// </summary>
        public string ProcessInstanceId { get; set; }

        /// <summary>
        /// 流程数据：活动实例Id
        /// </summary>
        public string ActivityInstanceId { get; set; }

        /// <summary>
        /// 审批结果状态
        /// </summary>
        public ApprovalStatusEnum ApprovalStatus { get; set; }

        /// <summary>
        /// 条件
        /// </summary>
        private IDictionary<string, string> conditions;

        /// <summary>
        /// 流程数据：条件参数
        /// </summary>
        public IDictionary<string, string> Conditions 
        {
            get
            {
                if (conditions == null)
                {
                    conditions = new Dictionary<string, string>();
                }
                return conditions;
            }
            set
            {
                conditions = value;
            }
        }
        /// <summary>
        /// 流程数据：动态变量
        /// </summary>
        public IDictionary<string, string> DynamicVariables { get; set; }

        /// <summary>
        /// 流程数据：控制参数
        /// </summary>
        public ControlParameterSheet ControlParameterSheet { get; set; }

        /// <summary>
        /// 流程数据：下一步办理人员列表
        /// </summary>
        public IDictionary<string, PerformerList> NextActivityPerformers { get; set; }

        /// <summary>
        /// 流程数据：下一步执行类型
        /// </summary>
        public NextPerformerIntTypeEnum NextPerformerType { get; set; }

        /// <summary>
        /// 用于消息启动时的主题
        /// </summary>
        public string MessageTopic { get; set; }

        /// <summary>
        /// 办理缓急 → 写入新待办 <c>Task.Hurry</c>；null 则 0。勿与 Idx（队列序号）混淆。
        /// </summary>
        public int? Hurry { get; set; }

        /// <summary>
        /// 提醒内容 → 写入新待办 <c>Task.Tips</c>（最长 500）。
        /// </summary>
        public string Tips { get; set; }

        /// <summary>
        /// 行扩展 querystring（含提醒方式 <c>remindWay</c> 等）→ 写入新待办 <c>Task.RowPara</c>。
        /// </summary>
        public string RowPara { get; set; }

        /// <summary>
        /// 运维代操作：跳过「仅本人待办」等个人门禁。
        /// <para>
        /// 红线：HTTP 禁止直绑本袋伪造本字段；宿主用 <c>SailFlowCommandRequest.ToManageContext</c>
        /// / <see cref="ElevateAdminOps"/>。开启 <c>SailClient.RequireTrustedAdminOps</c> 时，
        /// 仅 <see cref="AdminOpsTrusted"/> 为真才生效。
        /// </para>
        /// </summary>
        public bool AdminOps { get; set; }

        /// <summary>
        /// 运维位可信标记（仅 <see cref="ElevateAdminOps"/> 置位；序列化忽略，防 HTTP 直绑伪造）。
        /// </summary>
        [JsonIgnore]
        public bool AdminOpsTrusted { get; private set; }

        /// <summary>宿主运维入口 / Job：置 <see cref="AdminOps"/> 并标记可信。</summary>
        public void ElevateAdminOps()
        {
            AdminOps = true;
            AdminOpsTrusted = true;
        }

        /// <summary>清除运维位与可信标记。</summary>
        public void ClearAdminOps()
        {
            AdminOps = false;
            AdminOpsTrusted = false;
        }

        /// <summary>当前办理动词；Lane 入口写入，供任务 Hook / Notifier 使用。</summary>
        [JsonIgnore]
        public FlowOperation? CommandOperation { get; set; }

        /// <summary>
        /// Leave 否决同事务嵌套驳回。当前投票待办已在本次 Run 办结，驳回/终止闸允许该已办结席。
        /// 不进 HTTP 入参；显式 Reject 不得置位。
        /// </summary>
        [JsonIgnore]
        public bool LeaveVetoNested { get; set; }

        /// <summary>
        /// 本次改派关掉的办理人（SignId → SignName）。引擎内 Notifier 填对方用，不进 HTTP 入参。
        /// </summary>
        [JsonIgnore]
        public IDictionary<string, string> ChangeAssigneeRemovedThisRound { get; set; }

        /// <summary>发起纳入的明细列表。有列表即本实例进入裂变。</summary>
        public IList<FissionItemInput> FissionItems { get; set; }

        /// <summary>显式关闭时拒绝发起纳入明细，空值兼容直接传明细的宿主。</summary>
        public bool? FissionEnabled { get; set; }
        public int? FissionMaxItems { get; set; }
        public int? FissionMaxLiveCohorts { get; set; }
        public int? FissionMaxGeneration { get; set; }
        internal bool FissionAwaitLeave { get; set; }
        internal bool FissionNodeAllowed { get; set; }
        internal bool FissionUnnamedApprove { get; set; }
        public bool FissionRequired { get; set; }

        /// <summary>当前办理群。</summary>
        public string CohortId { get; set; }

        /// <summary>行级结论。空袋或全部同一动词 = 整群办理、不裂变。</summary>
        public IList<FissionItemDecision> ItemDecisions { get; set; }

        /// <summary>裂变汇聚策略：WaitAll / PartialRelease / Threshold。Start 写入后钉在实例上。</summary>
        public string FissionJoinPolicy { get; set; }

        /// <summary>Threshold 门槛，格式同汇聚专题：<c>3</c> 或 <c>50%</c>。分母为存活明细。</summary>
        public string FissionThreshold { get; set; }

        /// <summary>先放行后再入：CatchUpThenReenter / Reenter / Reject。</summary>
        public string FissionLateItemArrival { get; set; }

        /// <summary>Threshold 达阈后未到达明细：Wait / PartialRelease。</summary>
        public string FissionThresholdRemainder { get; set; }

        /// <summary>回归熔合：Auto / Never / RejectIfGone。</summary>
        public string FissionReturnFuse { get; set; }

        /// <summary>同岗自动熔合。空则默认开。</summary>
        public bool? FissionFuseSameActivity { get; set; }

        /// <summary>WaitAll 下通过后跳过 ContinueForward。引擎内使用。</summary>
        [JsonIgnore]
        public bool FissionHoldContinue { get; set; }

        /// <summary>裂变拆分过程中禁止再次进入拆分。引擎内使用。</summary>
        [JsonIgnore]
        public bool FissionSplitNested { get; set; }
    }
}
