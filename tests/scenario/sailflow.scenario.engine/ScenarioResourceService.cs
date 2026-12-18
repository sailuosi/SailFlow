using sailflow.hub.Resource;

namespace sailflow.scenario.engine;

/// <summary>场景层假组织：按 seed actors 动态注册，满足 IResourceService 硬依赖。</summary>
public sealed class ScenarioResourceService : IResourceService
{
    readonly Dictionary<string, User> _users = new(StringComparer.OrdinalIgnoreCase);

    public void UpsertActor(string userId, string? userName)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return;
        _users[userId] = new User
        {
            UserId = userId,
            UserName = string.IsNullOrWhiteSpace(userName) ? userId : userName
        };
    }

    public IList<Role> GetRoleAll() => Array.Empty<Role>();
    public IList<User> GetUserListByRoles(string[] roleIds) => Array.Empty<User>();
    public IList<Role> FillUsersIntoRoles(string[] roleIds) => Array.Empty<Role>();
    public IList<User> GetUserAll() => _users.Values.ToList();
    public User GetUserById(string id)
        => _users.TryGetValue(id, out var u) ? u : null!;
    public IList<User> GetUserListByRole(string roleId) => Array.Empty<User>();
    public IList<User> GetUserListByRoleCode(string roleCode) => Array.Empty<User>();
    public IList<User> GetUserListByRoleReceiverType(string[] roleIds, string curUserId, int receiverType)
        => Array.Empty<User>();
    public Role GetRoleByCode(string roleCode) => null!;
}
