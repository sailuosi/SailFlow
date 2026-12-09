using sailflow.xml;
using sailflow.data;


namespace sailflow.run{
    /// <summary>
    /// 节点连接线上下文
    /// </summary>
    public class LinkContext
    {
        /// <summary>
        /// 获取或设置 FromActivity。
        /// </summary>
        public Activity FromActivity { get; set; }
        /// <summary>
        /// 获取或设置 FromActivityInstance。
        /// </summary>
        public ActivityInstanceEntity FromActivityInstance { get; set; }
        /// <summary>
        /// 获取或设置 CurrentActivity。
        /// </summary>
        public Activity CurrentActivity { get; set; }
        /// <summary>
        /// 获取或设置 CurrentActivityInstance。
        /// </summary>
        public ActivityInstanceEntity CurrentActivityInstance { get; set; } 
    }
}
