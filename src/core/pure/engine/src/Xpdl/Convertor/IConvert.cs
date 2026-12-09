using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// BPMN/XPDL 节点转换器：将设计器节点片段转为引擎 <see cref="Activity"/> 实体。
    /// </summary>
    public interface IConvert
    {
       /// <summary>执行转换，返回活动实体。</summary>
       public Activity Convert();
    }
}
