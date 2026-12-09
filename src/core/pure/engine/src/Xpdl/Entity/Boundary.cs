using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 边界
    /// </summary>
    public class Boundary
    {
        /// <summary>
        /// 获取或设置 EventTriggerType。
        /// </summary>
        public EventTriggerEnum EventTriggerType { get; set; }
        /// <summary>
        /// 获取或设置 Expression。
        /// </summary>
        public string Expression { get; set; }
    }
}
