using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// The performer object of the task
    /// 任务的执行者对象
    /// </summary>
    public class Performer
    {
        /// <summary>
        /// Construct mehtod
        /// 构造函数
        /// </summary>
        public Performer(string userId, string userName)
        {
            UserId = userId;
            UserName = userName;
        }

        /// <summary>
        /// User Id
        /// 用户Id
        /// </summary>
        public string UserId
        {
            get;
            set;
        }

        /// <summary>
        /// User Name
        /// 用户名称
        /// </summary>
        public string UserName
        {
            get;
            set;
        }

        /// <summary>
        /// 办理组别标识（Leave 用；一维办理可空）。勿与企业单位 Unit* 混用。
        /// </summary>
        public string GroupId { get; set; }

        /// <summary>组别展示名（可选）。</summary>
        public string GroupName { get; set; }

        /// <summary>
        /// 组内身份（string 码，如 Leader/Member；勿用 bool）。未填时建议按 Member 解释。
        /// </summary>
        public string GroupRole { get; set; }

        /// <summary>企业单位键（string，可空；展示/筛选；Leave 不读）。</summary>
        public string UnitId { get; set; }

        /// <summary>企业单位编码（string，可空）。</summary>
        public string UnitCode { get; set; }

        /// <summary>企业单位名称（string，可空）。</summary>
        public string UnitName { get; set; }

        /// <summary>票权；默认 1。委托代批/加权会签用。</summary>
        public decimal Weight { get; set; } = 1m;

        /// <summary>
        /// 所代理根办理人 SignId；空=自己是根席。委托代批 Filter 写入。
        /// </summary>
        public string ProxySignId { get; set; }

        /// <summary>
        /// 办理角色戳（见 <see cref="AssigneeRoleEnum"/>）：0 主办 · 1 协办 · 2 知会；缺省按主办。
        /// 平行解析出口写入；建 Task 时透传 <c>tk_assignee_role</c>。
        /// </summary>
        public int? AssigneeRole { get; set; }
    }

    /// <summary>
    /// Performer List
    /// 执行者列表类
    /// </summary>
    public class PerformerList : List<Performer>
    {
        public PerformerList()
        {
        }
    }
}
