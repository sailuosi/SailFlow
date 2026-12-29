using System;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>信号 Start 消费账本纯库交互。</summary>
    public interface ISignalConsumeStorage
    {
        /// <summary>按投递身份与作业读取账本行。</summary>
        SignalConsumeEntity GetByDeliveryJob(SQLBuilder kit, string deliveryId, string jobInfoId);

        /// <summary>插入占用行。唯一冲突时返回 false。</summary>
        bool TryInsertClaimed(SQLBuilder kit, SignalConsumeEntity entity);

        /// <summary>过期占用重新抢占。返回影响行数。</summary>
        int CasReclaimExpired(SQLBuilder kit, string id, DateTime now, DateTime leasedUntil);

        /// <summary>占用成功后记完成并写入实例 Id。</summary>
        int CasMarkSucceeded(SQLBuilder kit, string id, string processInstanceId, DateTime now);

        /// <summary>启动失败时释放占用，便于重投再抢。</summary>
        int DeleteClaimed(SQLBuilder kit, string id);
    }
}
