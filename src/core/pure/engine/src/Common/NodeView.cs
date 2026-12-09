
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.hub.Resource;

namespace sailflow.utils
{
    /// <summary>
    /// 工作流流转节点的视图对象
    /// </summary>
    public class NodeView
    {
        /// <summary>
        /// 活动节点Id
        /// </summary>
        public String ActivityId { get; set; }

        /// <summary>
        /// 活动节点名称
        /// </summary>
        public String ActivityName { get; set; }

        /// <summary>
        /// 活动类型
        /// </summary>
        public ActivityTypeEnum ActivityType { get; set; }

        /// <summary>
        /// 活动节点编码
        /// </summary>
        public String ActivityCode { get; set; }

        /// <summary>
        /// 页面地址
        /// </summary>
        public String ActivityUrl { get; set; }

        /// <summary>
        /// 活动关联的自定义属性
        /// JSON数据格式
        /// </summary>
        public string MyProperties { get; set; }

        /// <summary>
        /// 角色列表
        /// </summary>
        public IList<Role> Roles { get; set; }

        /// <summary>
        /// 用户列表
        /// </summary>
        public IList<User> Users { get; set; }

        /// <summary>
        /// 参与者列表
        /// </summary>
        public IList<Partaker> Partakers { get; set; }

        /// <summary>
        /// 是否跳过
        /// </summary>
        public Boolean IsSkipTo { get; set; }

        /// <summary>
        /// 接收者类型
        /// </summary>
        public ReceiverTypeEnum ReceiverType { get; set; }

        /// <summary>NextStep Filter：前端可选隐藏/禁用。</summary>
        public bool Disabled { get; set; }

        /// <summary>NextStep Filter / AndSplit：必达支。</summary>
        public bool Required { get; set; }

        /// <summary>NextStep Filter 处置原因码。</summary>
        public string ReasonCode { get; set; }
    }
}
