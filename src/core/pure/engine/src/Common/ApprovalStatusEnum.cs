using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// 审批状态
    /// </summary>
    public enum ApprovalStatusEnum
    {
        /// <summary>
        /// 拒绝
        /// </summary>
        Refused = -1,

        /// <summary>
        /// 默认
        /// </summary>
        Null = 0,

        /// <summary>
        /// 同意
        /// </summary>
        Agreed = 1,

        /// <summary>
        /// 弃权（不计 A/R，仍入分母）
        /// </summary>
        Abstain = 2,
    }

    /// <summary>审批态空值判定：库 NULL 与枚举 Null(0) 等价。</summary>
    public static class ApprovalStatusHelper
    {
        /// <summary>未表态：<c>null</c> 或 <see cref="ApprovalStatusEnum.Null"/>。</summary>
        public static bool IsUnset(short? status) =>
            !status.HasValue || status.Value == (short)ApprovalStatusEnum.Null;
    }
}
