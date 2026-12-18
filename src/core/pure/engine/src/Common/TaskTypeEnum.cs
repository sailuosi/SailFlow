using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// 任务预期执行者（<c>sf_task.tk_task_type</c>）。
    /// 文档名 Human/Timer/AI/RPA；与 SignKind 正交。见 theme/专题-办理任务对象属性含义界定。
    /// </summary>
    public enum TaskTypeEnum
    {
        /// <summary>人执行（文档名 Human）。</summary>
        Manual = 1,

        /// <summary>定时/引擎作业执行（文档名 Timer；历史拼写保留）。</summary>
        Automantic = 2,

        /// <summary>AI 执行。</summary>
        AI = 3,

        /// <summary>RPA 机器人执行。</summary>
        RPA = 4
    }
}
