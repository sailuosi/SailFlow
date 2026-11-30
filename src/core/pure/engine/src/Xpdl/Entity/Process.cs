using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// Process
    /// </summary>
    public class Process
    {
        public string Id { get; set; }
        public string ProcessId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string XmlContent { get; set; }

        private IList<Activity> activityList = new List<Activity>();
        public IList<Activity> ActivityList { 
            get
            {
                return activityList;
            }
        }
        private IList<Transition> transitionList = new List<Transition>();
        public IList<Transition> TransitionList { 
            get 
            {
                return transitionList;
            } 
        }

        private IList<FormOuter> formList = new List<FormOuter>();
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
