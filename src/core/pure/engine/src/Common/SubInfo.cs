using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
     /// <summary>
     /// 子流程对象
     /// </summary>
    public class SubInfo
    {
        /// <summary>
        /// 子流程定义 Id
        /// </summary>
        public string SubProcessDefId
        {
            get;
            set;
        }

        /// <summary>
        /// 子流程 GUID
        /// </summary>
        public string SubProcessId
        {
            get;
            set;
        }

        /// <summary>
        /// 子流程名称
        /// </summary>
        public string SubProcessName
        {
            get;
            set;
        }

        /// <summary>
        /// 子流程类型
        /// </summary>
        public string SubType
        {
            get;
            set;
        }

        /// <summary>
        /// 子流程变量
        /// </summary>
        public string SubVar
        {
            get;
            set;
        }
    }
}
