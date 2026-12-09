using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 转移连线
    /// </summary>
    public class Transition
    {
        /// <summary>
        /// 获取或设置 TransitionId。
        /// </summary>
        public String TransitionId
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 Description。
        /// </summary>
        public String Description
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 FromActivityId。
        /// </summary>
        public String FromActivityId
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 ToActivityId。
        /// </summary>
        public String ToActivityId
        {
            get;
            set;
        }

        /// <summary>
        /// 方向类型
        /// </summary>
        public TransitionDirectionTypeEnum DirectionType
        {
            get;
            set;
        }

        /// <summary>
        /// 接收者类型
        /// </summary>
        public Receiver Receiver
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 Condition。
        /// </summary>
        public ConditionDetail Condition
        {
            get;
            set;
        }

        /// <summary>
        /// 群体行为类型
        /// </summary>
        public GroupBehaviour GroupBehaviours
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 FromActivity。
        /// </summary>
        public Activity FromActivity
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 ToActivity。
        /// </summary>
        public Activity ToActivity
        {
            get;
            set;
        }
    }

    /// <summary>转移（连线）列表容器。</summary>
    public class TransitonList : List<Transition>
    {

    }
}
