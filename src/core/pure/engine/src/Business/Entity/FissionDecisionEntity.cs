using System;
using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 裂变行级决策史（表 <c>sf_fission_decision</c>）。
    /// 每次办理每条被点名明细一行，供按 ItemId 回放。
    /// </summary>
    [SooTable(Name = "sf_fission_decision", Caption = "裂变决策", Type = DBTableType.Table)]
    public class FissionDecisionEntity
    {
        /// <summary>决策主键（列 <c>fd_id</c>）。</summary>
        [SooColumn(Name = "fd_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string FissionDecisionId { get; set; }

        /// <summary>逻辑流程 Id（列 <c>fd_process_id</c>）。</summary>
        [SooColumn(Name = "fd_process_id", Length = 64, Tag = "sail.id")]
        public string ProcessId { get; set; }

        /// <summary>批次实例（列 <c>fd_proc_instance_id</c>）。</summary>
        [SooColumn(Name = "fd_proc_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ProcessInstanceId { get; set; }

        /// <summary>明细（列 <c>fd_fission_item_id</c>）。</summary>
        [SooColumn(Name = "fd_fission_item_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string FissionItemId { get; set; }

        /// <summary>办理时所在群（列 <c>fd_fission_cohort_id</c>）。</summary>
        [SooColumn(Name = "fd_fission_cohort_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string FissionCohortId { get; set; }

        /// <summary>本次决策分配到的群，后续熔合不覆盖本次分配。</summary>
        [SooColumn(Name = "fd_target_cohort_id", Length = 64, Tag = "sail.id")]
        public string TargetCohortId { get; set; }

        /// <summary>动词 Approve / SendBack / Reject / Hold / Resend（列 <c>fd_verb</c>）。</summary>
        [SooColumn(Name = "fd_verb", Length = 16)]
        public string Verb { get; set; }

        /// <summary>退回落点活动定义 Id（列 <c>fd_activity_id</c>）。</summary>
        [SooColumn(Name = "fd_activity_id", Length = 64)]
        public string ActivityId { get; set; }

        /// <summary>意见（列 <c>fd_opinion</c>）。</summary>
        [SooColumn(Name = "fd_opinion", Length = 500)]
        public string Opinion { get; set; }

        /// <summary>办理时世代（列 <c>fd_generation</c>）。</summary>
        [SooColumn(Name = "fd_generation")]
        public int? Generation { get; set; }

        /// <summary>办理人 Id（列 <c>fd_crt_user_id</c>）。</summary>
        [SooColumn(Name = "fd_crt_user_id", Length = 64)]
        public string CreatedUserId { get; set; }

        /// <summary>办理人姓名（列 <c>fd_crt_user_name</c>）。</summary>
        [SooColumn(Name = "fd_crt_user_name", Length = 128)]
        public string CreatedUserName { get; set; }

        /// <summary>办理时间（列 <c>fd_crt_time</c>）。</summary>
        [SooColumn(Name = "fd_crt_time")]
        public DateTime? CreatedDateTime { get; set; }
    }
}
