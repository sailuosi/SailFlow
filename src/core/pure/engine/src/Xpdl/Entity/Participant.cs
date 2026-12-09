using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// 参与者
    /// </summary>
    public class Participant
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
        /// 获取或设置 ParticipantId。
        /// </summary>
        public string ParticipantId { get; set; }
        /// <summary>
        /// 获取或设置 ProcessRef。
        /// </summary>
        public string ProcessRef { get; set; }
        /// <summary>
        /// 获取或设置 Process。
        /// </summary>
        public Process Process { get; set; }
    }
}
