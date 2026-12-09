using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// 协作
    /// </summary>
    public class Collaboration
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// 获取或设置 Code。
        /// </summary>
        public string Code { get; set; }
        /// <summary>
        /// 获取或设置 CollaborationId。
        /// </summary>
        public string CollaborationId { get; set; }
        /// <summary>
        /// 获取或设置 ParticipantList。
        /// </summary>
        public List<Participant> ParticipantList { get; set; }
    }
}
