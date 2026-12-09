using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.data;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 子流程节点
    /// </summary>
    public class SubProcessNode : NodeBase
    {
        /// <summary>
        /// 子流程标识
        /// </summary>
        public string SubProcessDefId { get; set; }
        /// <summary>
        /// 子流程标识
        /// </summary>
        public string SubProcessId { get; set; }
        /// <summary>
        /// 子流程ID的动态绑定变量名称
        /// </summary>
        public string SubVarName { get; set; }

        /// <summary>
        /// 内嵌子流程
        /// </summary>
        public Process SubProcessNested { get; set; }

        internal SubProcessNode(Activity activity) :
            base(activity)
        {

        }
    }
}
