using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.utils;
using sailflow.data;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 节点基类
    /// </summary>
    public abstract class NodeBase
    {
        #region Property and Constructor
        internal Activity Activity
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 ActivityInstance。
        /// </summary>
        public ActivityInstanceEntity ActivityInstance
        {
            get;
            set;
        }
        
        /// <summary>
        /// 初始化 NodeBase 的新实例。
        /// </summary>
        public NodeBase(Activity currentActivity)
        {
            Activity = currentActivity;
        }
        #endregion
    }
}
