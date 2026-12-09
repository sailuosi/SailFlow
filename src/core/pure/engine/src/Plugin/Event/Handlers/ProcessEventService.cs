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
    /// 流程事件服务类
    /// </summary>
    public class ProcessEventService : EventServiceBase, IEventService
    {
#region Property and Constructor
        /// <summary>
        /// 初始化 ProcessEventService 的新实例。
        /// </summary>
        public ProcessEventService(SQLBuilder kit, EventContext context, SailClient client) : base(kit, context, client)
        {
            
        }
        #endregion

        /// <summary>
        /// 按 Id 读取流程实例。
        /// </summary>
        /// <typeparam name="T">实例类型。</typeparam>
        /// <param name="id">流程实例 Id。</param>
        /// <returns>流程实例；类型不符时为 null。</returns>
        public override T GetInstance<T>(string id)
        {
            var pim = Sail.ProcessInstances;
            var kit = Kit.useSQL();
            var entity = pim.GetById(kit, id);
            return entity as T;
        }
    }
}
