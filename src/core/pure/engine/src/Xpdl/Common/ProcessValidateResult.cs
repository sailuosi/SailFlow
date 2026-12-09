using System;
using System.Collections.Generic;
using System.Text;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 流程校验结果
    /// </summary>
    public class ProcessValidateResult
    {
        /// <summary>
        /// 获取或设置 ProcessValidatedResultType。
        /// </summary>
        public ProcessValidateResultTypeEnum ProcessValidatedResultType { get; set; }

        /// <summary>R6：失败明细（如缺 Resolve/Leave 的活动 Id/名称）。</summary>
        public IList<string> Issues { get; set; }

        /// <summary>可读摘要（与 Issues 同源）。</summary>
        public string Message { get; set; }

        /// <summary>结构化消息（下一跳演算 / Issue / Summary）。</summary>
        public IList<ProcessValidateMessage> Messages { get; set; }

        /// <summary>
        /// 初始化 ProcessValidateResult 的新实例。
        /// </summary>
        public ProcessValidateResult()
        {
            ProcessValidatedResultType = ProcessValidateResultTypeEnum.None;
            Issues = new List<string>();
            Message = string.Empty;
            Messages = new List<ProcessValidateMessage>();
        }
    }
}
