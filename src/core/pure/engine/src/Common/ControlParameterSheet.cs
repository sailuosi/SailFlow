using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 动态变量控制列表清单
    /// </summary>
    public class ControlParameterSheet
    {
        /// <summary>
        /// 条件参数变量，用于ConditionalStart/ConditionalTask
        /// </summary>
        public IDictionary<string, string> ConditionalVariables { get; set; }

        /// <summary>
        /// 加签类型
        /// </summary>
        public string SignForwardType { get; set; }

        /// <summary>
        /// 加签通过率类型 count/percentage
        /// </summary>
        public string SignForwardCompareType { get; set; }

        /// <summary>
        /// 加签完成次序
        /// </summary>
        public float SignForwardCompleteOrder { get; set; }

        /// <summary>
        /// 退回后作为会签节点再次运行时的处理方式
        /// </summary>
        public byte RecreatedMultipleInstanceWhenResending { get; set; }

        /// <summary>
        /// 增强合并控制变量
        /// </summary>
        public int EOrJoinTokenPassCount { get; set; }

        /// <summary>
        /// 是否取消相邻节点
        /// </summary>
        public byte IsCancellingBrothersNode { get; set; }

        /// <summary>
        /// 驳回落点：Terminate / Previous / Starter / Specified（见 <see cref="RejectModeCodes"/>）。
        /// 缺省按 Previous。Leave NotPassed 时引擎以节点设计（Activity.RejectMode）覆盖；
        /// 显式 Reject 命令仍可由 Host 从 NodePolicy 注入本字段。
        /// </summary>
        public string RejectMode { get; set; }

        /// <summary>
        /// 仅 <see cref="RejectModeCodes.Specified"/>：回跳目标活动定义 Id。
        /// </summary>
        public string RejectReturnActivityId { get; set; }
    }
}
