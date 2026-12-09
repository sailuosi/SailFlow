using System.Collections.Generic;

namespace sailflow.hub.Resource
{
    /// <summary>
    /// 部门职级查询契约：引擎不内置组织人员表；由宿主实现并经 <see cref="DeptServiceLocator"/> 注册。
    /// </summary>
    public interface IDeptService
    {
        /// <summary>
        /// 按相对当前用户的职级过滤角色用户。
        /// receiverType：1 上级 / 2 同级 / 3 下级。
        /// </summary>
        IList<User> GetUserListByDeptRank(string[] roleIDs, string curUserId, int receiverType);
    }
}
