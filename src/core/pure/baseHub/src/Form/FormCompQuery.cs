using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.hub.Form
{
    /// <summary>
    /// 根据流程信息查询表单
    /// </summary>
    public class FormCompQuery
    {
        public string ProcessId { get; set; }
        public string Version { get; set; }
    }
}
