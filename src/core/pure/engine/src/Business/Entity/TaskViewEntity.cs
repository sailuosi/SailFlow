using System;
using mooSQL.data;
using mooSQL.data.model;
using sailflow.utils;

namespace sailflow.data
{
    /// <summary>
    /// 任务明细读模型（Select + SooJoin，用法同普通实体）。
    /// 主表 <c>sf_task</c> ⋈ <c>sf_act_instance</c> ⋈ <c>sf_proc_instance</c>，
    /// 并 left join 主活动实例以投影 <see cref="MainActivityState"/>。
    /// 不依赖物理视图；写路径仍用 <see cref="TaskEntity"/> 等表实体。
    /// </summary>
    [SooTable(Name = "sf_task", Alias = "t", Caption = "任务明细读模型", Type = DBTableType.Select)]
    [SooJoin(Type = JoinKind.Inner, To = "sf_act_instance", As = "ai",
        OnA = "t.tk_act_instance_id", OnB = "ai.ai_id")]
    [SooJoin(Type = JoinKind.Inner, To = "sf_proc_instance", As = "pi",
        OnA = "t.tk_proc_instance_id", OnB = "pi.pi_id")]
    [SooJoin(Type = JoinKind.Left, To = "sf_act_instance", As = "mai",
        OnA = "ai.ai_m_act_instance_id", OnB = "mai.ai_id")]
    public class TaskViewEntity
    {
        /// <summary>任务主键（列 tk_id）。</summary>
        [SooColumn(Name = "tk_id", Kind = FieldKind.Base, IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string TaskId { get; set; }

        /// <summary>业务通道（列 tk_biz_channel）。</summary>
        [SooColumn(Name = "tk_biz_channel", Kind = FieldKind.Base)]
        public string BizChannel { get; set; }

        /// <summary>业务主键（列 tk_biz_pk）。</summary>
        [SooColumn(Name = "tk_biz_pk", Kind = FieldKind.Base)]
        public string BizPK { get; set; }

        /// <summary>业务单据编码（流程实例 pi_biz_code）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_biz_code",
            Name = "pi_biz_code", Alias = "pi_biz_code")]
        public string BizCode { get; set; }

        /// <summary>流程实例标题（pi_title）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_title",
            Name = "pi_title", Alias = "pi_title")]
        public string Title { get; set; }

        /// <summary>流程定义名快照（pi_name）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_name",
            Name = "pi_name", Alias = "pi_name")]
        public string ProcessName { get; set; }

        /// <summary>所属流程实例 Id（列 tk_proc_instance_id）。</summary>
        [SooColumn(Name = "tk_proc_instance_id", Kind = FieldKind.Base, Length = 64, Tag = "sail.id", IsFK = true)]
        public string ProcessInstanceId { get; set; }

        /// <summary>逻辑流程 Id（pi_process_id）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_process_id",
            Name = "pi_process_id", Alias = "pi_process_id", Length = 64, Tag = "sail.id")]
        public string ProcessId { get; set; }

        /// <summary>启动时所依据的流程版本（pi_version）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_version",
            Name = "pi_version", Alias = "pi_version")]
        public string Version { get; set; }

        /// <summary>BPMN 活动定义 Id（列 tk_activity_id）。</summary>
        [SooColumn(Name = "tk_activity_id", Kind = FieldKind.Base)]
        public string ActivityId { get; set; }

        /// <summary>所属活动实例 Id（列 tk_act_instance_id）。</summary>
        [SooColumn(Name = "tk_act_instance_id", Kind = FieldKind.Base, Length = 64, Tag = "sail.id", IsFK = true)]
        public string ActivityInstanceId { get; set; }

        /// <summary>群待办只从所在活动读取群号，不探测明细分表。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_fission_cohort_id",
            Name = "ai_fission_cohort_id", Alias = "ai_fission_cohort_id", Length = 64, Tag = "sail.id")]
        public string FissionCohortId { get; set; }

        /// <summary>活动名称快照（ai_activity_name）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_activity_name",
            Name = "ai_activity_name", Alias = "ai_activity_name")]
        public string ActivityName { get; set; }

        /// <summary>活动编码快照（ai_activity_code）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_activity_code",
            Name = "ai_activity_code", Alias = "ai_activity_code")]
        public string ActivityCode { get; set; }

        /// <summary>活动类型（ai_activity_type）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_activity_type",
            Name = "ai_activity_type", Alias = "ai_activity_type")]
        public short? ActivityType { get; set; }

        /// <summary>是否工作项（ai_work_item_type）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_work_item_type",
            Name = "ai_work_item_type", Alias = "ai_work_item_type")]
        public short? WorkItemType { get; set; }

        /// <summary>任务类型（列 tk_task_type）。</summary>
        [SooColumn(Name = "tk_task_type", Kind = FieldKind.Base)]
        public short? TaskType { get; set; }

        /// <summary>子流程类型（pi_sub_proc_type）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_sub_proc_type",
            Name = "pi_sub_proc_type", Alias = "pi_sub_proc_type")]
        public short? SubProcessType { get; set; }

        /// <summary>外部引用子流程的定义行 Id（pi_sub_process_id）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_sub_process_id",
            Name = "pi_sub_process_id", Alias = "pi_sub_process_id", Length = 64, Tag = "sail.id")]
        public string SubProcessDefId { get; set; }

        /// <summary>子流程逻辑 ProcessId（pi_sub_proc_id）：引用为被调流程，嵌套为父流程 Guid。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_sub_proc_id",
            Name = "pi_sub_proc_id", Alias = "pi_sub_proc_id", Length = 64, Tag = "sail.id")]
        public string SubProcessId { get; set; }

        /// <summary>唤起方活动定义 Id（pi_i_activity_id），嵌套子图 BPMN 节点 id。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_i_activity_id",
            Name = "pi_i_activity_id", Alias = "pi_i_activity_id", Length = 64)]
        public string InvokedActivityId { get; set; }

        /// <summary>被委托的原任务 Id（列 tk_entr_task_id）。</summary>
        [SooColumn(Name = "tk_entr_task_id", Kind = FieldKind.Base, Length = 64, Tag = "sail.id", IsFK = true)]
        public string EntrustedTaskId { get; set; }

        /// <summary>票权（列 tk_weight）。</summary>
        [SooColumn(Name = "tk_weight", Kind = FieldKind.Base)]
        public decimal? Weight { get; set; }

        /// <summary>委托代批所代理的根办理人 SignId（列 tk_proxy_sign_id）。</summary>
        [SooColumn(Name = "tk_proxy_sign_id", Kind = FieldKind.Base, Length = 64)]
        public string ProxySignId { get; set; }

        /// <summary>结束类型码（列 tk_end_type）。</summary>
        [SooColumn(Name = "tk_end_type", Kind = FieldKind.Base, Length = 64)]
        public string EndType { get; set; }

        /// <summary>办结简约描述（列 tk_end_text）。</summary>
        [SooColumn(Name = "tk_end_text", Kind = FieldKind.Base, Length = 255)]
        public string EndText { get; set; }

        /// <summary>办理人角色（列 tk_assignee_role）。</summary>
        [SooColumn(Name = "tk_assignee_role", Kind = FieldKind.Base)]
        public int? AssigneeRole { get; set; }

        /// <summary>沟通参与者指向的源审批任务 Id（列 tk_consult_src_task_id）。</summary>
        [SooColumn(Name = "tk_consult_src_task_id", Kind = FieldKind.Base, Length = 64, Tag = "sail.id", IsFK = true)]
        public string ConsultSrcTaskId { get; set; }

        /// <summary>会签主活动实例 Id（ai_m_act_instance_id）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_m_act_instance_id",
            Name = "ai_m_act_instance_id", Alias = "ai_m_act_instance_id", Length = 64, Tag = "sail.id")]
        public string MainActInstanceId { get; set; }

        /// <summary>会签完成序/通过阈值（ai_cmp_order）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_cmp_order",
            Name = "ai_cmp_order", Alias = "ai_cmp_order")]
        public float? CompleteOrder { get; set; }

        /// <summary>办理对象类型（列 tk_sign_kind）。</summary>
        [SooColumn(Name = "tk_sign_kind", Kind = FieldKind.Base)]
        public int? SignKind { get; set; }

        /// <summary>办理对象引用 Id（列 tk_sign_id）。</summary>
        [SooColumn(Name = "tk_sign_id", Kind = FieldKind.Base)]
        public string SignId { get; set; }

        /// <summary>办理对象显示名（列 tk_sign_name）。</summary>
        [SooColumn(Name = "tk_sign_name", Kind = FieldKind.Base)]
        public string SignName { get; set; }

        /// <summary>会签/队列办理序号（列 tk_idx）。</summary>
        [SooColumn(Name = "tk_idx", Kind = FieldKind.Base)]
        public int? Idx { get; set; }

        /// <summary>办理缓急（列 tk_hurry）。</summary>
        [SooColumn(Name = "tk_hurry", Kind = FieldKind.Base)]
        public int? Hurry { get; set; }

        /// <summary>提醒内容（列 tk_tips）。</summary>
        [SooColumn(Name = "tk_tips", Kind = FieldKind.Base)]
        public string Tips { get; set; }

        /// <summary>组别 Id（列 tk_group_id）。</summary>
        [SooColumn(Name = "tk_group_id", Kind = FieldKind.Base)]
        public string GroupId { get; set; }

        /// <summary>组别名称（列 tk_group_name）。</summary>
        [SooColumn(Name = "tk_group_name", Kind = FieldKind.Base)]
        public string GroupName { get; set; }

        /// <summary>组内身份（列 tk_group_role）。</summary>
        [SooColumn(Name = "tk_group_role", Kind = FieldKind.Base)]
        public string GroupRole { get; set; }

        /// <summary>办理单位 Id（列 tk_unit_id）。</summary>
        [SooColumn(Name = "tk_unit_id", Kind = FieldKind.Base)]
        public string UnitId { get; set; }

        /// <summary>办理单位编码（列 tk_unit_code）。</summary>
        [SooColumn(Name = "tk_unit_code", Kind = FieldKind.Base)]
        public string UnitCode { get; set; }

        /// <summary>办理单位名称（列 tk_unit_name）。</summary>
        [SooColumn(Name = "tk_unit_name", Kind = FieldKind.Base)]
        public string UnitName { get; set; }

        /// <summary>业务侧待办邮件发送标记（列 tk_is_email_sent）。</summary>
        [SooColumn(Name = "tk_is_email_sent", Kind = FieldKind.Base)]
        public byte? IsEMailSent { get; set; }

        /// <summary>是否已阅（列 tk_is_read）。</summary>
        [SooColumn(Name = "tk_is_read", Kind = FieldKind.Base)]
        public byte? IsRead { get; set; }

        /// <summary>首次已阅时刻（列 tk_read_at）。</summary>
        [SooColumn(Name = "tk_read_at", Kind = FieldKind.Base)]
        public DateTime? ReadAt { get; set; }

        /// <summary>审批/办理意见（列 tk_msg）。</summary>
        [SooColumn(Name = "tk_msg", Kind = FieldKind.Base)]
        public string Msg { get; set; }

        /// <summary>行级扩展参数（列 tk_row_para）。</summary>
        [SooColumn(Name = "tk_row_para", Kind = FieldKind.Base)]
        public string RowPara { get; set; }

        /// <summary>审批意见态（ai_aprv_state）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_aprv_state",
            Name = "ai_aprv_state", Alias = "ai_aprv_state")]
        public short? ApprovalStatus { get; set; }

        /// <summary>创建时间（列 tk_crt_time）。</summary>
        [SooColumn(Name = "tk_crt_time", Kind = FieldKind.Base)]
        public DateTime? CreatedDateTime { get; set; }

        /// <summary>发送时间（列 tk_send_at）。</summary>
        [SooColumn(Name = "tk_send_at", Kind = FieldKind.Base)]
        public DateTime? SendAt { get; set; }

        /// <summary>首次下达时间（列 tk_got_at）。</summary>
        [SooColumn(Name = "tk_got_at", Kind = FieldKind.Base)]
        public DateTime? GotAt { get; set; }

        /// <summary>激活可办时间（列 tk_active_at）。</summary>
        [SooColumn(Name = "tk_active_at", Kind = FieldKind.Base)]
        public DateTime? ActiveAt { get; set; }

        /// <summary>个人应完成时间（列 tk_due_at）。</summary>
        [SooColumn(Name = "tk_due_at", Kind = FieldKind.Base)]
        public DateTime? DueAt { get; set; }

        /// <summary>更新时间（列 tk_upd_time）。</summary>
        [SooColumn(Name = "tk_upd_time", Kind = FieldKind.Base)]
        public DateTime? UpdatedDateTime { get; set; }

        /// <summary>办结时间（列 tk_completed_at）。</summary>
        [SooColumn(Name = "tk_completed_at", Kind = FieldKind.Base)]
        public DateTime? CompletedAt { get; set; }

        /// <summary>办结人 Id（列 tk_end_user_id）。</summary>
        [SooColumn(Name = "tk_end_user_id", Kind = FieldKind.Base)]
        public string EndedUserId { get; set; }

        /// <summary>办结人姓名（列 tk_end_user_name）。</summary>
        [SooColumn(Name = "tk_end_user_name", Kind = FieldKind.Base)]
        public string EndedUserName { get; set; }

        /// <summary>任务状态（列 tk_task_state）。</summary>
        [SooColumn(Name = "tk_task_state", Kind = FieldKind.Base)]
        public short? TaskState { get; set; }

        /// <summary>活动运行状态（ai_activity_state）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "ai", SrcField = "ai_activity_state",
            Name = "ai_activity_state", Alias = "ai_activity_state")]
        public short? ActivityState { get; set; }

        /// <summary>会签主活动实例状态（mai.ai_activity_state）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "mai", SrcField = "ai_activity_state",
            Name = "ai_mn_activity_state", Alias = "ai_mn_activity_state")]
        public short? MainActivityState { get; set; }

        /// <summary>记录作废标记（列 tk_rec_invalid）。</summary>
        [SooColumn(Name = "tk_rec_invalid", Kind = FieldKind.Base)]
        public byte? RecordStatusInvalid { get; set; }

        /// <summary>流程实例运行状态（pi_process_state）。</summary>
        [SooColumn(Kind = FieldKind.Join, SrcTable = "pi", SrcField = "pi_process_state",
            Name = "pi_process_state", Alias = "pi_process_state")]
        public short? ProcessState { get; set; }
    }
}
