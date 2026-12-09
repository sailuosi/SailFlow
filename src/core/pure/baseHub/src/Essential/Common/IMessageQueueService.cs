using System;
using System.Collections.Generic;
using System.Text;
using sailflow.signal;

namespace sailflow.signal
{
    /// <summary>
    /// 消息队列服务契约：发布/订阅主题，供 Message/Signal 节点与作业协同。
    /// </summary>
    public interface IMessageQueueService
    {
        /// <summary>按主题发布一行文本消息。</summary>
        void Publish(string topic, string line);
        /// <summary>发布消息实体。</summary>
        void Publish(MessageEntity message);
        /// <summary>订阅主题并绑定作业名与触发类型。</summary>
        void Subscribe(string topic, string jobName, string triggerType);
        /// <summary>取消主题订阅。</summary>
        void Unsubscribe(string topic);
    }
}
