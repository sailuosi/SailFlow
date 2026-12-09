using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.assignee;
using sailflow.utils;
using sailflow.hooks;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.data;

/// <summary>
/// 作业订阅信息业务门面：按 Topic 查询已订阅作业（Message/Signal 等旁路协同）。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IJobInfoStorage"/>。
/// </summary>
public interface IJobInfoManager
{
    /// <summary>按 Topic 查询已订阅作业（自开连接）。</summary>
    List<JobInfoEntity> GetJobSubscribedByTopic(string topic);

    /// <summary>按 Topic 查询已订阅作业（共用事务 kit）。</summary>
    List<JobInfoEntity> GetJobSubscribedByTopic(SQLBuilder kit, string topic);
}
