using sailflow.xml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// 流程模板：名称、类型与内容正文（用于新建流程等场景）。
    /// </summary>
    public class ProcessTemplate
    {
        /// <summary>模板名称。</summary>
        public string TemplateName { get; set; }
        /// <summary>模板类型。</summary>
        public ProcessTemplateType TemplateType { get; set; }
        /// <summary>模板内容。</summary>
        public string Content { get; set; }
    }
}
