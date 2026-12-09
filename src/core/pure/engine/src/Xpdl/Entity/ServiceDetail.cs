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
    /// 服务明细
    /// </summary>
    public class ServiceDetail
    {
        public ServiceMethodEnum Method { get; set; }
        public SubMethodEnum SubMethod { get; set; }
        public string Arguments { get; set; }
        public string Expression { get; set; }
        /// <summary>
        /// 反射方法配置信息
        /// </summary>
        public MethodInfo MethodInfo { get; set; }
    }
}
