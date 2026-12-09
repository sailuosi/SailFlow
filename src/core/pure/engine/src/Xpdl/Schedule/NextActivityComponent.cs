using System;
using System.Collections.Generic;
using sailflow.hub.Localize;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 下一步活动组件
    /// </summary>
    public abstract class NextActivityComponent
    {
        #region Property
        public string Name
        {
            get;
            set;
        }
        public string Description
        {
            get;
            set;
        }
        public Transition Transition
        {
            get;
            set;
        }
        public Activity Activity
        {
            get;
            set;
        }

        protected bool hasChildren = false;
        public bool HasChildren
        {
            get
            {
                return hasChildren;
            }
        }
        #endregion
        
        /// <summary>
        /// 获取枚举器
        /// </summary>
        /// <returns></returns>
        public abstract IEnumerator<NextActivityComponent> GetEnumerator();
        
        /// <summary>
        /// 添加子节点
        /// </summary>
        /// <param name="nextActivity"></param>
        public virtual void Add(NextActivityComponent nextActivity)
        {
            throw new InvalidOperationException(LocalizeMessagesLocator.Current.GetEngineMessage("nextactivitycomponent.Add.error"));
        }

        /// <summary>
        /// 删除子节点
        /// </summary>
        /// <param name="nextActivity"></param>
        /// <returns></returns>
        public virtual bool Remove(NextActivityComponent nextActivity)
        {
            throw new InvalidOperationException(LocalizeMessagesLocator.Current.GetEngineMessage("nextactivitycomponent.Remove.error"));
        }
    }
}
