
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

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
        /// Process data: Process GUID
        /// 流程数据：流程GUID
        /// </summary>
        public string ProcessId { get; set; }

        /// <summary>
        /// Process data: Process Code
        /// 流程数据：流程代码
        /// </summary>
        public string ProcessCode { get; set; }

        /// <summary>
        /// Process data: Process Version
        /// 流程数据：流程版本
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// User data: User Id
        /// 用户数据：用户Id
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// User data: User Name
        /// 流程数据：用户名称
        /// </summary>
        public string UserName { get; set; }

        /// <summary>
        /// Company Id
        /// 公司Id
        /// </summary>
        public string CompanyId { get; set; }

        /// <summary>发起单位（写入流程实例 StartUnit*；可空）。未填时可用 CompanyId 回落为 StartUnitId。</summary>
        public string StartUnitId { get; set; }

        public string StartUnitCode { get; set; }

        public string StartUnitName { get; set; }

        /// <summary>
        /// Process Data: Task Id
        /// Task Id, distinguishing the unique task in the current user's ActiveInstance list
        /// 流程数据：待办任务Id
        /// </summary>
        public string TaskId { get; set; }

        /// <summary>
        /// Process data: Process instance Id
        /// 流程数据：流程实例Id（管理端强制结束等按 Id 精准定位时使用）
        /// </summary>
        public string ProcessInstanceId { get; set; }

        /// <summary>
        /// Process data: Activity instance Id
        /// 流程数据：活动实例Id
        /// </summary>
        public string ActivityInstanceId { get; set; }

        /// <summary>
        /// Approval Status
        /// 审批结果状态
        /// </summary>
        public ApprovalStatusEnum ApprovalStatus { get; set; }

        /// <summary>
        /// Conditions
        /// 条件
        /// </summary>
        private IDictionary<string, string> conditions;

        /// <summary>
        /// Process data: conditions parameters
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
        /// Process data: dynamic variables
        /// 流程数据：动态变量
        /// </summary>
        public IDictionary<string, string> DynamicVariables { get; set; }

        /// <summary>
        /// Process data: control parameter sheet
        /// 流程数据：控制参数
        /// </summary>
        public ControlParameterSheet ControlParameterSheet { get; set; }

        /// <summary>
        /// Process data: List of performers for the next step of handling
        /// 流程数据：下一步办理人员列表
        /// </summary>
        public IDictionary<string, PerformerList> NextActivityPerformers { get; set; }

        /// <summary>
        /// Process data: performer type for the next step of handling
        /// 流程数据：下一步执行类型
        /// </summary>
        public NextPerformerIntTypeEnum NextPerformerType { get; set; }

        /// <summary>
        /// Topic used for message initiation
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
        /// 运维代操作：跳过「仅本人待办」等个人门禁（由宿主 Admin* API 置位；普通办理勿设）。
        /// </summary>
        public bool AdminOps { get; set; }
    }
}
