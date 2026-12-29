using System;
using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 信号 Start 消费账本（表 <c>sf_signal_consume</c>）。
    /// 同一投递身份 + 作业只启动一次；作业本身保持 Subscribed。
    /// </summary>
    [SooTable(Name = "sf_signal_consume", Caption = "信号消费账本", Type = DBTableType.Table)]
    public class SignalConsumeEntity
    {
        /// <summary>账本主键（列 <c>sc_id</c>）。</summary>
        [SooColumn(Name = "sc_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string SignalConsumeId { get; set; }

        /// <summary>投递身份（列 <c>sc_delivery_id</c>）。优先 MQ MessageId，否则主题+载荷摘要。</summary>
        [SooColumn(Name = "sc_delivery_id", Length = 128)]
        public string DeliveryId { get; set; }

        /// <summary>作业主键（列 <c>sc_job_id</c>）。</summary>
        [SooColumn(Name = "sc_job_id", Length = 64, Tag = "sail.id")]
        public string JobInfoId { get; set; }

        /// <summary>信号主题（列 <c>sc_topic</c>）。</summary>
        [SooColumn(Name = "sc_topic", Length = 128)]
        public string Topic { get; set; }

        /// <summary>Claimed / Succeeded（列 <c>sc_status</c>）。</summary>
        [SooColumn(Name = "sc_status", Length = 32)]
        public string Status { get; set; }

        /// <summary>启动成功后的流程实例（列 <c>sc_proc_instance_id</c>）。</summary>
        [SooColumn(Name = "sc_proc_instance_id", Length = 64, Tag = "sail.id")]
        public string ProcessInstanceId { get; set; }

        /// <summary>占用到期（列 <c>sc_leased_until</c>）。过期后允许重试启动。</summary>
        [SooColumn(Name = "sc_leased_until")]
        public DateTime? LeasedUntil { get; set; }

        /// <summary>创建时间（列 <c>sc_crt_time</c>）。</summary>
        [SooColumn(Name = "sc_crt_time")]
        public DateTime? CreatedDateTime { get; set; }

        /// <summary>更新时间（列 <c>sc_upd_time</c>）。</summary>
        [SooColumn(Name = "sc_upd_time")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    /// <summary>信号 Start 消费账本状态。</summary>
    public static class SignalConsumeStatus
    {
        public const string Claimed = "Claimed";
        public const string Succeeded = "Succeeded";
    }
}
