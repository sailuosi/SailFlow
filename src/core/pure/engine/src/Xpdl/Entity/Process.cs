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

        /// <summary>BPMN 流程根 <c>sf:groupCode</c>（定义级分组；不下沉实例表）。</summary>
        public string GroupCode { get; set; }

        /// <summary>
        /// 流程根是否声明了 <c>sf:fissionEnabled</c>（含 false）。有值时宿主优先于 ExtraJson。
        /// </summary>
        public bool? FissionEnabled { get; set; }

        /// <summary>发起必须带明细；仅 <see cref="FissionEnabled"/> 为 true 时有意义。</summary>
        public bool FissionRequired { get; set; }

        public int? FissionMaxItems { get; set; }
        public int? FissionMaxLiveCohorts { get; set; }
        public int? FissionMaxGeneration { get; set; }

        /// <summary>WaitAll / PartialRelease / Threshold。</summary>
        public string FissionJoinPolicy { get; set; }

        public string FissionThreshold { get; set; }

        /// <summary>CatchUpThenReenter / Reenter / Reject。</summary>
        public string FissionLateItemArrival { get; set; }

        /// <summary>Wait / PartialRelease。</summary>
        public string FissionThresholdRemainder { get; set; }

        /// <summary>Auto / Never / RejectIfGone。</summary>
        public string FissionReturnFuse { get; set; }

        /// <summary>同岗自动熔合；缺省 true。</summary>
        public bool? FissionFuseSameActivity { get; set; }

        /// <summary>未点名明细：Hold / Approve。</summary>
        public string UnnamedDefault { get; set; }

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
