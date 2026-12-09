using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// 流程图形载体：名称/编码/版本与图体（BPMN XML 等）。
    /// </summary>
    public class ProcessGraph
    {
        /// <summary>图体内容（通常为 BPMN XML）。</summary>
        public string Body { get; set; }
        /// <summary>流程名称。</summary>
        public string Name { get; set; }
        /// <summary>流程编码。</summary>
        public string Code { get; set; }
        /// <summary>版本号。</summary>
        public string Version { get; set; }
    }
}
