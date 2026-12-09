using System.Collections.Generic;
using System.Linq;

namespace sailflow.hooks
{
    /// <summary>
    /// Gate 校验结果；Reject 映射到 <see cref="sailflow.result.WfExecutedResult"/>，不当事故异常。
    /// </summary>
    public sealed class HookResult
    {
        /// <summary>
        /// 获取或设置 IsOk。
        /// </summary>
        public bool IsOk { get; init; }
        /// <summary>
        /// 获取或设置 Message。
        /// </summary>
        public string Message { get; init; }
        /// <summary>
        /// 获取或设置 Code。
        /// </summary>
        public string Code { get; init; }
        /// <summary>
        /// 获取或设置 Details。
        /// </summary>
        public IReadOnlyList<HookValidationItem> Details { get; init; }

        /// <summary>
        /// Ok。
        /// </summary>
        public static HookResult Ok() => new() { IsOk = true };

        /// <summary>
        /// Reject。
        /// </summary>
        public static HookResult Reject(
            string message,
            string code = null,
            IEnumerable<HookValidationItem> details = null) =>
            new()
            {
                IsOk = false,
                Message = message,
                Code = code,
                Details = details?.ToList()
            };
    }

    /// <summary>结构化校验明细（可选表单字段）。</summary>
    public sealed class HookValidationItem
    {
        /// <summary>
        /// 获取或设置 Field。
        /// </summary>
        public string Field { get; init; }
        /// <summary>
        /// 获取或设置 Message。
        /// </summary>
        public string Message { get; init; }
    }
}
