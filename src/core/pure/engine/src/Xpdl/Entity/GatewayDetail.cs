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
        public GatewaySplitJoinTypeEnum SplitJoinType { get; set; }

        public GatewayDirectionEnum DirectionType { get; set; }

        public GatewayJoinPassEnum JoinPassType { get; set; }

    }
}
