using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 接收人
    /// </summary>
    public class Receiver
    {
        /// <summary>
        /// 获取或设置 ReceiverType。
        /// </summary>
        public ReceiverTypeEnum ReceiverType
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 Candidates。
        /// </summary>
        public int Candidates
        {
            get;
            set;
        }
    }
}
