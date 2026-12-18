using System;
using System.Collections.Generic;
using System.IO;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class P1R3TrackCommentCasTests
{
    [Fact]
    public void TrackComment_detects_sail_comment_in_DynamicVariables()
    {
        var ctx = new FlowCommandContext
        {
            DynamicVariables = new Dictionary<string, string>
            {
                [TrackContextKeys.SailComment] = "forged via sail.comment"
            }
        };
        Assert.True(TrackComment.HasAny(ctx));
        Assert.Equal("forged via sail.comment", TrackComment.Pick(ctx));
        Assert.True(AssigneeRoleGuard.HasComment(ctx));
    }

    [Fact]
    public void TrackComment_detects_Conditions_comment()
    {
        var ctx = new FlowCommandContext
        {
            Conditions = new Dictionary<string, string>
            {
                [TrackContextKeys.Comment] = "plain comment"
            }
        };
        Assert.True(TrackComment.HasAny(ctx));
        Assert.Equal("plain comment", TrackComment.Pick(ctx));
    }

    [Fact]
    public void Inform_gate_contract_sail_comment_counts_as_comment()
    {
        // 知会禁评：闸必须看见 sail.comment（与 ApplyTaskEnd 写路径同键）
        var ctx = new FlowCommandContext
        {
            DynamicVariables = new Dictionary<string, string>
            {
                [TrackContextKeys.SailComment] = "inform should be blocked"
            }
        };
        Assert.True(AssigneeRoleHelper.IsInform((byte)AssigneeRoleEnum.Inform));
        Assert.True(AssigneeRoleGuard.HasComment(ctx));
    }

    [Fact]
    public void ApplyTraceFromContext_ignores_client_trackSource_and_auth_without_AdminOps()
    {
        var entity = new TrackEntity();
        var ctx = new FlowCommandContext
        {
            AdminOps = false,
            DynamicVariables = new Dictionary<string, string>
            {
                [TrackContextKeys.TrackSource] = TrackSources.SystemAuto,
                [TrackContextKeys.AuthVerified] = "true"
            }
        };
        TransitionInstanceManager.ApplyTraceFromContext(entity, ctx);
        Assert.Equal(TrackSources.User, entity.Source);
        Assert.Null(entity.AuthVerified);
    }

    [Fact]
    public void ApplyTraceFromContext_accepts_track_attribution_when_AdminOps()
    {
        var entity = new TrackEntity
        {
            CreatedUserName = "alice"
        };
        var ctx = new FlowCommandContext();
        ctx.ElevateAdminOps();
        ctx.DynamicVariables = new Dictionary<string, string>
        {
            [TrackContextKeys.TrackSource] = TrackSources.SystemAuto,
            [TrackContextKeys.AuthVerified] = "1"
        };
        TransitionInstanceManager.ApplyTraceFromContext(entity, ctx);
        Assert.Equal(TrackSources.SystemAuto, entity.Source);
        Assert.Equal((byte)1, entity.AuthVerified);
        Assert.Equal(TrackSources.SystemDisplayName, entity.CreatedUserName);
    }

    [Fact]
    public void AutoApprove_job_elevates_AdminOps_for_trackSource()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "assignee", "src", "Job", "AutoApproveAnchorWorker.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("ElevateAdminOps()", text);
        Assert.Contains("TrackContextKeys.TrackSource", text);
    }

    [Fact]
    public void Cancel_Terminate_use_UpdateState_expected_CAS()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "runtime", "src", "Manager", "ProcessInstanceManager.cs");
        var text = File.ReadAllText(path);

        var cancelIdx = text.IndexOf("public bool Cancel(SQLBuilder kit,", StringComparison.Ordinal);
        Assert.True(cancelIdx > 0);
        var cancelBody = text.Substring(cancelIdx, Math.Min(1800, text.Length - cancelIdx));
        Assert.Contains("Storage.UpdateState", cancelBody);
        Assert.Contains("expectedCurrentState: (short)ProcessStateEnum.Running", cancelBody);
        Assert.Contains("n <= 0", cancelBody);

        var termIdx = text.IndexOf(
            "public bool Terminate(SQLBuilder kit, ProcessInstanceEntity entity, FlowCommandContext context)",
            StringComparison.Ordinal);
        Assert.True(termIdx > 0);
        var termBody = text.Substring(termIdx, Math.Min(2200, text.Length - termIdx));
        Assert.Contains("Storage.UpdateState", termBody);
        Assert.Contains("expectedCurrentStates:", termBody);
        Assert.Contains("ProcessStateEnum.Terminated", termBody);
        Assert.Contains("n <= 0", termBody);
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
