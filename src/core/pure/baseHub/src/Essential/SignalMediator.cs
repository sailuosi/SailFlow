using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.signal;
using sailflow.hub.Logging;

namespace sailflow.signal
{
    /// <summary>
    /// 信号消费中介：调用业务消费函数（可多结果）并记录作业日志。
    /// </summary>
    public class SignalMediator
    {
        private readonly Func<SQLBuilder> _useRunSql;

        /// <summary>注入运行库 SQL 工厂。</summary>
        public SignalMediator(Func<SQLBuilder> useRunSql)
        {
            _useRunSql = useRunSql ?? throw new ArgumentNullException(nameof(useRunSql));
        }

        /// <summary>按主题行内容触发信号消费并记日志。</summary>
        public void InvokeFromSignal(Func<SignalEntity, List<SignalConsumedResult>> consumeSignalFunction,
            string topic,
            string line,
            string jobName,
            string deliveryId = null)
        {
            try
            {
                var resultList = consumeSignalFunction?.Invoke(new SignalEntity(topic, line, jobName, deliveryId));
                foreach (var result in resultList)
                {
                    if (result.Status == SignalConsumedStatus.Success)
                    {
                        LogService.RecordInfoLog(_useRunSql, JobTypeEnum.Signal,
                            jobName, topic, string.Empty, string.Empty, 1,
                            LogAdminDefine.ADMIN_MESSAGE_SUCCESS, line);
                    }
                    else
                    {
                        LogService.RecordInfoLog(_useRunSql, JobTypeEnum.Message,
                            jobName, topic, string.Empty, string.Empty, -1,
                            result.Message, line);
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.RecordErrorLog(_useRunSql, JobTypeEnum.Message,
                    jobName, topic, string.Empty, string.Empty, -1,
                    string.Format("Exception Message:{0}", ex.Message),
                    ex.StackTrace,
                    ex.InnerException != null ? ex.InnerException.StackTrace : null,
                    line);
                throw;
            }
        }
    }
}
