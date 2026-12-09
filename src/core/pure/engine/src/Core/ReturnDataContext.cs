using System;

namespace sailflow.run{
    /// <summary>
    /// 回退返回的参数类
    /// </summary>
    public class ReturnDataContext
    {
        /// <summary>
        /// 获取或设置 ActivityInstanceId。
        /// </summary>
        public string ActivityInstanceId { get; set; }
        /// <summary>
        /// 获取或设置 ProcessInstanceId。
        /// </summary>
        public string ProcessInstanceId { get; set; }
    }
}
