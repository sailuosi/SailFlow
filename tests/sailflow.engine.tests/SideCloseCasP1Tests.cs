using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P1-R3-7：旁关办结必须走 TryCasEndSideClose / CasEndOpenTask，禁止 ApplyTaskEnd 后无 CAS 落库。</summary>
public sealed class SideCloseCasP1Tests
{
    static readonly string[] SideCloseMethods =
    {
        "CloseProxyChainOpenTasks",
        "ChangeAssignees",
        "RemoveAssignee",
        "TakeOn",
        "RecallConsult",
        "CancelOpenParticipantsOnActivity",
        "CloseOpenApproverTasksOnActivity",
        "CloseOpenApproverTasksOnActivityIds"
    };

    [Fact]
    public void TryCasEndSideClose_helper_exists_with_casMiss_log()
    {
        var text = ReadTaskManager();
        Assert.Contains("bool TryCasEndSideClose(", text);
        Assert.Contains("casMiss skip side-close", text);
        Assert.Contains("CasEndOpenTask(kit, task)", text);
    }

    [Fact]
    public void Side_close_ApplyTaskEnd_followed_by_TryCasEndSideClose()
    {
        var text = ReadTaskManager();
        // 旁关循环：ApplyTaskEnd 后须 TryCasEndSideClose（禁止裸 CasEndOpenTask continue 无日志）
        var applyIdx = 0;
        var hits = 0;
        while (true)
        {
            applyIdx = text.IndexOf("ApplyTaskEnd(t,", applyIdx, StringComparison.Ordinal);
            if (applyIdx < 0)
                break;
            var window = text.Substring(applyIdx, Math.Min(280, text.Length - applyIdx));
            Assert.Contains("TryCasEndSideClose", window);
            hits++;
            applyIdx += "ApplyTaskEnd(t,".Length;
        }
        Assert.True(hits >= 8, "expected >=8 side-close ApplyTaskEnd(t,) sites, got " + hits);
    }

    [Fact]
    public void Named_side_close_methods_call_TryCasEndSideClose()
    {
        var text = ReadTaskManager();
        foreach (var name in SideCloseMethods)
        {
            Assert.True(
                text.Contains("TryCasEndSideClose(kit, t, nameof(" + name + ")")
                || text.Contains("TryCasEndSideClose(kit, t, \"" + name + "\")")
                || (name == "TakeOn" && text.Contains("TryCasEndSideClose(kit, t, \"TakeOn\")"))
                || (name == "ChangeAssignees" && text.Contains("TryCasEndSideClose(kit, t, \"ChangeAssignees\")"))
                || (name == "RemoveAssignee" && text.Contains("TryCasEndSideClose(kit, t, \"RemoveAssignee\")")),
                "missing TryCasEndSideClose for " + name);
        }
    }

    [Fact]
    public void No_ApplyTaskEnd_t_then_bare_CasEndOpenTask_continue()
    {
        var text = ReadTaskManager();
        var matches = Regex.Matches(
            text,
            @"ApplyTaskEnd\(t,[\s\S]{0,200}?if \(CasEndOpenTask\(kit, t\) <= 0\)\s*\r?\n\s*continue;",
            RegexOptions.Multiline);
        Assert.True(matches.Count == 0, "found ApplyTaskEnd(t)+CasEndOpenTask continue without TryCasEndSideClose");
    }

    static string ReadTaskManager()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "runtime", "src", "Manager", "TaskManager.cs");
        return File.ReadAllText(path);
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
