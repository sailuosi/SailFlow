using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.events;

using sailflow.hosting;
namespace sailflow.events
{
    /// <summary>
    /// 活动事件服务类
    /// </summary>
    public class ActivityEventService : EventServiceBase, IEventService
    {
        /// <summary>
        /// 用事务 kit、事件上下文与客户端构造活动事件服务。
        /// </summary>
        /// <param name="kit">本请求事务 kit。</param>
        /// <param name="context">事件执行上下文。</param>
        /// <param name="client">引擎客户端。</param>
        public ActivityEventService(SQLBuilder kit, EventContext context, SailClient client) : base(kit, context, client)
        {

        }

        /// <summary>
        /// 按 Id 读取活动实例。
        /// </summary>
        /// <typeparam name="T">实例类型。</typeparam>
        /// <param name="id">活动实例 Id。</param>
        /// <returns>活动实例；类型不符时为 null。</returns>
        public override T GetInstance<T>(string id)
        {
            var aim = Sail.ManagerFactory.Activities;
            var entity = aim.GetById(Kit.useSQL(), id);
            return entity as T;
        }
    }
}
