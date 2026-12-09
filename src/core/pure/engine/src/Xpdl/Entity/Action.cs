using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.xml;


namespace sailflow.xml
{
    /// <summary>
    /// 操作实体
    /// </summary>
    public class Action
    {
        #region Property
        public ActionTypeEnum ActionType { get; set; }
        public FireTypeEnum FireType { get; set; }
        public ActionMethodEnum ActionMethod { get; set; }
        public SubMethodEnum SubMethod { get; set; }
        public string Arguments { get; set; }
        public string Expression { get; set; }
        public MethodInfo MethodInfo { get; set; }
        public CodeInfo CodeInfo { get; set; }
        #endregion
    }

    /// <summary>
    /// 反射组件方法
    /// </summary>
    public class MethodInfo
    {
        /// <summary>
        /// 程序集全名
        /// </summary>
        public string AssemblyFullName { get; set; }

        /// <summary>
        /// 类全名
        /// </summary>
        public string TypeFullName { get; set; }

        /// <summary>
        /// 类构造参数
        /// </summary>
        public object[] ConstructorParameters { get; set; }

        /// <summary>
        /// 方法名
        /// </summary>
        public string MethodName { get; set; }

        /// <summary>
        /// 方法参数
        /// </summary>
        public object[] MethodParameters { get; set; }
    }

    /// <summary>
    /// 代码信息
    /// </summary>
    public class CodeInfo
    {
        /// <summary>
        /// 脚本代码文本
        /// </summary>
        public string CodeText { get; set; }
    }
}
