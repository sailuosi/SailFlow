using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.signal
{
    /// <summary>
    /// 信号实体对象
    /// </summary>
    public class SignalEntity
    {
        public string Topic { get; set; }
        public string Line { get; set; }
        public string JobName { get; set; }

        /// <summary>
        /// 投递身份。MQ 有 MessageId 时填入；空则消费端用主题+载荷摘要。
        /// </summary>
        public string DeliveryId { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="topic"></param>
        /// <param name="line"></param>
        /// <param name="jobName"></param>
        public SignalEntity(string topic, string line, string jobName)
        {
            Topic = topic;
            Line = line;
            JobName = jobName;
        }

        /// <summary>带投递身份的构造。</summary>
        public SignalEntity(string topic, string line, string jobName, string deliveryId)
            : this(topic, line, jobName)
        {
            DeliveryId = deliveryId;
        }
    }
}
