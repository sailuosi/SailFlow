using System;
using mooSQL.data;

namespace sailflow.data
{
    /// <summary>
    /// 批示/痕迹附件旁表（<c>sf_track_attach</c>）。挂在 <see cref="TrackEntity.TrackId"/> 上。
    /// </summary>
    [SooTable(Name = "sf_track_attach", Caption = "痕迹附件", Type = DBTableType.Table)]
    public class TrackAttachEntity
    {
        /// <summary>附件行 Id。</summary>
        [SooColumn(Name = "ta_id", IsPrimaryKey = true, AutoKey = "SailId", Length = 64, Tag = "sail.id", Caption = "附件行Id")]
        public string TrackAttachId { get; set; }

        /// <summary>关联轨迹 Id。</summary>
        [SooColumn(Name = "ta_track_id", Length = 64, Tag = "sail.id", IsFK = true, Caption = "轨迹Id")]
        public string TrackId { get; set; }

        /// <summary>流程实例 Id。</summary>
        [SooColumn(Name = "ta_proc_instance_id", Length = 64, Tag = "sail.id", IsFK = true, Caption = "流程实例Id")]
        public string ProcessInstanceId { get; set; }

        /// <summary>文件 Id。</summary>
        [SooColumn(Name = "ta_file_id", Length = 64, Caption = "文件Id")]
        public string FileId { get; set; }

        /// <summary>文件名。</summary>
        [SooColumn(Name = "ta_file_name", Length = 255, Caption = "文件名")]
        public string FileName { get; set; }

        /// <summary>访问 URL。</summary>
        [SooColumn(Name = "ta_url", Length = 500, Caption = "访问URL")]
        public string Url { get; set; }

        /// <summary>文件大小（KB）。</summary>
        [SooColumn(Name = "ta_size_kb", Caption = "大小KB")]
        public int? SizeKb { get; set; }

        /// <summary>上传人 Id。</summary>
        [SooColumn(Name = "ta_created_user_id", Length = 64, Caption = "上传人Id")]
        public string CreatedUserId { get; set; }

        /// <summary>上传人姓名。</summary>
        [SooColumn(Name = "ta_created_user_name", Length = 64, Caption = "上传人")]
        public string CreatedUserName { get; set; }

        /// <summary>上传时间。</summary>
        [SooColumn(Name = "ta_created_dt", Caption = "上传时间")]
        public DateTime? CreatedDateTime { get; set; }
    }
}
