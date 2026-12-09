using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 合并通过类型设置
    /// </summary>
    public enum GatewayJoinPassEnum : int
    {
        /// <summary>
        /// 空白
        /// </summary>
        None = 0,

        /// <summary>
        /// 满足分支数目，才可以通过
        /// </summary>
        Count = 1,

        /// <summary>
        /// 满足强制必须合并分支，才可以通过
        /// </summary>
        Forced = 2
    }
}
