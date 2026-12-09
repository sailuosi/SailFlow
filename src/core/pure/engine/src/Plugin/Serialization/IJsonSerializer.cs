namespace sailflow.hosting;

/// <summary>
/// JSON 序列化插槽（engine 只依赖本契约；Newtonsoft / STJ 等由宿主挂载）。
/// </summary>
public interface IJsonSerializer
{
    /// <summary>序列化为 JSON 字符串。</summary>
    string Serialize(object value);

    /// <summary>反序列化为指定类型。</summary>
    T Deserialize<T>(string json);
}
