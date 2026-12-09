using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 网关明细
    /// </summary>
    public class GatewayDetail
    {
        /// <summary>
        /// 获取或设置 SplitJoinType。
        /// </summary>
        public GatewaySplitJoinTypeEnum SplitJoinType { get; set; }

        /// <summary>
        /// 获取或设置 DirectionType。
        /// </summary>
        public GatewayDirectionEnum DirectionType { get; set; }

        /// <summary>
        /// 获取或设置 JoinPassType。
        /// </summary>
        public GatewayJoinPassEnum JoinPassType { get; set; }

    }
}
