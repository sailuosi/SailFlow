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

        public string Text { get; set; }

        public string ActivityId { get; set; }

        public string ActivityName { get; set; }

        public string ActivityType { get; set; }

        public string AssigneeResolveType { get; set; }

        public string LeaveJudgeType { get; set; }

        public IList<string> NextActivityIds { get; set; }

        public IList<string> NextActivityNames { get; set; }

        /// <summary>示例："A:Pick/Collaborate; B:RoleGroup+Fixed/Race"</summary>
        public string NextAssigneeSummary { get; set; }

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
