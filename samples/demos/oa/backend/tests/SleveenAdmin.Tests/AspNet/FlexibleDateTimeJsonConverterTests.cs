using System.Text.Json;
using SleveenAdmin.Foundation.AspNet;

namespace SleveenAdmin.Tests.AspNet;

public class FlexibleDateTimeJsonConverterTests
{
    static readonly JsonSerializerOptions Opts = CreateOpts();

    static JsonSerializerOptions CreateOpts()
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        opts.Converters.Add(new FlexibleDateTimeJsonConverter());
        opts.Converters.Add(new FlexibleNullableDateTimeJsonConverter());
        return opts;
    }

    sealed class Row
    {
        public DateTime? PlanDate { get; set; }
        public DateTime Created { get; set; }
    }

    [Theory]
    [InlineData("2026-12-16 00:00:00")]
    [InlineData("2026-12-16T00:00:00")]
    [InlineData("2026-12-16")]
    public void Space_And_Iso_DateTime_Bind(string text)
    {
        var json = $"{{\"PlanDate\":\"{text}\",\"Created\":\"{text}\"}}";
        var row = JsonSerializer.Deserialize<Row>(json, Opts);
        Assert.NotNull(row);
        Assert.Equal(new DateTime(2026, 12, 16), row!.PlanDate);
        Assert.Equal(new DateTime(2026, 12, 16), row.Created);
    }

    [Fact]
    public void Empty_Nullable_DateTime_Is_Null()
    {
        var row = JsonSerializer.Deserialize<Row>("{\"PlanDate\":\"\",\"Created\":\"2026-12-16 08:30:00\"}", Opts);
        Assert.NotNull(row);
        Assert.Null(row!.PlanDate);
        Assert.Equal(new DateTime(2026, 12, 16, 8, 30, 0), row.Created);
    }
}
