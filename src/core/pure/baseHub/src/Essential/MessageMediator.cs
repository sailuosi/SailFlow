using System;
using mooSQL.data;
using sailflow.signal;
using sailflow.hub.Logging;

namespace sailflow.signal
{
    /// <summary>
    /// 消息消费中介：调用业务消费函数并记录成功/失败作业日志。
    /// </summary>
    public class MessageMediator
    {
        private readonly Func<SQLBuilder> _useRunSql;

        /// <summary>注入运行库 SQL 工厂。</summary>
        public MessageMediator(Func<SQLBuilder> useRunSql)
        {
            _useRunSql = useRunSql ?? throw new ArgumentNullException(nameof(useRunSql));
        }

        /// <summary>按主题行内容触发消息消费并记日志。</summary>
        public void InvokeFromMessage(Func<MessageEntity, MessageConsumedResult> consumeMessageFunction,
            string topic,
            string line,
            string jobName)
        {
            try
            {
                var result = consumeMessageFunction?.Invoke(new MessageEntity(topic, line, jobName));
                if (result.Status == MessageConsumedStatus.Success)
                {
                    LogService.RecordInfoLog(_useRunSql, JobTypeEnum.Message,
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
