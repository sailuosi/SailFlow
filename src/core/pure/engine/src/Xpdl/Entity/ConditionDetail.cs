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
        public ConditionTypeEnum ConditionType
        {
            get;
            set;
        }

        public string ConditionText
        {
            get;
            set;
        }
    }
}
