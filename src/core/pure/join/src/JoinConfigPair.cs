namespace sailflow.join;

/// <summary>汇聚策略配置对：Type + Params（不依赖 assignee.ConfigPair）。</summary>
public class JoinConfigPair
{
    public string Type { get; set; } = "";

    public IDictionary<string, object?> Params { get; set; } =
        new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

    public static JoinConfigPair Create(string type, IDictionary<string, object?>? parameters = null) =>
        new()
        {
            Type = type ?? "",
            Params = parameters != null
                ? new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        };
}
