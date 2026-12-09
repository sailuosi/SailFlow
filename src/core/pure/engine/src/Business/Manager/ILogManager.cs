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
/// 引擎作业/流转诊断日志业务门面：记录标题、事件类型、优先级与异常上下文。
/// 写表仅为默认落点；可替换 Sink 见 <see cref="sailflow.log.IEngineLogSink"/>。
/// 契约位于 pure；默认实现在 sailflow.runtime。
/// </summary>
public interface ILogManager
{
    /// <summary>记录一条诊断日志（标题、事件类型、优先级、附加对象与异常）。</summary>
    void Record(string title, LogEventType eventType, LogPriority priority, object extraObject, Exception e);

    /// <summary>静态门面：经 Client.ManagerFactory.Logs 记日志（未挂载则忽略）。</summary>
    static void RecordLog(
        SailClient client,
        string title,
        LogEventType eventType,
        LogPriority priority,
        object extraObject,
        Exception e)
    {
        if (client?.ManagerFactory?.Logs == null)
            return;
        client.ManagerFactory.Logs.Record(title, eventType, priority, extraObject, e);
    }
}
