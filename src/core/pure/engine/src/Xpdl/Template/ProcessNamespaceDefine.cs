using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// BPMN / BPMNDI / sailflow（sf）命名空间前缀与 URI、常用节点名常量。
    /// </summary>
    public class ProcessNamespaceDefine
    {
        #region Static variables
        /// <summary>BPMN 命名空间前缀。</summary>
        public static readonly string m_namespace_prefix_bpmn = "bpmn";
        /// <summary>BPMNDI 命名空间前缀。</summary>
        public static readonly string m_namespace_prefix_bpmndi = "bpmndi";
        /// <summary>DI 命名空间前缀。</summary>
        public static readonly string m_namespace_prefix_di = "di";
        /// <summary>DC 命名空间前缀。</summary>
        public static readonly string m_namespace_prefix_dc = "dc";
        /// <summary>sailflow（sf）命名空间前缀。</summary>
        public static readonly string m_namespace_prefix_sf = "sf";

        /// <summary>BPMN MODEL 命名空间 URI。</summary>
        public static readonly string m_namespace_uri_bpmn = "http://www.omg.org/spec/BPMN/20100524/MODEL";
        /// <summary>BPMNDI 命名空间 URI。</summary>
        public static readonly string m_namespace_uri_bpmndi = "http://www.omg.org/spec/BPMN/20100524/DI";
        /// <summary>DI 命名空间 URI。</summary>
        public static readonly string m_namespace_uri_di = "http://www.omg.org/spec/DD/20100524/DI";
        /// <summary>DC 命名空间 URI。</summary>
        public static readonly string m_namespace_uri_dc = "http://www.omg.org/spec/DD/20100524/DC";
        /// <summary>sailflow 扩展命名空间 URI。</summary>
        public static readonly string m_namespace_uri_sf = "http://www.sailflow.com/schema/sf";
        /// <summary>目标命名空间 URI（bpmn.io）。</summary>
        public static readonly string m_namespace_uri_target = "http://bpmn.io/schema/bpmn";
        /// <summary>XML Schema Instance 命名空间 URI。</summary>
        public static readonly string m_namespace_uri_xsi = "http://www.w3.org/2001/XMLSchema-instance";

        /// <summary>BPMN process 节点名。</summary>
        public static readonly string m_bpmn_node_process = "bpmn:process";
        /// <summary>BPMNDI Diagram 节点名。</summary>
        public static readonly string m_bpmndi_node_diagram = "bpmndi:BPMNDiagram";
        /// <summary>BPMNDI Plane 节点名。</summary>
        public static readonly string m_bpmndi_node_plane = "bpmndi:BPMNPlane";
        #endregion
    }
}
