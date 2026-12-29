namespace sailflow.hosting;

/// <summary>
/// JSON 序列化方言。engine 只依赖本契约；Newtonsoft、STJ 或宿主自研实现经
/// <c>UseJsonSerializer</c> / <c>UseBizJson</c> 挂到 <see cref="SailDialect.Json"/>。
/// Outbox 入队不依赖某一库的 Ignore 特性，由引擎 sanitizer 剥掉 Kit 与事务失败字段。
/// </summary>
public interface IJsonSerializer
{
    /// <summary>序列化为 JSON 字符串。</summary>
    string Serialize(object value);

    /// <summary>反序列化为指定类型。</summary>
    T Deserialize<T>(string json);
}
