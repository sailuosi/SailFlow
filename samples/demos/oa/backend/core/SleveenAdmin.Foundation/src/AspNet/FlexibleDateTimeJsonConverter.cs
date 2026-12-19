using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SleveenAdmin.Foundation.AspNet;

/// <summary>
/// 读取 Biz 前端日期时间（<c>yyyy-MM-dd HH:mm:ss</c> / ISO 8601），兼容 <see cref="DateTime"/> 绑定。
/// </summary>
public sealed class FlexibleDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (FlexibleDateTimeParser.TryRead(ref reader, out var value) && value.HasValue)
            return value.Value;
        throw new JsonException("The JSON value could not be converted to System.DateTime.");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

/// <summary>
/// 可空日期时间：空串与 <c>null</c> 读成空值，避免表单未填触发 400。
/// </summary>
public sealed class FlexibleNullableDateTimeJsonConverter : JsonConverter<DateTime?>
{
    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (FlexibleDateTimeParser.TryRead(ref reader, out var value))
            return value;
        throw new JsonException("The JSON value could not be converted to System.Nullable`1[System.DateTime].");
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteStringValue(value.Value);
    }
}

static class FlexibleDateTimeParser
{
    static readonly string[] Formats =
    [
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
        "yyyy-MM-ddTHH:mm:ssK",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFFK",
        "yyyy-MM-dd",
        "yyyy/MM/dd HH:mm:ss",
        "yyyy/MM/dd"
    ];

    public static bool TryRead(ref Utf8JsonReader reader, out DateTime? value)
    {
        value = null;
        if (reader.TokenType == JsonTokenType.Null)
            return true;

        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString();
            if (string.IsNullOrWhiteSpace(s))
                return true;
            if (TryParse(s, out var parsed))
            {
                value = parsed;
                return true;
            }
            return false;
        }

        if (reader.TryGetDateTime(out var dt))
        {
            value = dt;
            return true;
        }

        return false;
    }

    public static bool TryParse(string text, out DateTime value)
    {
        if (DateTime.TryParseExact(text, Formats, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind, out value))
            return true;
        return DateTime.TryParse(text, CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind, out value);
    }
}
