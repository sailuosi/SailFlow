using System;
using System.Collections.Generic;
using System.Text;

namespace sailflow.xml
{
    /// <summary>
    /// 服务方法类型
    /// </summary>
    public enum ServiceMethodEnum
    {
        /// <summary>
        /// None。
        /// </summary>
        None = 0,

        /// <summary>
        /// WebApi。
        /// </summary>
        WebApi = 1,

        /// <summary>
        /// LocalService。
        /// </summary>
        LocalService = 2,

        /// <summary>
        /// CSharpLibrary。
        /// </summary>
        CSharpLibrary = 3,

        /// <summary>
        /// StoreProcedure。
        /// </summary>
        StoreProcedure = 4,

        /// <summary>
        /// 从委托注册表按 key 解析并调用的本地方法。
        /// </summary>
        LocalMethod = 5
    }
}
