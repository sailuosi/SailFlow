using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.result
{
    /// <summary>
    /// 数据管理操作结果状态。
    /// </summary>
    public enum WfDataManagedStatusEnum
    {
        /// <summary>缺省/未判定。</summary>
        Default = 0,

        /// <summary>成功。</summary>
        Success = 1,

        /// <summary>业务失败。</summary>
        Failed = 2,

        /// <summary>异常失败。</summary>
        Exception = 3
    }
}
