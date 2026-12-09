using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 下一步办理用户指定类型
    /// 内部使用的执行用户操作类型
    /// </summary>
    public enum NextPerformerIntTypeEnum
    {
        /// <summary>
        /// 明确指定步骤和角色列表
        /// </summary>
        Specific = 0,

        /// <summary>
        /// 读取节点定义来源
        /// 包括系统定义的角色及用户列表
        /// </summary>
        Definition = 1,

        /// <summary>
        /// 无人值守
        /// </summary>
        Unattented = 2,

        /// <summary>
        /// 模拟使用单一用户进行的测试
        /// </summary>
        Single = 3,

        /// <summary>
        /// 已经流转过的上一步，用于退回
        /// </summary>
        Traced = 5
    }
}
