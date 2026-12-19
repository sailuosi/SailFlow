using sailflow.signal;

namespace sailflow.scenario.engine;

/// <summary>场景用录制 MQ：Publish 记入日志，供 expect.logContains；不接真实总线。</summary>
sealed class ScenarioRecordingMessageQueue : IMessageQueueService
{
    readonly ScenarioLogCapture _log;

    public ScenarioRecordingMessageQueue(ScenarioLogCapture log)
        => _log = log ?? throw new ArgumentNullException(nameof(log));

    public void Publish(string topic, string line)
    {
        var t = string.IsNullOrWhiteSpace(topic) ? "(empty)" : topic.Trim();
        _log.Append($"mq:publish topic={t}");
    }

    public void Publish(MessageEntity message)
    {
        if (message is null)
            return;
        Publish(message.Topic, message.Line);
    }

    public void Subscribe(string topic, string jobName, string triggerType)
    {
        // 场景不订阅作业
    }

    public void Unsubscribe(string topic)
    {
        // 场景不订阅作业
    }
}
