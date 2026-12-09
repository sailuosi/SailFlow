using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.utils
{
    /// <summary>
    /// 常用定义类
    /// </summary>
    public class WfDefine
    {
        //流程部分
        //Process section
        /// <summary>
        /// WF_XPDL_ERROR。
        /// </summary>
        public const string WF_XPDL_ERROR = "XPDL DEFINITION ERROR";
        /// <summary>
        /// WF_PROCESS_START_ERROR。
        /// </summary>
        public const string WF_PROCESS_START_ERROR = "PROCESS STARTUP ERROR";
        /// <summary>
        /// WF_PROCESS_RUN_ERROR。
        /// </summary>
        public const string WF_PROCESS_RUN_ERROR = "PROCESS RUN ERROR";
        /// <summary>WorkflowExecutor.Run 执行失败。</summary>
        public const string WF_WORKFLOW_EXECUTOR_RUN_ERROR = "WORKFLOW EXECUTOR RUN ERROR";
        /// <summary>
        /// WF_PROCESS_WITHDRAW_ERROR。
        /// </summary>
        public const string WF_PROCESS_WITHDRAW_ERROR = "PROCESS WITHDRAW ERROR";
        /// <summary>
        /// WF_PROCESS_SENDBACK_ERROR。
        /// </summary>
        public const string WF_PROCESS_SENDBACK_ERROR = "PROCESS SENDBACK ERROR";
        /// <summary>
        /// WF_PROCESS_RESEND_ERROR。
        /// </summary>
        public const string WF_PROCESS_RESEND_ERROR = "PROCESS RESEND ERROR";
        /// <summary>
        /// WF_PROCESS_REVISE_ERROR。
        /// </summary>
        public const string WF_PROCESS_REVISE_ERROR = "PROCESS REVISE ERROR";
        /// <summary>
        /// WF_PROCESS_JUMP_ERROR。
        /// </summary>
        public const string WF_PROCESS_JUMP_ERROR = "PROCESS JUMP ERROR";
        /// <summary>
        /// WF_PROCESS_REVERSE_ERROR。
        /// </summary>
        public const string WF_PROCESS_REVERSE_ERROR = "PROCESS REVERSE ERROR";
        /// <summary>
        /// WF_PROCESS_SIGN_FORWARD_ERROR。
        /// </summary>
        public const string WF_PROCESS_SIGN_FORWARD_ERROR = "PROCESS SIGNFORWARD ERROR";
        /// <summary>
        /// WF_PROCESS_SIGN_TOGETHER_ERROR。
        /// </summary>
        public const string WF_PROCESS_SIGN_TOGETHER_ERROR = "PROCESS SIGNTOGETHER ERROR";
        /// <summary>
        /// WF_PROCESS_REJECT_ERROR。
        /// </summary>
        public const string WF_PROCESS_REJECT_ERROR = "PROCESS REJECT ERROR";
        /// <summary>
        /// WF_PROCESS_CLOSE_ERROR。
        /// </summary>
        public const string WF_PROCESS_CLOSE_ERROR = "PROCESS CLOSE ERROR";


        //普通常量定义
        //Definition of ordinary constants
        /// <summary>
        /// WF_XPDL_GATEWAY_BYPASS_GUID。
        /// </summary>
        public const string WF_XPDL_GATEWAY_BYPASS_GUID = "GATEWAY-BYPASS-GUID";
        /// <summary>
        /// WF_XPDL_JUMP_BYPASS_GUID。
        /// </summary>
        public const string WF_XPDL_JUMP_BYPASS_GUID = "JUMP-BYPASS-GUID";
        /// <summary>
        /// WF_XPDL_SEND_BACK_UNKNOWN_GUID。
        /// </summary>
        public const string WF_XPDL_SEND_BACK_UNKNOWN_GUID = "SEND-BACK-UNKNOWN_GUID";
        /// <summary>
        /// WF_XPDL_NEXT_ACTIVITY_PERFORMERS_ONLY。
        /// </summary>
        public const string WF_XPDL_NEXT_ACTIVITY_PERFORMERS_ONLY = "NEXT-ACTIVITY-PERFORMERS-ONLY";

        //公用变量定义
        //Definition of Common Variables
        /// <summary>
        /// WF_VARIABLE_DIRECT_NEXTSTEP。
        /// </summary>
        public const string WF_VARIABLE_DIRECT_NEXTSTEP = "WF_VARIABLE_DIRECT_NEXTSTEP";
        /// <summary>
        /// WF_VARIABLE_DIRECT_NEXTSTEP_VALUE。
        /// </summary>
        public const string WF_VARIABLE_DIRECT_NEXTSTEP_VALUE = "1";

        //外部事件注册标志
        //External event registration flag
        /// <summary>
        /// WF_PROCESS_REGISTER_EVENT。
        /// </summary>
        public const bool WF_PROCESS_REGISTER_EVENT = true;

        //系统内部用户
        //Internal users of the system
        /// <summary>
        /// SYSTEM_INTERNAL_USER_ID。
        /// </summary>
        public const string SYSTEM_INTERNAL_USER_ID = "SYSTEM_INTERNAL_USER_ID";
        /// <summary>
        /// SYSTEM_INTERNAL_USER_NAME。
        /// </summary>
        public const string SYSTEM_INTERNAL_USER_NAME = "SYSTEM_INTERNAL_USER_NAME";

        //系统定时作业用户
        //System timed job users
        /// <summary>
        /// SYSTEM_JOBTIMER_USER_ID。
        /// </summary>
        public const string SYSTEM_JOBTIMER_USER_ID = "SYSTEM_JOBTIMER_USER_ID";
        /// <summary>
        /// SYSTEM_JOBTIMER_USER_NAME。
        /// </summary>
        public const string SYSTEM_JOBTIMER_USER_NAME = "SYSTEM_JOBTIMER_USER_NAME";

        //系统自动作业名称
        //System automatic job name
        /// <summary>
        /// WF_JOB_QUEUE_TIMER。
        /// </summary>
        public const string WF_JOB_QUEUE_TIMER = "WF_JOB_QUEUE_TIMER";
        /// <summary>
        /// WF_JOB_QUEUE_CONDITIONAL。
        /// </summary>
        public const string WF_JOB_QUEUE_CONDITIONAL = "WF_JOB_QUEUE_CONDITIONAL";

    }
}
