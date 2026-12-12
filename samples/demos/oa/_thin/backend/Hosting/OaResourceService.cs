using sailflow.hub.Resource;

namespace sailflow.demo.oa.Hosting;

public sealed class OaResourceService : IResourceService
{
    public static readonly IReadOnlyList<(string UserId, string UserName, string OrgName)> SeedUsers =
    [
        ("demo-alice", "Alice", "研发一部"),
        ("demo-bob", "Bob", "研发一部"),
        ("demo-carol", "Carol", "人事部"),
        ("demo-dave", "Dave", "财务部")
    ];

    static readonly List<User> Users = SeedUsers
        .Select(u => new User { UserId = u.UserId, UserName = u.UserName })
        .ToList();

    public IList<Role> GetRoleAll() => Array.Empty<Role>();

    public IList<User> GetUserListByRoles(string[] roleIds) => Array.Empty<User>();

    public IList<Role> FillUsersIntoRoles(string[] roleIds) => Array.Empty<Role>();

    public IList<User> GetUserAll() => Users;

    public User GetUserById(string id)
        => Users.FirstOrDefault(u => string.Equals(u.UserId, id, StringComparison.OrdinalIgnoreCase))!;

    public IList<User> GetUserListByRole(string roleId) => Array.Empty<User>();

    public IList<User> GetUserListByRoleCode(string roleCode) => Array.Empty<User>();

    public IList<User> GetUserListByRoleReceiverType(string[] roleIds, string curUserId, int receiverType)
        => Array.Empty<User>();

    public Role GetRoleByCode(string roleCode) => null!;
}
