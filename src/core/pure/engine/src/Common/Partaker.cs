using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 参与者实体
    /// </summary>
    public class Partaker
    {
        /// <summary>
        /// 标识
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 参与者名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 参与者代码
        /// </summary>
        public string OuterCode { get; set; }

        /// <summary>
        /// 参与者Id
        /// </summary>
        public string OuterId { get; set; }

        /// <summary>
        /// 参与者类型
        /// </summary>
        public string OuterType { get; set; }
    }
}
