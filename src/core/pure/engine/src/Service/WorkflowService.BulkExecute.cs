using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;
using sailflow.utils;

namespace sailflow.service
{
    /// <summary>办理统一壳：Lane 之上按 List 调既有 XxxProcess（C8 / C27）。</summary>
    public partial class WorkflowService
    {
        /// <inheritdoc cref="IWorkflowService.ExecuteAsync"/>
        public Task<BulkExecutedResult> ExecuteAsync(
            FlowOperation operation,
            List<FlowCommandContext> items,
            BulkExecuteOptions opts = null,
            CancellationToken cancellationToken = default)
        {
            return BulkExecuteScheduler.RunAsync(
                items,
                opts,
                (ctx, ct) => DispatchVerbAsync(operation, ctx, ct),
                cancellationToken);
        }

        Task<WfExecutedResult> DispatchVerbAsync(
            FlowOperation operation,
            FlowCommandContext context,
            CancellationToken cancellationToken) =>
            operation switch
            {
                FlowOperation.Start => StartProcessAsync(context, cancellationToken),
                FlowOperation.Run => RunProcessAsync(context, cancellationToken),
                FlowOperation.Withdraw => WithdrawProcessAsync(context, cancellationToken),
                FlowOperation.SendBack => SendBackProcessAsync(context, cancellationToken),
                FlowOperation.Resend => ResendProcessAsync(context, cancellationToken),
                FlowOperation.Revise => ReviseProcessAsync(context, cancellationToken),
                FlowOperation.Reverse => ReverseProcessAsync(context, cancellationToken),
                FlowOperation.Reject => RejectProcessAsync(context, cancellationToken),
                FlowOperation.Close => CloseProcessAsync(context, cancellationToken),
                FlowOperation.Jump => JumpProcessAsync(context, JumpOptionEnum.Default, cancellationToken),
                FlowOperation.SignForward => SignForwardProcessAsync(context, cancellationToken),
                FlowOperation.Transfer => TransferProcessAsync(context, cancellationToken),
                FlowOperation.RemoveAssignee => RemoveAssigneeProcessAsync(context, cancellationToken),
                FlowOperation.TakeOn => TakeOnProcessAsync(context, cancellationToken),
                FlowOperation.ChangeAssignee => ChangeAssigneeProcessAsync(context, cancellationToken),
                FlowOperation.AddAssignee => AddAssigneeProcessAsync(context, cancellationToken),
                FlowOperation.AddAssist => AddAssistProcessAsync(context, cancellationToken),
                FlowOperation.AddInform => AddInformProcessAsync(context, cancellationToken),
                FlowOperation.Urge => UrgeProcessAsync(context, cancellationToken),
                FlowOperation.Delegate => DelegateProcessAsync(context, cancellationToken),
                FlowOperation.Consult => ConsultProcessAsync(context, cancellationToken),
                FlowOperation.Acknowledge => AcknowledgeProcessAsync(context, cancellationToken),
                FlowOperation.RecallConsult => RecallConsultProcessAsync(context, cancellationToken),
                FlowOperation.Suspend => SuspendProcessAsync(context, cancellationToken),
                FlowOperation.Resume => ResumeProcessAsync(context, cancellationToken),
                FlowOperation.Cancel => CancelProcessAsync(context, cancellationToken),
                FlowOperation.Discard => DiscardProcessAsync(context, cancellationToken),
                FlowOperation.Terminate => TerminateProcessAsync(context, cancellationToken),
                _ => Task.FromResult(Unsupported(operation)),
            };

        static WfExecutedResult Unsupported(FlowOperation operation) =>
            new()
            {
                Status = WfExecutedStatus.Failed,
                ReasonCode = "UnsupportedOperation",
                Message = "Bulk ExecuteAsync does not support operation " + operation + ".",
            };
    }
}
