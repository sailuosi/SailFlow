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
        None = 0,

        LocalService = 1,

        CSharpLibrary = 2,

        WebApi = 3,

        SQL = 5,

        StoreProcedure = 7,

        Script = 9,

        Python = 11,

        PlugIn = 13
    }

    /// <summary>
    /// 子方法类型
    /// </summary>
    public enum SubMethodEnum
    {
        None = 0,

        HttpGet = 1,

        HttpPost = 2,

        HttpPut = 3,

        HttpDelete = 4
    }
}
