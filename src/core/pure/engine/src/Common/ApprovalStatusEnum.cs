using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// Approval Status
    /// 审批状态
    /// </summary>
    public enum ApprovalStatusEnum
    {
        /// <summary>
        /// Refused
        /// 拒绝
        /// </summary>
        Refused = -1,

        /// <summary>
        /// Null (default)
        /// 默认
        /// </summary>
        Null = 0,

        /// <summary>
        /// Agreed
        /// 同意
        /// </summary>
        Agreed = 1,

        /// <summary>
        /// Abstain
        /// 弃权（不计 A/R，仍入分母）
        /// </summary>
        Abstain = 2,
    }
}
