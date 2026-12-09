using System;
using System.Collections.Generic;
using sailflow.xml;


namespace sailflow.xml
{
    /// <summary>
    /// 单一下一步节点(不包含子节点）
    /// </summary>
    public class NextActivityItem : NextActivityComponent
    {
        #region Constructor
        /// <summary>
        /// 初始化 NextActivityItem 的新实例。
        /// </summary>
        public NextActivityItem(string name, 
            Transition transition,
            Activity activity)
        {
            base.Name = name;
            base.Transition = transition;
            base.Activity = activity;
        }
        #endregion

        /// <summary>
        /// 获取枚举器
        /// </summary>
        /// <returns></returns>
        public override IEnumerator<NextActivityComponent> GetEnumerator()
        {
            return null;
        }
    }
}
