using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 表单字段-活动编辑权限实体（表 <c>sf_form_act_edit</c>）。
    /// </summary>
    [SooTable(Name = "sf_form_act_edit", Caption = "表单字段节点编辑", Type = DBTableType.Table)]
    public class FieldActivityEditEntity
    {
        /// <summary>主键。</summary>
        [SooColumn(Name = "fa_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string FieldActivityEditId { get; set; }

        /// <summary>流程定义主键（sf_process.p_id）。</summary>
        [SooColumn(Name = "fa_process_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ProcessDefId { get; set; }

        /// <summary>流程业务标识。</summary>
        [SooColumn(Name = "fa_proc_biz_id", Length = 64, Tag = "sail.id")]
        public string ProcessId { get; set; }

        /// <summary>流程名称。</summary>
        [SooColumn(Name = "fa_proc_name", Length = 255)]
        public string ProcessName { get; set; }

        /// <summary>流程版本。</summary>
        [SooColumn(Name = "fa_proc_version", Length = 32)]
        public string ProcessVersion { get; set; }

        /// <summary>活动（节点）标识。</summary>
        [SooColumn(Name = "fa_activity_id", Length = 64)]
        public string ActivityId { get; set; }

        /// <summary>活动（节点）名称。</summary>
        [SooColumn(Name = "fa_activity_name", Length = 255)]
        public string ActivityName { get; set; }

        /// <summary>表单主键。</summary>
        [SooColumn(Name = "fa_form_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string FormId { get; set; }

        /// <summary>表单名称。</summary>
        [SooColumn(Name = "fa_form_name", Length = 200)]
        public string FormName { get; set; }

        /// <summary>表单版本。</summary>
        [SooColumn(Name = "fa_form_version", Length = 32)]
        public string FormVersion { get; set; }

        /// <summary>字段权限内容（JSON 文本）。</summary>
        [SooColumn(Name = "fa_fld_perm", DataType = DataFam.Text, Tag = "sail.text")]
        public string FieldsPermission { get; set; }
    }
}
