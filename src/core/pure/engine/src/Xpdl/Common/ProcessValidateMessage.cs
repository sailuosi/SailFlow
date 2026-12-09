using System.Collections.Generic;

namespace sailflow.xml
{
    /// <summary>
    /// 结构化校验消息（路径下一跳 / 问题 / 摘要）。
    /// </summary>
    public class ProcessValidateMessage
    {
        /// <summary>级别：Info / Warning / Error</summary>
        public string Level { get; set; }

        /// <summary>代码：Summary / NextHop / Issue 等</summary>
        public string Code { get; set; }

        /// <summary>
        /// 获取或设置 Text。
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// 获取或设置 ActivityId。
        /// </summary>
        public string ActivityId { get; set; }

        /// <summary>
        /// 获取或设置 ActivityName。
        /// </summary>
        public string ActivityName { get; set; }

        /// <summary>
        /// 获取或设置 ActivityType。
        /// </summary>
        public string ActivityType { get; set; }

        /// <summary>
        /// 获取或设置 AssigneeResolveType。
        /// </summary>
        public string AssigneeResolveType { get; set; }

        /// <summary>
        /// 获取或设置 LeaveJudgeType。
        /// </summary>
        public string LeaveJudgeType { get; set; }

        /// <summary>
        /// 获取或设置 NextActivityIds。
        /// </summary>
        public IList<string> NextActivityIds { get; set; }

        /// <summary>
        /// 获取或设置 NextActivityNames。
        /// </summary>
        public IList<string> NextActivityNames { get; set; }

        /// <summary>示例："A:Pick/Collaborate; B:RoleGroup+Fixed/Race"</summary>
        public string NextAssigneeSummary { get; set; }

        /// <summary>
        /// 初始化 ProcessValidateMessage 的新实例。
        /// </summary>
        public ProcessValidateMessage()
        {
            Level = "Info";
            Code = string.Empty;
            Text = string.Empty;
            NextActivityIds = new List<string>();
            NextActivityNames = new List<string>();
            NextAssigneeSummary = string.Empty;
        }
    }
}
