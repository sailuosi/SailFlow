using sailflow.data;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>Performer.SignKind/TaskType 透传与 IsMine(Fake) 烟测。</summary>
public sealed class PerformerSignKindTaskTypeTests
{
    [Fact]
    public void TaskTypeEnum_has_AI_and_RPA()
    {
        Assert.Equal(1, (int)TaskTypeEnum.Manual);
        Assert.Equal(2, (int)TaskTypeEnum.Automantic);
        Assert.Equal(3, (int)TaskTypeEnum.AI);
        Assert.Equal(4, (int)TaskTypeEnum.RPA);
    }

    [Fact]
    public void SignKindEnum_Fake_is_9_and_helpers()
    {
        Assert.Equal(9, (int)SignKindEnum.Fake);
        Assert.True(SignKindHelper.IsPerson(null));
        Assert.True(SignKindHelper.IsPerson((int)SignKindEnum.User));
        Assert.True(SignKindHelper.IsFake((int)SignKindEnum.Fake));
        Assert.False(SignKindHelper.RequiresMasterLookup((int)SignKindEnum.Fake));
        Assert.True(SignKindHelper.RequiresMasterLookup((int)SignKindEnum.User));
    }

    [Fact]
    public void Performer_carries_SignKind_and_TaskType()
    {
        var p = new Performer("zhangsan", "张三")
        {
            SignKind = (int)SignKindEnum.User,
            TaskType = (short)TaskTypeEnum.RPA
        };
        Assert.Equal((int)SignKindEnum.User, p.SignKind);
        Assert.Equal((short)TaskTypeEnum.RPA, p.TaskType);
    }

    [Fact]
    public void IsMine_source_requires_IsPerson()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "src", "core", "pure", "runtime", "src", "Manager", "TaskManager.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("SignKindHelper.IsPerson", text);
        Assert.Contains("public bool IsMine(", text);
        Assert.False(SignKindHelper.IsPerson((int)SignKindEnum.Fake));
        Assert.True(SignKindHelper.IsPerson(null));
    }

    [Fact]
    public void SetTaskType_removed_from_ITaskManager()
    {
        var names = typeof(ITaskManager).GetMethods()
            .Where(m => m.DeclaringType == typeof(ITaskManager))
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("SetTaskType", names);
    }

    [Fact]
    public void Inter_mediators_stamp_Fake_Automantic_without_SetTaskType()
    {
        var root = FindRepoRoot();
        foreach (var rel in new[]
                 {
                     Path.Combine("src", "core", "pure", "engine", "src", "Core", "Pattern", "Event",
                         "Conditional", "NodeMediatorInterConditional.cs"),
                     Path.Combine("src", "core", "pure", "engine", "src", "Core", "Pattern", "Event",
                         "Timer", "NodeMediatorInterTimer.cs")
                 })
        {
            var text = File.ReadAllText(Path.Combine(root, rel));
            Assert.Contains("SignKindEnum.Fake", text);
            Assert.Contains("TaskTypeEnum.Automantic", text);
            Assert.DoesNotContain("SetTaskType", text);
        }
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
