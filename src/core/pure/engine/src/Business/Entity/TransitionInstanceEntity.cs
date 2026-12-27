using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 办理痕迹实体（表 <c>sf_track</c>）。
    /// 既记录 from→to 连线，也承载意见正文、办理人扩展与批示分组投影。
    /// </summary>
    [SooTable(Name = "sf_track", Caption = "办理痕迹", Type = DBTableType.Table)]
    public class TrackEntity
    {
        /// <summary>
        /// 转移实例主键（列 <c>ti_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id")]
        public string TrackId { get; set; }

        /// <summary>
        /// BPMN 连线/转移定义 Id（列 <c>ti_tran_id</c>），非表外键。
        /// </summary>
        [SooColumn(Name = "ti_tran_id", Length = 64)]
        public string TransitionId { get; set; }

        /// <summary>
        /// 业务通道冗余（列 <c>ti_biz_channel</c>）。
        /// </summary>
        [SooColumn(Name = "ti_biz_channel", Length = 128)]
        public string BizChannel { get; set; }

        /// <summary>
        /// 业务主键冗余（列 <c>ti_biz_pk</c>）。
        /// </summary>
        [SooColumn(Name = "ti_biz_pk", Length = 128)]
        public string BizPK { get; set; }

        /// <summary>
        /// 所属流程实例 Id（列 <c>ti_proc_instance_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_proc_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ProcessInstanceId { get; set; }

        /// <summary>
        /// 逻辑流程 Id（列 <c>ti_process_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_process_id", Length = 64, Tag = "sail.id")]
        public string ProcessId { get; set; }

        /// <summary>
        /// 转移类型（列 <c>ti_tran_type</c>），见 <see cref="sailflow.utils.TransitionTypeEnum"/>。
        /// 1=Forward 前行；2=Withdrawed 撤销；4=Sendback 退回；8=Reversed 返签；
        /// 14=Backward（后退合集）；16=Loop 自身循环。
        /// </summary>
        [SooColumn(Name = "ti_tran_type")]
        public byte? TransitionType { get; set; }

        /// <summary>
        /// 跳转飞行类型（列 <c>ti_fly_type</c>），见 <see cref="sailflow.utils.TransitionFlyingTypeEnum"/>。
        /// 0=NotFlying 普通连线；1=ForwardFlying 向前跳转；2=BackwardFlying 向后跳转。
        /// </summary>
        [SooColumn(Name = "ti_fly_type")]
        public byte? FlyingType { get; set; }

        /// <summary>
        /// 来源活动实例 Id（列 <c>ti_f_act_instance_id</c>；角色 f=from）。
        /// </summary>
        [SooColumn(Name = "ti_f_act_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string FromActInstanceId { get; set; }

        /// <summary>
        /// 来源活动定义 Id（列 <c>ti_frm_activity_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_from_act_id", Length = 64)]
        public string FromActId { get; set; }

        /// <summary>
        /// 来源活动类型（列 <c>ti_frm_activity_type</c>），见 <see cref="sailflow.utils.ActivityTypeEnum"/>。
        /// </summary>
        [SooColumn(Name = "ti_from_act_type")]
        public short? FromActType { get; set; }

        /// <summary>
        /// 来源活动名称快照（列 <c>ti_frm_activity_name</c>）。
        /// </summary>
        [SooColumn(Name = "ti_from_act_name", Length = 255)]
        public string FromActName { get; set; }

        /// <summary>
        /// 去向活动实例 Id（列 <c>ti_t_act_instance_id</c>；角色 t=to）。
        /// </summary>
        [SooColumn(Name = "ti_to_act_instance_id", Length = 64, Tag = "sail.id", IsFK = true)]
        public string ToActInstanceId { get; set; }

        /// <summary>
        /// 去向活动定义 Id（列 <c>ti_to_activity_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_to_act_id", Length = 64)]
        public string ToActId { get; set; }

        /// <summary>
        /// 去向活动类型（列 <c>ti_to_activity_type</c>），见 <see cref="sailflow.utils.ActivityTypeEnum"/>。
        /// </summary>
        [SooColumn(Name = "ti_to_act_type")]
        public short? ToActType { get; set; }

        /// <summary>
        /// 去向活动名称快照（列 <c>ti_to_activity_name</c>）。
        /// </summary>
        [SooColumn(Name = "ti_to_act_name", Length = 255)]
        public string ToActName { get; set; }

        /// <summary>
        /// 连线条件解析结果（列 <c>ti_cond_result</c>），见 <see cref="sailflow.utils.ConditionParseResultEnum"/>。
        /// 0=NotPassed 未通过；1=Passed 满足条件（本转移被选中执行）。
        /// </summary>
        [SooColumn(Name = "ti_cond_result")]
        public byte? ConditionParsedResult { get; set; }

        /// <summary>
        /// 创建人 Id（列 <c>ti_crt_user_id</c>），通常为触发流转的办理人。
        /// </summary>
        [SooColumn(Name = "ti_crt_user_id", Length = 64, Caption = "创建人Id")]
        public string CreatedUserId { get; set; }

        /// <summary>
        /// 创建人姓名（列 <c>ti_crt_user_name</c>）。
        /// </summary>
        [SooColumn(Name = "ti_crt_user_name", Length = 128, Caption = "创建人姓名")]
        public string CreatedUserName { get; set; }

        /// <summary>
        /// 创建时间（列 <c>ti_crt_time</c>）。
        /// </summary>
        [SooColumn(Name = "ti_crt_time", Caption = "创建时间")]
        public DateTime? CreatedDateTime { get; set; }

        /// <summary>
        /// 记录作废标记（列 <c>ti_rec_invalid</c>）：0=有效；1=软删/已撤回。
        /// </summary>
        [SooColumn(Name = "ti_rec_invalid", Caption = "作废标记")]
        public byte? RecordStatusInvalid { get; set; }

        // ── 痕迹共用（平时办理也写；对齐 Task 列长）──

        /// <summary>
        /// 办理意见 / 批示正文共用（列 <c>ti_msg</c>；对齐 <c>tk_msg</c>=500）。
        /// </summary>
        [SooColumn(Name = "ti_msg", Length = 500, Caption = "意见正文")]
        public string Msg { get; set; }

        /// <summary>
        /// 办理人单位 Id（列 <c>ti_unit_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_unit_id", Length = 64, Caption = "单位Id")]
        public string UnitId { get; set; }

        /// <summary>
        /// 办理人单位编码（列 <c>ti_unit_code</c>）。
        /// </summary>
        [SooColumn(Name = "ti_unit_code", Length = 64, Caption = "单位编码")]
        public string UnitCode { get; set; }

        /// <summary>
        /// 办理人单位名称（列 <c>ti_unit_name</c>）。
        /// </summary>
        [SooColumn(Name = "ti_unit_name", Length = 255, Caption = "单位名称")]
        public string UnitName { get; set; }

        /// <summary>
        /// 签名图 URL（列 <c>ti_sign_pic_url</c>）。
        /// </summary>
        [SooColumn(Name = "ti_sign_pic_url", Length = 500, Caption = "签名图")]
        public string SignPicUrl { get; set; }

        /// <summary>
        /// 关联办结待办 Id（列 <c>ti_task_id</c>）。
        /// </summary>
        [SooColumn(Name = "ti_task_id", Length = 64, Tag = "sail.id", Caption = "任务Id")]
        public string TaskId { get; set; }

        /// <summary>
        /// 办理动词 Id（列 <c>ti_verb_id</c>），如 Approve/Reject。
        /// </summary>
        [SooColumn(Name = "ti_verb_id", Length = 64, Caption = "动词Id")]
        public string VerbId { get; set; }

        // ── 批示/增强（普通轨可空；短码字符串）──

        /// <summary>
        /// 痕迹种类（列 <c>ti_kind</c>），见 <see cref="sailflow.utils.TrackKinds"/>；缺省 Transition。
        /// </summary>
        [SooColumn(Name = "ti_kind", Length = 64, Caption = "痕迹种类")]
        public string TrackKind { get; set; }

        /// <summary>
        /// 批示分组 key（列 <c>ti_group_key</c>）；有值则进批示墙。
        /// </summary>
        [SooColumn(Name = "ti_group_key", Length = 64, Caption = "批示分组")]
        public string GroupKey { get; set; }

        /// <summary>
        /// 分组标题快照（列 <c>ti_group_title</c>）；可选。
        /// </summary>
        [SooColumn(Name = "ti_group_title", Length = 255, Caption = "分组标题快照")]
        public string GroupTitleSnapshot { get; set; }

        /// <summary>
        /// 态度短码（列 <c>ti_attitude</c>），如 Agree/Disagree。
        /// </summary>
        [SooColumn(Name = "ti_attitude", Length = 64, Caption = "态度")]
        public string Attitude { get; set; }

        /// <summary>
        /// 来源短码（列 <c>ti_source</c>），见 <see cref="sailflow.utils.TrackSources"/>。
        /// </summary>
        [SooColumn(Name = "ti_source", Length = 64, Caption = "来源")]
        public string Source { get; set; }

        /// <summary>
        /// 回复目标轨迹 Id（列 <c>ti_reply_to</c>；P2）。
        /// </summary>
        [SooColumn(Name = "ti_reply_to", Length = 64, Tag = "sail.id", Caption = "回复目标")]
        public string ReplyToTrackId { get; set; }

        /// <summary>
        /// ShowLatest 被盖链（列 <c>ti_superseded_by</c>）。
        /// </summary>
        [SooColumn(Name = "ti_superseded_by", Length = 64, Tag = "sail.id", Caption = "被盖替Id")]
        public string SupersededById { get; set; }

        /// <summary>
        /// Host 鉴权通过标记（列 <c>ti_auth_ok</c>）。
        /// </summary>
        [SooColumn(Name = "ti_auth_ok", Caption = "鉴权通过")]
        public byte? AuthVerified { get; set; }

        /// <summary>
        /// @提及快照 JSON（列 <c>ti_mentions</c>），形如 [{"userId":"…","userName":"…"}]。
        /// </summary>
        [SooColumn(Name = "ti_mentions", Length = 2000, Caption = "@提及")]
        public string MentionsJson { get; set; }

        /// <summary>
        /// 办理接收人快照 JSON（列 <c>ti_targets</c>），形如 [{"userId":"…","userName":"…"}]。
        /// 转办、委派、加签、沟通、加减人、抄送写入；连线轨可空。
        /// </summary>
        [SooColumn(Name = "ti_targets", Length = 2000, Caption = "接收人快照")]
        public string TargetsJson { get; set; }
    }
}
