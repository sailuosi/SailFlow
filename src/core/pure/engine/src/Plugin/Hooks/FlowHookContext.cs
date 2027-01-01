using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using mooSQL.data;
using sailflow.events;
using sailflow.result;

namespace sailflow.hooks
{
    /// <summary>Gate / Hook 统一上下文（Gate 默认只读）。</summary>
    public sealed class FlowHookContext
    {
        /// <summary>
        /// 获取或设置 BizChannel。
        /// </summary>
        public string BizChannel { get; set; }
        /// <summary>业务类型；供 Options.BizTypes 匹配。</summary>
        public string BizType { get; set; }
        /// <summary>定义级分组（BPMN sf:groupCode）；Match 前 Ensure 填充。</summary>
        public string GroupCode { get; set; }
        /// <summary>定义级分类（ProcessEntity.AppType）；Match 前 Ensure 填充。</summary>
        public string AppType { get; set; }
        /// <summary>
        /// 获取或设置 BizPK。
        /// </summary>
        public string BizPK { get; set; }
        /// <summary>
        /// 获取或设置 ProcessId。
        /// </summary>
        public string ProcessId { get; set; }
        /// <summary>
        /// 获取或设置 ProcessCode。
        /// </summary>
        public string ProcessCode { get; set; }
        /// <summary>
        /// 获取或设置 Version。
        /// </summary>
        public string Version { get; set; }
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityId。
        /// </summary>
        public string ActivityId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityCode。
        /// </summary>
        public string ActivityCode { get; set; }
        /// <summary>
        /// 获取或设置 ActivityInstanceId。
        /// </summary>
        public string ActivityInstanceId { get; set; }
        /// <summary>当前节点定义 BizStage。</summary>
        public string ActivityBizStage { get; set; }
        /// <summary>当前节点定义 BizState。</summary>
        public int ActivityBizState { get; set; }
        /// <summary>当前节点定义 BizCode。</summary>
        public string ActivityBizCode { get; set; }
        /// <summary>
        /// 获取或设置 TaskId。
        /// </summary>
        public string TaskId { get; set; }
        /// <summary>
        /// 办理人 / 签订人。有当前待办时取该待办 SignId；无单一待办时为空。不是登录操作人。
        /// AsyncOutbox 回放时仍是入队时的事件快照，不是当前授权人。
        /// </summary>
        public string SignId { get; set; }
        /// <summary>
        /// 办理人姓名，与 SignId 同口径。
        /// </summary>
        public string SignName { get; set; }
        /// <summary>目标活动定义 Id，多个以逗号分隔。</summary>
        public string TargetActivityIds { get; set; }
        /// <summary>目标办理人 Id，多个以逗号分隔。</summary>
        public string TargetUserIds { get; set; }
        /// <summary>目标办理人姓名，多个以逗号分隔。</summary>
        public string TargetUserNames { get; set; }
        /// <summary>加签类型（来自命令控制袋）。</summary>
        public string SignForwardType { get; set; }
        /// <summary>驳回落点（来自命令控制袋）。</summary>
        public string RejectMode { get; set; }
        /// <summary>办理意见。</summary>
        public string Opinion { get; set; }
        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public FlowOperation Operation { get; set; }
        /// <summary>
        /// 获取或设置 EventType。
        /// </summary>
        public EventFireTypeEnum EventType { get; set; }

        /// <summary>当前裂变群。非裂变实例为空。</summary>
        public string CohortId { get; set; }

        /// <summary>本次点名或本群明细 Id，逗号分隔。</summary>
        public string ItemIds { get; set; }

        /// <summary>裂变存活明细数。</summary>
        public int? FissionLiveCount { get; set; }

        /// <summary>裂变已到汇聚明细数。</summary>
        public int? FissionArrivedCount { get; set; }

        /// <summary>裂变存活群数。</summary>
        public int? FissionLiveCohortCount { get; set; }

        /// <summary>当前群裂变世代。</summary>
        public int? FissionGeneration { get; set; }
        public int? FissionRejectedCount { get; set; }
        public int? FissionBeforeLiveCount { get; set; }
        public int? FissionBeforeCohortCount { get; set; }
        public IList<sailflow.utils.FissionChange> FissionChanges { get; set; }

        /// <summary>
        /// 当前流转事务上的 <see cref="SQLBuilder"/>。
        /// </summary>
        /// <remarks>
        /// <para><b>【严重 · 同事务自锁】</b>Sync Hook 与主路径共用此连接/事务。
        /// 读写未提交的流程实例、变量、活动、待办时<strong>必须</strong>用本属性调 Manager/带 kit API；
        /// 业务若要在 Builder 上链式拼 SQL，自行 <c>clear</c> 或 <c>Kit.useSQL()</c> 取新实例。
        /// <strong>禁止</strong>再 <c>Sail.UseRunSQL()</c> 或无 kit 的 <c>WorkflowService</c>/<c>*Manager</c> 访问同一引擎库，
        /// 否则第二连接等待提交、主事务等待钩子 → 自锁闷锅（SQLite Error 5/6、命令超时；调试强制停止后查询全挂）。
        /// 案例与检查单见 theme《专题-Bug治理-Sync钩子同事务自锁》；可观测见《专题-钩子治理与同事务可观测》。</para>
        /// <para>Gate 与 Sync Hook 挂同事务 Kit，Gate 仍只读。
        /// AsyncOutbox 回放、<see cref="EventFireTypeEnum.OnTransactionCommitted"/> /
        /// <see cref="EventFireTypeEnum.OnTransactionFailed"/> 时为空；禁止序列化进 Outbox（SQLBuilder 自引用环）。
        /// 入队走 sanitizer 快照，不依赖某一 JSON 库的 Ignore 特性；STJ 仍忽略本属性。</para>
        /// </remarks>
        [JsonIgnore]
        public SQLBuilder Kit { get; set; }

        /// <summary>
        /// Sync FailFast 钩子取同事务 kit：无 kit 直接失败，禁止 <c>UseRunSQL</c> 回落。
        /// BestEffort / AsyncOutbox 回放 / 事务生命周期（Kit 恒空）勿调用本方法。
        /// </summary>
        public SQLBuilder RequireKit(string? consumer = null)
        {
            if (Kit != null)
                return Kit;
            var who = string.IsNullOrWhiteSpace(consumer) ? "Sync hook" : consumer.Trim();
            throw new InvalidOperationException(
                $"{who} requires FlowHookContext.Kit (same transaction); do not fall back to UseRunSQL.");
        }

        /// <summary>
        /// 事务生命周期失败钩子：导致未提交的异常（有则填）。
        /// 仅 <see cref="EventFireTypeEnum.OnTransactionFailed"/>；不进 Outbox。
        /// </summary>
        [JsonIgnore]
        public Exception FailureException { get; set; }

        /// <summary>
        /// 事务生命周期：办理结果状态（Committed 为 Success；Failed 为非 Success 或异常前已有结果）。
        /// </summary>
        [JsonIgnore]
        public WfExecutedStatus? ExecutedStatus { get; set; }

        /// <summary>
        /// 事务失败说明：来自 <c>result.Message</c> 或异常 Message。
        /// </summary>
        [JsonIgnore]
        public string FailureMessage { get; set; }
    }

    /// <summary>待办 Notifier 上下文。</summary>
    public sealed class TaskNotifyContext
    {
        /// <summary>
        /// 获取或设置 BizChannel。
        /// </summary>
        public string BizChannel { get; set; }
        /// <summary>业务类型；供 Options.BizTypes 匹配。</summary>
        public string BizType { get; set; }
        /// <summary>定义级分组（BPMN sf:groupCode）；Match 前 Ensure 填充。</summary>
        public string GroupCode { get; set; }
        /// <summary>定义级分类（ProcessEntity.AppType）；Match 前 Ensure 填充。</summary>
        public string AppType { get; set; }
        /// <summary>
        /// 获取或设置 BizPK。
        /// </summary>
        public string BizPK { get; set; }
        /// <summary>
        /// 获取或设置 ProcessId。
        /// </summary>
        public string ProcessId { get; set; }
        /// <summary>
        /// 获取或设置 ProcessCode。
        /// </summary>
        public string ProcessCode { get; set; }
        /// <summary>
        /// 获取或设置 Version。
        /// </summary>
        public string Version { get; set; }
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityId。
        /// </summary>
        public string ActivityId { get; set; }
        /// <summary>
        /// 获取或设置 ActivityCode。
        /// </summary>
        public string ActivityCode { get; set; }
        /// <summary>
        /// 获取或设置 ActivityInstanceId。
        /// </summary>
        public string ActivityInstanceId { get; set; }
        /// <summary>当前节点定义 BizStage。</summary>
        public string ActivityBizStage { get; set; }
        /// <summary>当前节点定义 BizState。</summary>
        public int ActivityBizState { get; set; }
        /// <summary>当前节点定义 BizCode。</summary>
        public string ActivityBizCode { get; set; }
        /// <summary>
        /// 获取或设置 TaskId。
        /// </summary>
        public string TaskId { get; set; }
        /// <summary>
        /// 该待办办理人。
        /// </summary>
        public string SignId { get; set; }
        /// <summary>
        /// 获取或设置 SignName。
        /// </summary>
        public string SignName { get; set; }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public TaskNotifyKind Kind { get; set; }
        /// <summary>操作人 Id（登录人由宿主体系提供；此处为命令袋 UserId）。</summary>
        public string OperatorId { get; set; }
        /// <summary>操作人姓名。</summary>
        public string OperatorName { get; set; }
        /// <summary>对方办理人 Id（转办 / 委派 / 沟通 / 改派目标）。</summary>
        public string CounterpartId { get; set; }
        /// <summary>对方办理人姓名。</summary>
        public string CounterpartName { get; set; }
        /// <summary>来源动词。</summary>
        public FlowOperation? SourceOperation { get; set; }

        /// <summary>复制一份待办通知明细，避免暂存后被调用方改写。</summary>
        public TaskNotifyContext Clone() =>
            new()
            {
                BizChannel = BizChannel,
                BizType = BizType,
                GroupCode = GroupCode,
                AppType = AppType,
                BizPK = BizPK,
                ProcessId = ProcessId,
                ProcessCode = ProcessCode,
                Version = Version,
                ProcessInstanceId = ProcessInstanceId,
                ActivityId = ActivityId,
                ActivityCode = ActivityCode,
                ActivityInstanceId = ActivityInstanceId,
                ActivityBizStage = ActivityBizStage,
                ActivityBizState = ActivityBizState,
                ActivityBizCode = ActivityBizCode,
                TaskId = TaskId,
                SignId = SignId,
                SignName = SignName,
                Kind = Kind,
                OperatorId = OperatorId,
                OperatorName = OperatorName,
                CounterpartId = CounterpartId,
                CounterpartName = CounterpartName,
                SourceOperation = SourceOperation,
            };
    }

    /// <summary>
    /// 一次办理动作的待办通知批：流程头字段 + 明细列表。
    /// 单条动作为 <c>Items.Count == 1</c>。与传输窗批档 <c>ITaskNotifys</c> 的 <c>List&lt;TaskNotifyContext&gt;</c> 不是同一契约。
    /// </summary>
    public sealed class TasksNotifyContext
    {
        /// <summary>获取或设置 BizChannel。</summary>
        public string BizChannel { get; set; }
        /// <summary>获取或设置 BizPK。</summary>
        public string BizPK { get; set; }
        /// <summary>获取或设置 ProcessId。</summary>
        public string ProcessId { get; set; }
        /// <summary>获取或设置 ProcessCode。</summary>
        public string ProcessCode { get; set; }
        /// <summary>获取或设置 Version。</summary>
        public string Version { get; set; }
        /// <summary>获取或设置 ProcessInstanceId。</summary>
        public string ProcessInstanceId { get; set; }
        /// <summary>本动作内的待办变化明细；过滤后可能少于原始点火条数。</summary>
        public List<TaskNotifyContext> Items { get; set; }

        /// <summary>由同一流程实例的明细组装动作批；头字段取自首条。</summary>
        public static TasksNotifyContext FromItems(IList<TaskNotifyContext> items)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("TasksNotifyContext requires at least one item.", nameof(items));

            var first = items[0] ?? throw new ArgumentException("TasksNotifyContext item is null.", nameof(items));
            var cloned = new List<TaskNotifyContext>(items.Count);
            foreach (var item in items)
            {
                if (item == null)
                    continue;
                cloned.Add(item.Clone());
            }

            if (cloned.Count == 0)
                throw new ArgumentException("TasksNotifyContext requires at least one item.", nameof(items));

            return new TasksNotifyContext
            {
                BizChannel = first.BizChannel,
                BizPK = first.BizPK,
                ProcessId = first.ProcessId,
                ProcessCode = first.ProcessCode,
                Version = first.Version,
                ProcessInstanceId = first.ProcessInstanceId,
                Items = cloned,
            };
        }

        /// <summary>单条明细包成 Count=1 的动作批。</summary>
        public static TasksNotifyContext FromSingle(TaskNotifyContext ctx)
        {
            if (ctx == null)
                throw new ArgumentNullException(nameof(ctx));
            return FromItems(new[] { ctx });
        }

        /// <summary>
        /// 按 <see cref="TaskNotifyContext.ProcessInstanceId"/> 拆批。
        /// 子流程进入/回主流程时，同一次办理事务可能跨多个 PI。
        /// </summary>
        public static List<TasksNotifyContext> SplitByProcessInstance(IEnumerable<TaskNotifyContext> items)
        {
            var result = new List<TasksNotifyContext>();
            if (items == null)
                return result;

            var groups = new Dictionary<string, List<TaskNotifyContext>>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            foreach (var item in items)
            {
                if (item == null)
                    continue;
                var key = item.ProcessInstanceId ?? string.Empty;
                if (!groups.TryGetValue(key, out var list))
                {
                    list = new List<TaskNotifyContext>();
                    groups[key] = list;
                    order.Add(key);
                }
                list.Add(item);
            }

            foreach (var key in order)
                result.Add(FromItems(groups[key]));
            return result;
        }
    }

    /// <summary>抄送 Notifier 上下文（产品抄送箱；禁止与待办 TaskNotify 混用）。</summary>
    public sealed class CopytoNotifyContext
    {
        /// <summary>
        /// 获取或设置 ProcessCopytoId。
        /// </summary>
        public string ProcessCopytoId { get; set; }
        /// <summary>
        /// 获取或设置 BizChannel。
        /// </summary>
        public string BizChannel { get; set; }
        /// <summary>业务类型；供 Options.BizTypes 匹配。</summary>
        public string BizType { get; set; }
        /// <summary>定义级分组（BPMN sf:groupCode）；Match 前 Ensure 填充。</summary>
        public string GroupCode { get; set; }
        /// <summary>定义级分类（ProcessEntity.AppType）；Match 前 Ensure 填充。</summary>
        public string AppType { get; set; }
        /// <summary>
        /// 获取或设置 BizPK。
        /// </summary>
        public string BizPK { get; set; }
        /// <summary>
        /// 获取或设置 ProcessId。
        /// </summary>
        public string ProcessId { get; set; }
        /// <summary>
        /// 获取或设置 ProcessCode。
        /// </summary>
        public string ProcessCode { get; set; }
        /// <summary>
        /// 获取或设置 ProcessName。
        /// </summary>
        public string ProcessName { get; set; }
        /// <summary>
        /// 获取或设置 Version。
        /// </summary>
        public string Version { get; set; }
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; set; }
        /// <summary>
        /// 获取或设置 TaskId。
        /// </summary>
        public string TaskId { get; set; }
        /// <summary>
        /// 获取或设置 TaskName。
        /// </summary>
        public string TaskName { get; set; }
        /// <summary>被抄送人。</summary>
        public string UserId { get; set; }
        /// <summary>
        /// 获取或设置 UserName。
        /// </summary>
        public string UserName { get; set; }
        /// <summary>
        /// 获取或设置 StartUserId。
        /// </summary>
        public string StartUserId { get; set; }
        /// <summary>
        /// 获取或设置 CreatorId。
        /// </summary>
        public string CreatorId { get; set; }
        /// <summary>
        /// 获取或设置 CreatorName。
        /// </summary>
        public string CreatorName { get; set; }
        /// <summary>
        /// 获取或设置 Reason。
        /// </summary>
        public string Reason { get; set; }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public CopytoNotifyKind Kind { get; set; }
    }
}
