using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 作业信息表纯库交互（kit 首参、无状态）：按 Topic 列出已订阅作业。
    /// </summary>
    public interface IJobInfoStorage
    {
        /// <summary>按 Topic 列出订阅作业。</summary>
        IList<JobInfoEntity> ListSubscribedByTopic(SQLBuilder kit, string topic);
    }
}
