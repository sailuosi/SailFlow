using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.run;
using sailflow.hooks;

namespace sailflow.result
{
    /// <summary>
    /// 执行结果对象封装
    /// </summary>
    public class WfExecutedResult
    {
        /// <summary>
        /// 获取或设置 Status。
        /// </summary>
        public WfExecutedStatus Status { get; set; }
        /// <summary>
        /// 获取或设置 Message。
        /// </summary>
        public String Message { get; set; }

        /// <summary>R4：办理人管道等业务拒绝码（如 <c>AssigneeConfigMissing</c> / <c>AssigneeEmpty</c>）。</summary>
        public string ReasonCode { get; set; }

        /// <summary>Gate 业务拒绝码（非引擎事故）。</summary>
        public string ValidationCode { get; set; }

        /// <summary>Gate 结构化校验明细。</summary>
        public IList<HookValidationItem> ValidationDetails { get; set; }
        /// <summary>RAG/LLM 节点的可选 AI 回复（例如 ai_response 变量）。workflow_completed 用它把业务回复交给客户端，而不是引擎状态。</summary>
        public String AiResponse { get; set; }
        /// <summary>
        /// 获取或设置 ExceptionType。
        /// </summary>
        public String ExceptionType { get; set; }

        /// <summary>
        /// 流程启动返回的新实例Id
        /// </summary>
        public string ProcessInstanceIdStarted { get; set; }

        /// <summary>裂变批次办结结论。部分明细驳回后其余到 End 时为 Partial。</summary>
        public string FinishOutcome { get; set; }

        /// <summary>
        /// 流程做回退处理时，返回的任务接收人信息
        /// </summary>
        public WfBackwardTaskReceiver BackwardTaskReceiver { get; set; }

        /// <summary>
        /// 流程回退时返回参数
        /// </summary>
        public ReturnDataContext ReturnDataContext { get; set; }  
        /// <summary>
        /// 初始化 WfExecutedResult 的新实例。
        /// </summary>
        public WfExecutedResult()
        {
            Status = WfExecutedStatus.Default;
            Message = string.Empty;
        }

        /// <summary>
        /// 缺省方法
        /// </summary>
        /// <returns></returns>
        public static WfExecutedResult Default()
        {
            return new WfExecutedResult();
        }

        /// <summary>应用 Gate <see cref="HookResult.Reject"/>，不包 runprocess.error 模板。</summary>
        public void ApplyGateReject(HookResult gateResult)
        {
            if (gateResult == null || gateResult.IsOk)
                return;

            Status = WfExecutedStatus.Failed;
            Message = gateResult.Message ?? string.Empty;
            ValidationCode = gateResult.Code;
            ValidationDetails = gateResult.Details != null
                ? new List<HookValidationItem>(gateResult.Details)
                : null;
        }

        /// <summary>Gate 业务拒绝（§14 #9：Status=Failed 且带 ValidationCode，非新枚举值）。</summary>
        public bool IsValidationReject() =>
            Status == WfExecutedStatus.Failed && ValidationCode != null;

        /// <summary>同 <see cref="IsValidationReject"/>，供 API 语义命名。</summary>
        public bool IsBusinessValidationFailure() => IsValidationReject();

        /// <summary>R4：办理人管道拒绝（带 <see cref="ReasonCode"/>）。</summary>
        public bool IsAssigneeReject() =>
            !string.IsNullOrEmpty(ReasonCode)
            && (Status == WfExecutedStatus.Failed || Status == WfExecutedStatus.Exception);

        /// <summary>写入办理人拒绝结果。</summary>
        public void ApplyAssigneeException(WfAssigneeException ex)
        {
            if (ex == null) return;
            Status = WfExecutedStatus.Failed;
            Message = ex.Message ?? string.Empty;
            ReasonCode = ex.ReasonCode;
            ExceptionType = ex.ReasonCode;
        }
    }

    /// <summary>
    /// 状态执行枚举类型
    /// </summary>
    public enum WfExecutedStatus
    {
        /// <summary>
        /// 默认
        /// </summary>
        Default = 0,

        /// <summary>
        /// 成功
        /// </summary>
        Success = 1,

        /// <summary>
        /// 失败
        /// </summary>
        Failed = 2,

        /// <summary>
        /// 异常
        /// </summary>
        Exception = 3
    }

    /// <summary>
    /// 异常类型类
    /// </summary>
    public class WfExceptionType
    {
        //流程启动异常信息
        //Process startup exception information
        /// <summary>
        /// Started_IsRunningAlready。
        /// </summary>
        public const string Started_IsRunningAlready = "Started_IsRunningAlready";
        /// <summary>
        /// Started_NoneExactlyProcessId。
        /// </summary>
        public const string Started_NoneExactlyProcessId = "Started_NoneExactlyProcessId";
        /// <summary>
        /// Started_BizPKRequired：发起缺 BizPK（且无 PI）无法建实例锁键。
        /// </summary>
        public const string Started_BizPKRequired = "BizPKRequired";

        //流程运行异常信息
        //Process running exception information
        /// <summary>
        /// RunApp_ErrorArguments。
        /// </summary>
        public const string RunApp_ErrorArguments = "RunApp_ErrorArguments";
        /// <summary>
        /// RunApp_HasNoTask。
        /// </summary>
        public const string RunApp_HasNoTask = "RunApp_HasNoTask";
        /// <summary>
        /// RunApp_OverTasks。
        /// </summary>
        public const string RunApp_OverTasks = "RunApp_OverTasks";
        /// <summary>
        /// RunApp_RuntimeError。
        /// </summary>
        public const string RunApp_RuntimeError = "RunApp_RuntimeError";
        /// <summary>
        /// RunApp_NotInRunning。
        /// </summary>
        public const string RunApp_NotInRunning = "RunApp_NotInRunning";
        /// <summary>
        /// RunApp_VariableRequiredFailed。
        /// </summary>
        public const string RunApp_VariableRequiredFailed = "RunApp_VariableRequiredFailed";

        //流程跳转异常信息
        //Process jump execption information
        /// <summary>
        /// Jump_ErrorArguments。
        /// </summary>
        public const string Jump_ErrorArguments = "Jump_ErrorArguments";
        /// <summary>
        /// Jump_OverOneStep。
        /// </summary>
        public const string Jump_OverOneStep = "Jump_OverOneStep";
        /// <summary>
        /// Jump_NotActivityBackCompleted。
        /// </summary>
        public const string Jump_NotActivityBackCompleted = "Jump_NotActivityBackCompleted";
        /// <summary>
        /// Jump_OtherError。
        /// </summary>
        public const string Jump_OtherError = "Jump_OtherError";
        /// <summary>
        /// Jump/Close 无 TaskId 且存在多个打开运行节点，禁止静默 First。
        /// </summary>
        public const string Jump_AmbiguousRunningNode = "Jump_AmbiguousRunningNode";

        //流程撤销异常信息
        //Process withdraw exception information
        /// <summary>
        /// Withdraw_ErrorArguments。
        /// </summary>
        public const string Withdraw_ErrorArguments = "Withdraw_ErrorArguments";
        /// <summary>
        /// Withdraw_NotInReady。
        /// </summary>
        public const string Withdraw_NotInReady = "Withdraw_NotInReady";
        /// <summary>
        /// Withdraw_NotCreatedByMine。
        /// </summary>
        public const string Withdraw_NotCreatedByMine = "Withdraw_NotCreatedByMine";
        /// <summary>
        /// Withdraw_HasTooMany。
        /// </summary>
        public const string Withdraw_HasTooMany = "Withdraw_HasTooMany";
        /// <summary>
        /// Withdraw_PreviousIsEndNode。
        /// </summary>
        public const string Withdraw_PreviousIsEndNode = "Withdraw_PreviousIsEndNode";
        /// <summary>
        /// Withdraw_SignTogetherNotAllowed。
        /// </summary>
        public const string Withdraw_SignTogetherNotAllowed = "Withdraw_SignTogetherNotAllowed";
        /// <summary>
        /// Withdraw_IsLoopNode。
        /// </summary>
        public const string Withdraw_IsLoopNode = "Withdraw_IsLoopNode";
        
        //流程退回异常信息
        //Process sendback exception information
        /// <summary>
        /// Sendback_NotTaskNode。
        /// </summary>
        public const string Sendback_NotTaskNode = "Sendback_NotTaskNode";
        /// <summary>
        /// Sendback_IsLoopNode。
        /// </summary>
        public const string Sendback_IsLoopNode = "Sendback_IsLoopNode";
        /// <summary>
        /// Sendback_NotInRunning。
        /// </summary>
        public const string Sendback_NotInRunning = "Sendback_NotInRunning";
        /// <summary>
        /// Sendback_NotMineTask。
        /// </summary>
        public const string Sendback_NotMineTask = "NotMineTask";
        /// <summary>
        /// Sendback_IsNull。
        /// </summary>
        public const string Sendback_IsNull = "Sendback_IsNull";
        /// <summary>
        /// Sendback_IsTooManyPrevious。
        /// </summary>
        public const string Sendback_IsTooManyPrevious = "Sendback_IsTooManyPrevious";
        /// <summary>
        /// Sendback_NotContainedInPreviousOrStartNode。
        /// </summary>
        public const string Sendback_NotContainedInPreviousOrStartNode = "Sendback_NotContainedInPreviousOrStartNode";
        /// <summary>
        /// Sendback_IsStartNode。
        /// </summary>
        public const string Sendback_IsStartNode = "Sendback_IsStartNode";
        /// <summary>
        /// Sendback_HasTooManyRunningParallel。
        /// </summary>
        public const string Sendback_HasTooManyRunningParallel = "Sendback_HasTooManyRunningParallel";

        //流程返送异常信息
        //Process resend exception information
        /// <summary>
        /// Resend_NotTaskNode。
        /// </summary>
        public const string Resend_NotTaskNode = "Resend_NotTaskNode";
        /// <summary>
        /// Resend_WithoutBackSourceNode。
        /// </summary>
        public const string Resend_WithoutBackSourceNode = "Resend_WithoutBackSourceNode";

        //流程返签异常信息
        //Process reverse exception information
        /// <summary>
        /// Reverse_ErrorArguments。
        /// </summary>
        public const string Reverse_ErrorArguments = "Reverse_ErrorArguments";
        /// <summary>
        /// Reverse_NotInCompleted：实例不在可返签终态（Completed/Terminated/Canceled/Discarded）。
        /// </summary>
        public const string Reverse_NotInCompleted = "Reverse_NotInCompleted";
        /// <summary>
        /// Reverse_NotMineTask：非结束前最后人工办理人且非 AdminOps。
        /// </summary>
        public const string Reverse_NotMineTask = "Reverse_NotMineTask";

        //流程加签异常信息
        //Process sign forward exception information
        /// <summary>
        /// SignForward_ErrorArguments。
        /// </summary>
        public const string SignForward_ErrorArguments = "SignForward_ErrorArguments";
        /// <summary>
        /// SignForward_NoneSigners。
        /// </summary>
        public const string SignForward_NoneSigners = "SignForward_NoneSigners";
        /// <summary>
        /// SignForward_RuntimeError。
        /// </summary>
        public const string SignForward_RuntimeError = "SignForward_RuntimeError";

        // 转办
        /// <summary>
        /// Transfer_ErrorArguments。
        /// </summary>
        public const string Transfer_ErrorArguments = "Transfer_ErrorArguments";
        /// <summary>
        /// Transfer_NoneTargets。
        /// </summary>
        public const string Transfer_NoneTargets = "Transfer_NoneTargets";
        /// <summary>
        /// Transfer_NotMineTask。
        /// </summary>
        public const string Transfer_NotMineTask = "Transfer_NotMineTask";
        /// <summary>
        /// Transfer_NotInRunning。
        /// </summary>
        public const string Transfer_NotInRunning = "Transfer_NotInRunning";
        /// <summary>
        /// Transfer_TargetHasOpen。
        /// </summary>
        public const string Transfer_TargetHasOpen = "Transfer_TargetHasOpen";
        /// <summary>
        /// Transfer_RuntimeError。
        /// </summary>
        public const string Transfer_RuntimeError = "Transfer_RuntimeError";

        // 减签
        /// <summary>
        /// RemoveAssignee_ErrorArguments。
        /// </summary>
        public const string RemoveAssignee_ErrorArguments = "RemoveAssignee_ErrorArguments";
        /// <summary>
        /// RemoveAssignee_NoneTargets。
        /// </summary>
        public const string RemoveAssignee_NoneTargets = "RemoveAssignee_NoneTargets";
        /// <summary>
        /// RemoveAssignee_NotInRunning。
        /// </summary>
        public const string RemoveAssignee_NotInRunning = "RemoveAssignee_NotInRunning";
        /// <summary>
        /// RemoveAssignee_LastAssignee。
        /// </summary>
        public const string RemoveAssignee_LastAssignee = "RemoveAssignee_LastAssignee";
        /// <summary>
        /// RemoveAssignee_RuntimeError。
        /// </summary>
        public const string RemoveAssignee_RuntimeError = "RemoveAssignee_RuntimeError";

        // 认领 / 承办（TakeOn）
        /// <summary>
        /// TakeOn_ErrorArguments。
        /// </summary>
        public const string TakeOn_ErrorArguments = "TakeOn_ErrorArguments";
        /// <summary>
        /// TakeOn_LeaveNotAllowed。
        /// </summary>
        public const string TakeOn_LeaveNotAllowed = "TakeOn_LeaveNotAllowed";
        /// <summary>
        /// TakeOn_NotInRunning。
        /// </summary>
        public const string TakeOn_NotInRunning = "TakeOn_NotInRunning";
        /// <summary>
        /// TakeOn_NotMineTask。
        /// </summary>
        public const string TakeOn_NotMineTask = "TakeOn_NotMineTask";
        /// <summary>
        /// TakeOn_RuntimeError。
        /// </summary>
        public const string TakeOn_RuntimeError = "TakeOn_RuntimeError";
        /// <summary>
        /// TakeOnLeaveNotAllowed。
        /// </summary>
        public const string TakeOnLeaveNotAllowed = "TakeOnLeaveNotAllowed";

        /// <summary>汇聚已离开，迟到令牌明确拒绝（lateArrival=Reject）。</summary>
        public const string JoinAlreadyLeft = "JoinAlreadyLeft";

        /// <summary>Join 管道 Reject（非等待他人）。</summary>
        public const string JoinRejected = "JoinRejected";

        /// <summary>NodeMediatorBackward 误入 ExecuteWorkItem（应永不路由）。</summary>
        public const string BackwardMediator_ExecuteNotAllowed = "BackwardMediator_ExecuteNotAllowed";

        /// <summary>EOrJoin 未配置 JoinPassType。</summary>
        public const string EOrJoinPassTypeRequired = "EOrJoinPassTypeRequired";

        /// <summary>RequireTrustedAdminOps 开启时，未 Elevate 的 AdminOps 被拒绝。</summary>
        public const string AdminOpsNotTrusted = "AdminOpsNotTrusted";

        // 改派
        /// <summary>
        /// ChangeAssignee_ErrorArguments。
        /// </summary>
        public const string ChangeAssignee_ErrorArguments = "ChangeAssignee_ErrorArguments";
        /// <summary>
        /// ChangeAssignee_NoneTargets。
        /// </summary>
        public const string ChangeAssignee_NoneTargets = "ChangeAssignee_NoneTargets";
        /// <summary>
        /// ChangeAssignee_NotInRunning。
        /// </summary>
        public const string ChangeAssignee_NotInRunning = "ChangeAssignee_NotInRunning";
        /// <summary>
        /// ChangeAssignee_RuntimeError。
        /// </summary>
        public const string ChangeAssignee_RuntimeError = "ChangeAssignee_RuntimeError";

        // 加人（扁节点追加普通办理人）
        /// <summary>
        /// AddAssignee_ErrorArguments。
        /// </summary>
        public const string AddAssignee_ErrorArguments = "AddAssignee_ErrorArguments";
        /// <summary>
        /// AddAssignee_NoneTargets。
        /// </summary>
        public const string AddAssignee_NoneTargets = "AddAssignee_NoneTargets";
        /// <summary>
        /// AddAssignee_NotInRunning。
        /// </summary>
        public const string AddAssignee_NotInRunning = "AddAssignee_NotInRunning";
        /// <summary>
        /// AddAssignee_NotFlatNode。
        /// </summary>
        public const string AddAssignee_NotFlatNode = "AddAssignee_NotFlatNode";
        /// <summary>
        /// AddAssignee_AlreadyAssignee。
        /// </summary>
        public const string AddAssignee_AlreadyAssignee = "AddAssignee_AlreadyAssignee";
        /// <summary>
        /// AddAssignee_RuntimeError。
        /// </summary>
        public const string AddAssignee_RuntimeError = "AddAssignee_RuntimeError";

        // 协办（扁节点追加协办席，不锁主办）
        /// <summary>
        /// AddAssist_ErrorArguments。
        /// </summary>
        public const string AddAssist_ErrorArguments = "AddAssist_ErrorArguments";
        /// <summary>
        /// AddAssist_NoneTargets。
        /// </summary>
        public const string AddAssist_NoneTargets = "AddAssist_NoneTargets";
        /// <summary>
        /// AddAssist_NotInRunning。
        /// </summary>
        public const string AddAssist_NotInRunning = "AddAssist_NotInRunning";
        /// <summary>
        /// AddAssist_NotFlatNode。
        /// </summary>
        public const string AddAssist_NotFlatNode = "AddAssist_NotFlatNode";
        /// <summary>
        /// AddAssist_AlreadyAssignee。
        /// </summary>
        public const string AddAssist_AlreadyAssignee = "AddAssist_AlreadyAssignee";
        /// <summary>
        /// AddAssist_RuntimeError。
        /// </summary>
        public const string AddAssist_RuntimeError = "AddAssist_RuntimeError";

        // 知会（扁节点追加知会席，不锁主办）
        /// <summary>
        /// AddInform_ErrorArguments。
        /// </summary>
        public const string AddInform_ErrorArguments = "AddInform_ErrorArguments";
        /// <summary>
        /// AddInform_NoneTargets。
        /// </summary>
        public const string AddInform_NoneTargets = "AddInform_NoneTargets";
        /// <summary>
        /// AddInform_NotInRunning。
        /// </summary>
        public const string AddInform_NotInRunning = "AddInform_NotInRunning";
        /// <summary>
        /// AddInform_NotFlatNode。
        /// </summary>
        public const string AddInform_NotFlatNode = "AddInform_NotFlatNode";
        /// <summary>
        /// AddInform_AlreadyAssignee。
        /// </summary>
        public const string AddInform_AlreadyAssignee = "AddInform_AlreadyAssignee";
        /// <summary>
        /// AddInform_RuntimeError。
        /// </summary>
        public const string AddInform_RuntimeError = "AddInform_RuntimeError";

        // 催办
        /// <summary>
        /// Urge_ErrorArguments。
        /// </summary>
        public const string Urge_ErrorArguments = "Urge_ErrorArguments";
        /// <summary>
        /// Urge_NoOpenTasks。
        /// </summary>
        public const string Urge_NoOpenTasks = "Urge_NoOpenTasks";
        /// <summary>
        /// Urge_NotInRunning。
        /// </summary>
        public const string Urge_NotInRunning = "Urge_NotInRunning";
        /// <summary>
        /// Urge_RuntimeError。
        /// </summary>
        public const string Urge_RuntimeError = "Urge_RuntimeError";

        // 委派
        /// <summary>
        /// Delegate_ErrorArguments。
        /// </summary>
        public const string Delegate_ErrorArguments = "Delegate_ErrorArguments";
        /// <summary>
        /// Delegate_NoneTargets。
        /// </summary>
        public const string Delegate_NoneTargets = "Delegate_NoneTargets";
        /// <summary>
        /// Delegate_NotMineTask。
        /// </summary>
        public const string Delegate_NotMineTask = "Delegate_NotMineTask";
        /// <summary>
        /// Delegate_NotInRunning。
        /// </summary>
        public const string Delegate_NotInRunning = "Delegate_NotInRunning";
        /// <summary>
        /// Delegate_Nested。
        /// </summary>
        public const string Delegate_Nested = "Delegate_Nested";
        /// <summary>
        /// Delegate_RuntimeError。
        /// </summary>
        public const string Delegate_RuntimeError = "Delegate_RuntimeError";

        // 沟通 / 阅办 / 收回
        /// <summary>
        /// Consult_ErrorArguments。
        /// </summary>
        public const string Consult_ErrorArguments = "Consult_ErrorArguments";
        /// <summary>
        /// Consult_NoneTargets。
        /// </summary>
        public const string Consult_NoneTargets = "Consult_NoneTargets";
        /// <summary>
        /// Consult_NotMineTask。
        /// </summary>
        public const string Consult_NotMineTask = "Consult_NotMineTask";
        /// <summary>
        /// Consult_NotInRunning。
        /// </summary>
        public const string Consult_NotInRunning = "Consult_NotInRunning";
        /// <summary>
        /// Consult_RuntimeError。
        /// </summary>
        public const string Consult_RuntimeError = "Consult_RuntimeError";
        /// <summary>
        /// Acknowledge_ErrorArguments。
        /// </summary>
        public const string Acknowledge_ErrorArguments = "Acknowledge_ErrorArguments";
        /// <summary>
        /// Acknowledge_NotParticipant。
        /// </summary>
        public const string Acknowledge_NotParticipant = "Acknowledge_NotParticipant";
        /// <summary>
        /// Acknowledge_NotMineTask。
        /// </summary>
        public const string Acknowledge_NotMineTask = "Acknowledge_NotMineTask";
        /// <summary>
        /// Acknowledge_NotInRunning。
        /// </summary>
        public const string Acknowledge_NotInRunning = "Acknowledge_NotInRunning";
        /// <summary>
        /// Acknowledge_RuntimeError。
        /// </summary>
        public const string Acknowledge_RuntimeError = "Acknowledge_RuntimeError";
        /// <summary>
        /// RecallConsult_ErrorArguments。
        /// </summary>
        public const string RecallConsult_ErrorArguments = "RecallConsult_ErrorArguments";
        /// <summary>
        /// RecallConsult_NoneOpen。
        /// </summary>
        public const string RecallConsult_NoneOpen = "RecallConsult_NoneOpen";
        /// <summary>
        /// RecallConsult_NotMineTask。
        /// </summary>
        public const string RecallConsult_NotMineTask = "RecallConsult_NotMineTask";
        /// <summary>
        /// RecallConsult_RuntimeError。
        /// </summary>
        public const string RecallConsult_RuntimeError = "RecallConsult_RuntimeError";
        /// <summary>存在未关闭的沟通参与者，禁止推进/改责任。</summary>
        public const string ConsultPending = "ConsultPending";


        // 挂起 / 恢复
        /// <summary>
        /// Suspend_ErrorArguments。
        /// </summary>
        public const string Suspend_ErrorArguments = "Suspend_ErrorArguments";
        /// <summary>
        /// Suspend_RuntimeError。
        /// </summary>
        public const string Suspend_RuntimeError = "Suspend_RuntimeError";
        /// <summary>
        /// Resume_ErrorArguments。
        /// </summary>
        public const string Resume_ErrorArguments = "Resume_ErrorArguments";
        /// <summary>
        /// Resume_RuntimeError。
        /// </summary>
        public const string Resume_RuntimeError = "Resume_RuntimeError";

        // 取消 / 作废 / 终止
        /// <summary>
        /// Cancel_ErrorArguments。
        /// </summary>
        public const string Cancel_ErrorArguments = "Cancel_ErrorArguments";
        /// <summary>
        /// Cancel_RuntimeError。
        /// </summary>
        public const string Cancel_RuntimeError = "Cancel_RuntimeError";
        /// <summary>
        /// Discard_ErrorArguments。
        /// </summary>
        public const string Discard_ErrorArguments = "Discard_ErrorArguments";
        /// <summary>
        /// Discard_RuntimeError。
        /// </summary>
        public const string Discard_RuntimeError = "Discard_RuntimeError";
        /// <summary>
        /// Terminate_ErrorArguments。
        /// </summary>
        public const string Terminate_ErrorArguments = "Terminate_ErrorArguments";
        /// <summary>
        /// Terminate_RuntimeError。
        /// </summary>
        public const string Terminate_RuntimeError = "Terminate_RuntimeError";

        /// <summary>
        /// Lifecycle_NotAuthorized：非 AdminOps / 发起人 / 打开待办属主。
        /// </summary>
        public const string Lifecycle_NotAuthorized = "Lifecycle_NotAuthorized";

        /// <summary>SetTaskRead_NotMine：非本人打开待办且非 AdminOps。</summary>
        public const string SetTaskRead_NotMine = "SetTaskRead_NotMine";

        /// <summary>SetTaskRead_NotTodo：任务不在 Waiting|Reading，CAS 未命中。</summary>
        public const string SetTaskRead_NotTodo = "SetTaskRead_NotTodo";

        /// <summary>SetTaskRead_ActivityNotRunnable：活动非 Ready/Running，禁止抬回 Running。</summary>
        public const string SetTaskRead_ActivityNotRunnable = "SetTaskRead_ActivityNotRunnable";
    }
}

