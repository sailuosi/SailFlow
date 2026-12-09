using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 中间类型节点
    /// </summary>
    public class NextActivityIntermediate : NextActivityComponent
    {
        #region Property and Constructor
        private IList<NextActivityComponent> childActivityList = new List<NextActivityComponent>();
        /// <summary>
        /// 初始化 NextActivityIntermediate 的新实例。
        /// </summary>
        public NextActivityIntermediate(string name,
            Transition transition,
            Activity activity)
        {
            base.Name = name;
            base.Transition = transition;
            base.Activity = activity;
        }
        #endregion

        /// <summary>
        /// 添加子节点
        /// </summary>
        /// <param name="nextActivity"></param>
        public override void Add(NextActivityComponent nextActivity)
        {
            childActivityList.Add(nextActivity);
            if (hasChildren == false)
                hasChildren = true;
        }

        /// <summary>
        /// 移除子节点
        /// </summary>
        /// <param name="nextActivity"></param>
        /// <returns></returns>
        public override bool Remove(NextActivityComponent nextActivity)
        {
            bool isRemoved = childActivityList.Remove(nextActivity);
            if (childActivityList.Count == 0)
                hasChildren = false;
            return isRemoved;
        }

        /// <summary>
        /// 获取枚举器
        /// </summary>
        /// <returns></returns>
        public override IEnumerator<NextActivityComponent> GetEnumerator()
        {
            foreach (NextActivityComponent c in childActivityList)
            {
                yield return c;
            }
        }

        /// <summary>
        /// 下一步活动列表
        /// </summary>
        public List<NextActivityComponent> ChildActivityList
        {
            get
            {
                return childActivityList.ToList();
            }
        }
    }
}
