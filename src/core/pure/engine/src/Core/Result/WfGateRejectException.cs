using System;
using System.Collections.Generic;
using sailflow.hooks;

namespace sailflow.result
{
    /// <summary>子流程 Start Gate 业务拒绝。由 Runtime 收成 Failed + ValidationCode，不包引擎事故。</summary>
    public sealed class WfGateRejectException : Exception
    {
        public WfGateRejectException(WfExecutedResult result)
            : base(result?.Message ?? "Sub-process Start Gate rejected.")
        {
            ValidationCode = result?.ValidationCode;
            ValidationDetails = result?.ValidationDetails != null
                ? new List<HookValidationItem>(result.ValidationDetails)
                : null;
        }

        public string ValidationCode { get; }

        public IList<HookValidationItem> ValidationDetails { get; }

        public void ApplyTo(WfExecutedResult result)
        {
            if (result == null)
                return;
            result.Status = WfExecutedStatus.Failed;
            result.Message = Message ?? string.Empty;
            result.ValidationCode = ValidationCode;
            result.ValidationDetails = ValidationDetails;
            result.ExceptionType = null;
        }
    }
}
