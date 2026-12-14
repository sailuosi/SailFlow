using mooSQL.data;
using SleveenAdmin.Foundation.Diagnostics;

namespace SleveenAdmin.Tests.Diagnostics;

public class DevConsoleTests
{
    [Fact]
    public void Format_includes_title_description_and_fields()
    {
        var text = DevConsole.Format(
            "流程钩子 · 调试",
            "事件：OnTaskCreated ／ 操作：Create",
            DevConsole.Field("应用", "SailLeave"),
            DevConsole.Field("业务主键", "abc"));

        Assert.Contains("流程钩子 · 调试", text);
        Assert.Contains("事件：OnTaskCreated", text);
        Assert.Contains("##应用## SailLeave", text);
        Assert.Contains("##业务主键## abc", text);
        Assert.StartsWith("╭─", text);
        Assert.Contains("╰", text);
    }

    [Fact]
    public void Format_multiline_body_prefixes_each_line()
    {
        var text = DevConsole.Format(
            "SQL",
            null,
            "SELECT a",
            "FROM t",
            "WHERE id = '1'");

        Assert.StartsWith("╭─", text);
        Assert.Contains("╰", text);
        Assert.Contains("│ SELECT a", text);
        Assert.Contains("│ FROM t", text);
        Assert.Contains("│ WHERE id = '1'", text);
    }

    [Fact]
    public void println_returns_same_builder()
    {
        var kit = new StepBuilder();
        Assert.Same(kit, kit.println("合同查询"));
        Assert.Same(kit, kit.println());
    }
}
