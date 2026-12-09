using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 流程
    /// </summary>
    public class Process
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// 获取或设置 ProcessId。
        /// </summary>
        public string ProcessId { get; set; }
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// 获取或设置 Code。
        /// </summary>
        public string Code { get; set; }
        /// <summary>
        /// 获取或设置 XmlContent。
        /// </summary>
        public string XmlContent { get; set; }

        private IList<Activity> activityList = new List<Activity>();
        /// <summary>
        /// 获取或设置 ActivityList。
        /// </summary>
        public IList<Activity> ActivityList { 
            get
            {
                return activityList;
            }
        }
        private IList<Transition> transitionList = new List<Transition>();
        /// <summary>
        /// 获取或设置 TransitionList。
        /// </summary>
        public IList<Transition> TransitionList { 
            get 
            {
                return transitionList;
            } 
        }

        private IList<FormOuter> formList = new List<FormOuter>();
        /// <summary>
        /// 获取或设置 FormList。
        /// </summary>
        public IList<FormOuter> FormList
        {
            get
            {
                return formList;
            }
        }

        /// <summary>
        /// BPMN <c>sf:opinionWall</c>（流程级批示区；无效开启时节点 GroupKey 不生效）。
        /// </summary>
        public OpinionWallDefinition OpinionWall { get; set; }
    }
}
