using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.xml;


namespace sailflow.xml
{
    /// <summary>
    /// 脚本明细
    /// </summary>
    public class ScriptDetail
    {
        /// <summary>
        /// 获取或设置 Method。
        /// </summary>
        public ScriptMethodEnum Method { get; set; }
        /// <summary>
        /// 获取或设置 Arguments。
        /// </summary>
        public string Arguments { get; set; }
        /// <summary>
        /// 获取或设置 ScriptText。
        /// </summary>
        public string ScriptText { get; set; }
    }
}
