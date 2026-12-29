using System;
using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 裂变群令牌实体（表 <c>sf_fission_cohort</c>）。
    /// 同一活动、同一方向上的明细集合；一群对应一条顶层活动实例。
    /// </summary>
    [SooTable(Name = "sf_fission_cohort", Caption = "裂变群", Type = DBTableType.Table)]
    public class FissionCohortEntity
    {
        /// <summary>群主键（列 <c>fc_id</c>）。</summary>
        [SooColumn(Name = "fc_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string FissionCohortId { get; set; }

        /// <summary>父群（列 <c>fc_parent_id</c>）。</summary>
        [SooColumn(Name = "fc_parent_id", Length = 64, Tag = "sail.id")]
        public string ParentId { get; set; }

        /// <summary>所属批次实例（列 <c>fc_proc_instance_id</c>）。</summary>
        [SooColumn(Name = "fc_proc_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ProcessInstanceId { get; set; }

        /// <summary>逻辑流程 Id（列 <c>fc_process_id</c>）。</summary>
        [SooColumn(Name = "fc_process_id", Length = 64, Tag = "sail.id")]
        public string ProcessId { get; set; }

        /// <summary>当前活动实例（列 <c>fc_act_instance_id</c>）。</summary>
        [SooColumn(Name = "fc_act_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ActivityInstanceId { get; set; }

        /// <summary>职能支路的根群。支内投影按原 ItemId 保存，避免复制业务行。</summary>
        [SooColumn(Name = "fc_branch_id", Length = 64, Tag = "sail.id")]
        public string BranchId { get; set; }

        /// <summary>方向 Forward / Backward / Hold（列 <c>fc_direction</c>）。</summary>
        [SooColumn(Name = "fc_direction", Length = 16)]
        public string Direction { get; set; }

        /// <summary>群状态 Live / Joined / Rejected / Cancelled（列 <c>fc_state</c>）。</summary>
        [SooColumn(Name = "fc_state", Length = 16)]
        public string State { get; set; }

        /// <summary>活成员数缓存（列 <c>fc_item_count</c>）。</summary>
        [SooColumn(Name = "fc_item_count")]
        public int? ItemCount { get; set; }

        /// <summary>裂变世代（列 <c>fc_generation</c>）。</summary>
        [SooColumn(Name = "fc_generation")]
        public int? Generation { get; set; }

        /// <summary>群级退回来源活动实例（列 <c>fc_s_act_instance_id</c>）。</summary>
        [SooColumn(Name = "fc_s_act_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string BackSrcActInstanceId { get; set; }

        /// <summary>WaitAll 停在汇聚（列 <c>fc_join_hold</c>）。</summary>
        [SooColumn(Name = "fc_join_hold")]
        public byte? JoinHold { get; set; }

        /// <summary>创建时间（列 <c>fc_crt_time</c>）。</summary>
        [SooColumn(Name = "fc_crt_time")]
        public DateTime? CreatedDateTime { get; set; }

        /// <summary>更新时间（列 <c>fc_upd_time</c>）。</summary>
        [SooColumn(Name = "fc_upd_time")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
