using sailflow.lanes;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

public sealed class RejectModeCodesTests
{
    [Theory]
    [InlineData(null, RejectModeCodes.Previous)]
    [InlineData("", RejectModeCodes.Previous)]
    [InlineData("  ", RejectModeCodes.Previous)]
    [InlineData("previous", RejectModeCodes.Previous)]
    [InlineData("Previous", RejectModeCodes.Previous)]
    [InlineData("Terminate", RejectModeCodes.Terminate)]
    [InlineData("starter", RejectModeCodes.Starter)]
    [InlineData("Specified", RejectModeCodes.Specified)]
    public void Normalize_known_or_blank(string? raw, string expected)
        => Assert.Equal(expected, RejectModeCodes.Normalize(raw));

    [Theory]
    [InlineData("Foo")]
    [InlineData("History")]
    [InlineData("SendBack")]
    public void Normalize_unknown_returns_empty(string raw)
        => Assert.Equal(string.Empty, RejectModeCodes.Normalize(raw));

    [Fact]
    public void ReadMode_defaults_Previous_when_sheet_missing()
    {
        var context = new FlowCommandContext();
        Assert.Equal(RejectModeCodes.Previous, RejectTargetResolver.ReadMode(context));
    }

    [Fact]
    public void ReadMode_reads_ControlParameterSheet()
    {
        var context = new FlowCommandContext
        {
            ControlParameterSheet = new ControlParameterSheet { RejectMode = "Starter" }
        };
        Assert.Equal(RejectModeCodes.Starter, RejectTargetResolver.ReadMode(context));
    }

    [Fact]
    public void Resolve_Specified_without_return_id_fails()
    {
        var context = new FlowCommandContext
        {
            ControlParameterSheet = new ControlParameterSheet
            {
                RejectMode = RejectModeCodes.Specified,
                RejectReturnActivityId = ""
            }
        };
        // sail unused until after return-id check
        var r = RejectTargetResolver.ResolveBackwardTarget(null!, context);
        Assert.False(r.Ok);
        Assert.Equal(RejectReasonCodes.RejectReturnActivityRequired, r.ReasonCode);
    }

    [Fact]
    public void Resolve_invalid_mode_fails()
    {
        var context = new FlowCommandContext
        {
            ControlParameterSheet = new ControlParameterSheet { RejectMode = "Nope" }
        };
        var r = RejectTargetResolver.ResolveBackwardTarget(null!, context);
        Assert.False(r.Ok);
        Assert.Equal(RejectReasonCodes.RejectModeInvalid, r.ReasonCode);
    }

    [Fact]
    public void Resolve_Terminate_via_backward_resolver_fails()
    {
        var context = new FlowCommandContext
        {
            ControlParameterSheet = new ControlParameterSheet
            {
                RejectMode = RejectModeCodes.Terminate
            }
        };
        var r = RejectTargetResolver.ResolveBackwardTarget(null!, context);
        Assert.False(r.Ok);
        Assert.Equal(RejectReasonCodes.RejectModeInvalid, r.ReasonCode);
    }

    [Theory]
    [InlineData(0, RejectModeCodes.Previous)]
    [InlineData(1, RejectModeCodes.Terminate)]
    [InlineData(2, RejectModeCodes.Specified)]
    [InlineData(3, RejectModeCodes.Previous)]
    [InlineData(4, RejectModeCodes.Starter)]
    [InlineData(99, RejectModeCodes.Previous)]
    public void FromNodePolicyHandlerType_maps_host_int(int handler, string expected)
        => Assert.Equal(expected, RejectModeCodes.FromNodePolicyHandlerType(handler));

    [Fact]
    public void NodePolicyRejectXml_reads_terminate_and_specified()
    {
        Assert.True(NodePolicyRejectXml.TryReadJson(
            "{\"rejectHandlerType\":1}", out var term, out var rid1));
        Assert.Equal(RejectModeCodes.Terminate, term);
        Assert.Equal("", rid1);

        Assert.True(NodePolicyRejectXml.TryReadJson(
            "{\"rejectHandlerType\":2,\"returnNodeId\":\"Act_A\"}", out var spec, out var rid2));
        Assert.Equal(RejectModeCodes.Specified, spec);
        Assert.Equal("Act_A", rid2);
    }

    [Fact]
    public void Leave_veto_applies_designed_RejectMode_from_Activity()
    {
        var root = FindRepoRoot();
        var mediator = Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediator.cs");
        var text = File.ReadAllText(mediator);
        Assert.Contains("ApplyDesignedRejectModeToSheet", text);
        Assert.Contains("designed.RejectMode", text);

        var convertor = Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Xpdl", "Convertor", "ConvertorBuilder.cs");
        Assert.Contains("ConvertNodePolicyReject", File.ReadAllText(convertor));
    }

    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "core", "pure", "engine");
            if (Directory.Exists(candidate))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Cannot locate sailflow repo root from " + AppContext.BaseDirectory);
    }
}
