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
        /// <summary>
        /// 获取或设置 Method。
        /// </summary>
        public ServiceMethodEnum Method { get; set; }
        /// <summary>
        /// 获取或设置 SubMethod。
        /// </summary>
        public SubMethodEnum SubMethod { get; set; }
        /// <summary>
        /// 获取或设置 Arguments。
        /// </summary>
        public string Arguments { get; set; }
        /// <summary>
        /// 获取或设置 Expression。
        /// </summary>
        public string Expression { get; set; }
        /// <summary>
        /// 反射方法配置信息
        /// </summary>
        public MethodInfo MethodInfo { get; set; }
    }
}
