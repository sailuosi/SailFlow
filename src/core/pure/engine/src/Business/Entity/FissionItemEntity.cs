using System;
using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 裂变明细实体（表 <c>sf_fission_item</c>）。
    /// 批次实例内一行可独立给出审批结论；路由键 <c>fi_process_id</c> 预留热分表。
    /// </summary>
    [SooTable(Name = "sf_fission_item", Caption = "裂变明细", Type = DBTableType.Table)]
    public class FissionItemEntity
    {
        /// <summary>明细主键（列 <c>fi_id</c>）。</summary>
        [SooColumn(Name = "fi_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string FissionItemId { get; set; }

        /// <summary>所属批次实例（列 <c>fi_proc_instance_id</c>）。</summary>
        [SooColumn(Name = "fi_proc_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ProcessInstanceId { get; set; }

        /// <summary>逻辑流程 Id，分表路由键（列 <c>fi_process_id</c>）。</summary>
        [SooColumn(Name = "fi_process_id", Length = 64, Tag = "sail.id")]
        public string ProcessId { get; set; }

        /// <summary>行业务主键（列 <c>fi_item_biz_pk</c>）。</summary>
        [SooColumn(Name = "fi_item_biz_pk", Length = 128)]
        public string ItemBizPK { get; set; }

        /// <summary>行业务编码（列 <c>fi_item_biz_code</c>）。</summary>
        [SooColumn(Name = "fi_item_biz_code", Length = 64)]
        public string ItemBizCode { get; set; }

        /// <summary>行标题（列 <c>fi_title</c>）。</summary>
        [SooColumn(Name = "fi_title", Length = 255)]
        public string Title { get; set; }

        /// <summary>当前群（列 <c>fi_fission_cohort_id</c>）。</summary>
        [SooColumn(Name = "fi_fission_cohort_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string FissionCohortId { get; set; }

        /// <summary>明细状态（列 <c>fi_state</c>）。</summary>
        [SooColumn(Name = "fi_state", Length = 32)]
        public string State { get; set; }

        /// <summary>本岗已通过冻结（列 <c>fi_frozen</c>）。</summary>
        [SooColumn(Name = "fi_frozen")]
        public byte? Frozen { get; set; }

        /// <summary>最近裂变世代（列 <c>fi_generation</c>）。</summary>
        [SooColumn(Name = "fi_generation")]
        public int? Generation { get; set; }

        /// <summary>创建时间（列 <c>fi_crt_time</c>）。</summary>
        [SooColumn(Name = "fi_crt_time")]
        public DateTime? CreatedDateTime { get; set; }

        /// <summary>更新时间（列 <c>fi_upd_time</c>）。</summary>
        [SooColumn(Name = "fi_upd_time")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
