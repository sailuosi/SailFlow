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
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name
        {
            get;
            set;
        }
        /// <summary>
        /// 获取或设置 Description。
        /// </summary>
        public string Description
        {
            get;
            set;
        }
        /// <summary>
        /// 获取或设置 Transition。
        /// </summary>
        public Transition Transition
        {
            get;
            set;
        }
        /// <summary>
        /// 获取或设置 Activity。
        /// </summary>
        public Activity Activity
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置 hasChildren。
        /// </summary>
        protected bool hasChildren = false;
        /// <summary>
        /// 获取或设置 HasChildren。
        /// </summary>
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
