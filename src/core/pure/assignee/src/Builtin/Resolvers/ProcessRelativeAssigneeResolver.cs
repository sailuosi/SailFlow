using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using mooSQL.data;

namespace sailflow.assignee.Builtin;

/// <summary>
/// 流程相对人。Params.relative = Starter | PrevSender（S1：PrevSender≈当前 context）。
/// 禁止 sealed。
/// </summary>
public class ProcessRelativeAssigneeResolver : IAssigneeResolver, IAssigneeResolverWire
{
    public const string RelativeStarter = "Starter";
    public const string RelativePrevSender = "PrevSender";
    public const string RelativePrevAssignee = "PrevAssignee";

    public SailClient? Sail { get; set; }

    public virtual string Type => AssigneeResolveTypeCodes.ProcessRelative;

    public virtual void Wire(AssigneePipeline pipeline)
    {
        if (pipeline.Sail != null)
            Sail = pipeline.Sail;
    }

    public virtual PerformerList Resolve(AssigneeResolveContext ctx)
    {
        var relative = ConfigPairParams.GetString(ctx.Config, "relative", RelativeStarter)
                       ?? RelativeStarter;
        var list = new PerformerList();

        if (string.Equals(relative, RelativeStarter, StringComparison.OrdinalIgnoreCase))
        {
            var pi = LoadProcessInstance(ctx);
            if (pi != null && !string.IsNullOrEmpty(pi.CreatedUserId))
            {
                list.Add(new Performer(pi.CreatedUserId, pi.CreatedUserName ?? pi.CreatedUserId)
                {
                    SignKind = (int)SignKindEnum.User,
                    GroupRole = GroupRoles.Member
                });
            }
            return list;
        }

        if (string.Equals(relative, RelativePrevSender, StringComparison.OrdinalIgnoreCase)
            || string.Equals(relative, RelativePrevAssignee, StringComparison.OrdinalIgnoreCase))
        {
            var context = ctx.Context;
            if (context != null && !string.IsNullOrEmpty(context.UserId))
            {
                list.Add(new Performer(context.UserId, context.UserName ?? context.UserId)
                {
                    SignKind = (int)SignKindEnum.User,
                    GroupRole = GroupRoles.Member
                });
            }
            return list;
        }

        return list;
    }

    protected virtual ProcessInstanceEntity? LoadProcessInstance(AssigneeResolveContext ctx)
    {
        var sail = Sail;
        var piId = ctx.Request.ProcessInstanceId;
        if (sail == null || string.IsNullOrWhiteSpace(piId))
            return null;
        // 同事务优先复用 Request.Kit，避免读未提交流程实例时自锁等待
        var kit = ctx.Request?.Kit;
        return (kit?.useSQL() ?? sail.UseRunSQL()).findRowById<ProcessInstanceEntity>(piId);
    }
}
