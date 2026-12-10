using sailflow.hub.Resource;

namespace sailflow.demo.miniapi.Hosting;

/// <summary>Demo 固定用户资源：无组织表，满足 WorkflowService 对 IResourceService 的硬依赖。</summary>
public sealed class DemoResourceService : IResourceService
{
    static readonly List<User> Users =
    [
        new User { UserId = "demo-alice", UserName = "Alice" },
        new User { UserId = "demo-bob", UserName = "Bob" },
        new User { UserId = "demo-carol", UserName = "Carol" }
    ];

    public IList<Role> GetRoleAll() => Array.Empty<Role>();

    public IList<User> GetUserListByRoles(string[] roleIds) => Array.Empty<User>();

    public IList<Role> FillUsersIntoRoles(string[] roleIds) => Array.Empty<Role>();

    public IList<User> GetUserAll() => Users;

    public User GetUserById(string id)
        => Users.FirstOrDefault(u => string.Equals(u.UserId, id, StringComparison.OrdinalIgnoreCase));

    public IList<User> GetUserListByRole(string roleId) => Array.Empty<User>();

    public IList<User> GetUserListByRoleCode(string roleCode) => Array.Empty<User>();

    public IList<User> GetUserListByRoleReceiverType(string[] roleIds, string curUserId, int receiverType)
        => Array.Empty<User>();

    public Role GetRoleByCode(string roleCode) => null!;
}
