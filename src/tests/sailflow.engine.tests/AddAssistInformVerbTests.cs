using sailflow.events;
using sailflow.hooks;
using sailflow.result;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>
/// 协办/知会办理动词：枚举、异常码与 Guard 封锁集契约（无库）。
/// </summary>
public class AddAssistInformVerbTests
{
    [Fact]
    public void FlowOperation_defines_AddAssist_and_AddInform()
    {
        Assert.True(Enum.IsDefined(typeof(FlowOperation), FlowOperation.AddAssist));
        Assert.True(Enum.IsDefined(typeof(FlowOperation), FlowOperation.AddInform));
        Assert.NotEqual(FlowOperation.AddAssignee, FlowOperation.AddAssist);
        Assert.NotEqual(FlowOperation.Consult, FlowOperation.AddAssist);
        Assert.NotEqual(FlowOperation.AddAssist, FlowOperation.AddInform);
    }

    [Fact]
    public void Success_events_are_distinct()
    {
        Assert.Equal(122, (int)EventFireTypeEnum.OnAssistAdded);
        Assert.Equal(123, (int)EventFireTypeEnum.OnInformAdded);
        Assert.NotEqual(EventFireTypeEnum.OnAssigneeAdded, EventFireTypeEnum.OnAssistAdded);
        Assert.NotEqual(EventFireTypeEnum.OnProcessConsulted, EventFireTypeEnum.OnAssistAdded);
    }

    [Fact]
    public void Exception_type_constants_mirror_AddAssignee()
    {
        Assert.Equal("AddAssist_ErrorArguments", WfExceptionType.AddAssist_ErrorArguments);
        Assert.Equal("AddAssist_NoneTargets", WfExceptionType.AddAssist_NoneTargets);
        Assert.Equal("AddAssist_NotInRunning", WfExceptionType.AddAssist_NotInRunning);
        Assert.Equal("AddAssist_NotFlatNode", WfExceptionType.AddAssist_NotFlatNode);
        Assert.Equal("AddAssist_AlreadyAssignee", WfExceptionType.AddAssist_AlreadyAssignee);
        Assert.Equal("AddAssist_RuntimeError", WfExceptionType.AddAssist_RuntimeError);

        Assert.Equal("AddInform_ErrorArguments", WfExceptionType.AddInform_ErrorArguments);
        Assert.Equal("AddInform_NoneTargets", WfExceptionType.AddInform_NoneTargets);
        Assert.Equal("AddInform_NotInRunning", WfExceptionType.AddInform_NotInRunning);
        Assert.Equal("AddInform_NotFlatNode", WfExceptionType.AddInform_NotFlatNode);
        Assert.Equal("AddInform_AlreadyAssignee", WfExceptionType.AddInform_AlreadyAssignee);
        Assert.Equal("AddInform_RuntimeError", WfExceptionType.AddInform_RuntimeError);
    }

    [Fact]
    public void Role_semantics_match_node_config_seats()
    {
        // 办理加协办/知会落席与节点预配同码；沟通亦落 Assist 但另有 ConsultSrc
        Assert.Equal(1, (int)AssigneeRoleEnum.Assist);
        Assert.Equal(2, (int)AssigneeRoleEnum.Inform);
        Assert.True(AssigneeRoleHelper.CanComment((int)AssigneeRoleEnum.Assist));
        Assert.False(AssigneeRoleHelper.CanComment((int)AssigneeRoleEnum.Inform));
        Assert.False(AssigneeRoleHelper.CanAdvance((int)AssigneeRoleEnum.Assist));
        Assert.False(AssigneeRoleHelper.CanAdvance((int)AssigneeRoleEnum.Inform));
        Assert.False(AssigneeRoleHelper.EntersLeaveSeats((int)AssigneeRoleEnum.Assist));
        Assert.False(AssigneeRoleHelper.EntersLeaveSeats((int)AssigneeRoleEnum.Inform));
    }

    /// <summary>
    /// R12：离开处置默认协办 Cancel、知会 Keep——实现上 Cancel 路径只认 IsAssist。
    /// </summary>
    [Fact]
    public void Leave_disposition_assist_cancel_inform_keep_contract()
    {
        Assert.True(AssigneeRoleHelper.IsAssist((int)AssigneeRoleEnum.Assist));
        Assert.True(AssigneeRoleHelper.IsAssist((int)AssigneeRoleEnum.Participant));
        Assert.False(AssigneeRoleHelper.IsAssist((int)AssigneeRoleEnum.Inform));
        Assert.True(AssigneeRoleHelper.IsInform((int)AssigneeRoleEnum.Inform));
        Assert.False(AssigneeRoleHelper.IsInform((int)AssigneeRoleEnum.Assist));
    }

    [Fact]
    public void ConsultPendingGuard_locks_AddAssist_and_AddInform()
    {
        var field = typeof(ConsultPendingGuard)
            .GetField("LockedOperations",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Assert.NotNull(field);
        var locked = Assert.IsAssignableFrom<System.Collections.Generic.HashSet<FlowOperation>>(
            field!.GetValue(null));
        Assert.Contains(FlowOperation.AddAssist, locked);
        Assert.Contains(FlowOperation.AddInform, locked);
        Assert.Contains(FlowOperation.AddAssignee, locked);
        // 阅办/收回沟通本身不在封锁集
        Assert.DoesNotContain(FlowOperation.Acknowledge, locked);
        Assert.DoesNotContain(FlowOperation.RecallConsult, locked);
    }

    [Fact]
    public void AssigneeRoleGuard_treats_AddAssist_AddInform_as_host_only_advance()
    {
        var field = typeof(AssigneeRoleGuard)
            .GetField("AdvanceOperations",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Assert.NotNull(field);
        var advance = Assert.IsAssignableFrom<System.Collections.Generic.HashSet<FlowOperation>>(
            field!.GetValue(null));
        Assert.Contains(FlowOperation.AddAssist, advance);
        Assert.Contains(FlowOperation.AddInform, advance);
        Assert.Contains(FlowOperation.AddAssignee, advance);
        Assert.Contains(FlowOperation.Consult, advance);
    }
}
