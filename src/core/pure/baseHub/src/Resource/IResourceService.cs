using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.hub.Resource
{
    /// <summary>
    /// 资源/组织人员契约：引擎不绑定宿主组织表；由宿主 UseXxx 具化后经 <see cref="ResourceServiceLocator"/> 注册。
    /// </summary>
    public interface IResourceService
    {
        /// <summary>全部角色。</summary>
        IList<Role> GetRoleAll();
        /// <summary>按多个角色 Id 取用户列表。</summary>
        IList<User> GetUserListByRoles(string[] roleIds);
        /// <summary>按角色 Id 填充各角色下的用户。</summary>
        IList<Role> FillUsersIntoRoles(string[] roleIds);
        /// <summary>全部用户。</summary>
        IList<User> GetUserAll();
        /// <summary>按用户 Id 取用户。</summary>
        User GetUserById(string id);
        /// <summary>按角色 Id 取用户列表。</summary>
        IList<User> GetUserListByRole(string roleId);
        /// <summary>按角色编码取用户列表。</summary>
        IList<User> GetUserListByRoleCode(string roleCode);
        /// <summary>按角色与接收人类型过滤用户（含当前用户上下文）。</summary>
        IList<User> GetUserListByRoleReceiverType(string[] roleIds, string curUserId, int receiverType);
        /// <summary>按角色编码取角色。</summary>
        Role GetRoleByCode(string roleCode);
    }
}
