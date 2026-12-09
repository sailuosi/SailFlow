using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
   /// <summary>
   /// 加签活动信息
   /// </summary>
    public class SignForwardStepInfo
    {
        /// <summary>
        /// 加签活动角色用户树
        /// </summary>
        public IList<NodeView> SignForwardRoleUserTree { get; set; }
    }
}
