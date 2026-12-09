using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 上一步节点匹配结果
    /// </summary>
    public class PreviousActivityMatchedResult
    {
        /// <summary>
        /// 获取或设置 PreviousCount。
        /// </summary>
        public Int32 PreviousCount { get; set; }
        /// <summary>
        /// 获取或设置 HasGatewayPassed。
        /// </summary>
        public Boolean HasGatewayPassed { get; set; }
        /// <summary>
        /// 获取或设置 PreviousActivityList。
        /// </summary>
        public IList<NodeView> PreviousActivityList { get; set; }
    }
}
