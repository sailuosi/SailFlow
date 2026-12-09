using System;
using System.Collections.Generic;
using System.Text;
using sailflow.utils;
using sailflow.data;
using sailflow.xml;

namespace sailflow.signal
{
    /// <summary>
    /// 信号运行者对象视图
    /// </summary>
    public class SignalRunnerView
    {
        /// <summary>
        /// 获取或设置 ProcessEntity。
        /// </summary>
        public ProcessEntity ProcessEntity { get; set; }
        /// <summary>
        /// 获取或设置 ActivityEntity。
        /// </summary>
        public Activity ActivityEntity { get; set; }
        /// <summary>
        /// 获取或设置 CommandContext。
        /// </summary>
        public FlowCommandContext CommandContext { get; set; }
    }
}
