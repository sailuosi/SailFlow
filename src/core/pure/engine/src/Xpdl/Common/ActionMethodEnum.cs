using System;
using System.Collections.Generic;
using System.Text;

namespace sailflow.xml
{
    /// <summary>
    /// 动作方法类型
    /// </summary>
    public enum ActionMethodEnum
    {
        /// <summary>
        /// None。
        /// </summary>
        None = 0,

        /// <summary>
        /// LocalService。
        /// </summary>
        LocalService = 1,

        /// <summary>
        /// CSharpLibrary。
        /// </summary>
        CSharpLibrary = 2,

        /// <summary>
        /// WebApi。
        /// </summary>
        WebApi = 3,

        /// <summary>
        /// SQL。
        /// </summary>
        SQL = 5,

        /// <summary>
        /// StoreProcedure。
        /// </summary>
        StoreProcedure = 7,

        /// <summary>
        /// Script。
        /// </summary>
        Script = 9,

        /// <summary>
        /// Python。
        /// </summary>
        Python = 11,

        /// <summary>
        /// PlugIn。
        /// </summary>
        PlugIn = 13
    }

    /// <summary>
    /// 子方法类型
    /// </summary>
    public enum SubMethodEnum
    {
        /// <summary>
        /// None。
        /// </summary>
        None = 0,

        /// <summary>
        /// HttpGet。
        /// </summary>
        HttpGet = 1,

        /// <summary>
        /// HttpPost。
        /// </summary>
        HttpPost = 2,

        /// <summary>
        /// HttpPut。
        /// </summary>
        HttpPut = 3,

        /// <summary>
        /// HttpDelete。
        /// </summary>
        HttpDelete = 4
    }
}
