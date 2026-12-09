using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 连线上的条件明细
    /// </summary>
    public class ConditionDetail
    {
        /// <summary>
        /// 获取或设置 ConditionType。
        /// </summary>
        public ConditionTypeEnum ConditionType
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 ConditionText。
        /// </summary>
        public string ConditionText
        {
            get;
            set;
        }
    }
}
