using System;
using System.Xml;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.data
{
    /// <summary>
    /// 流程定义 XPDL/BPMN 文件侧存储：按定义实体读 XmlDocument，或落盘保存。
    /// 与元数据表 <see cref="sailflow.storage.IProcessDefinitionStorage"/> 分离；实现可本地文件或库大字段。
    /// </summary>
    public interface IXPDLStorage
    {
        /// <summary>按流程定义实体读取 XML 文档。</summary>
        XmlDocument Read(ProcessEntity entity);
        /// <summary>将 XML 文档保存到指定路径。</summary>
        void Save(string filePath, XmlDocument xmlDoc);
    }
}
