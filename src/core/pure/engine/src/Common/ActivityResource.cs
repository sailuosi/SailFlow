using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using sailflow.hub.Resource;


namespace sailflow.utils
{
    /// <summary>
    /// Resources related to activity
    /// 活动上的资源类
    /// </summary>
    public class ActivityResource
    {
        #region Properties, Constructors 属性、构造函数
        /// <summary>
        /// Current process execution user
        /// 当前流程执行用户
        /// </summary>
        public FlowCommandContext Context
        {
            get;
            set;
        }

        /// <summary>
        /// Next activity list with execution personnel information
        /// 带有执行人员信息的下一步节点列表（主办项集；供 SignIds / Leave）
        /// </summary>
        public IDictionary<string, PerformerList> NextActivityPerformers
        {
            get;
            set;
        }

        /// <summary>
        /// 下一跳全角色办理人（含协办/知会戳）；建待办优先用此袋，缺省回落 <see cref="NextActivityPerformers"/>。
        /// </summary>
        public IDictionary<string, PerformerList> NextActivityAllRolePerformers { get; set; }

        /// <summary>
        /// Pick 入参：activityId → role → PerformerList。
        /// </summary>
        public IDictionary<string, IDictionary<int, PerformerList>> NextActivityRolePerformers { get; set; }

        /// <summary>
        /// Key value pair
        /// 条件Key-Value对
        /// </summary>
        public IDictionary<string, string> ConditionKeyValuePair
        {
            get;
            set;
        }

        /// <summary>
        /// 遗留：自动审批锚点已入队、无真人待办时 CreateNewTask 跳过插任务。
        /// 新产品路径改为「建待办 + Hook 入队」，不再置 true。
        /// </summary>
        public bool AutoApprovePending { get; set; }

        /// <summary>
        /// 是否允许同人策略（assignStartUserHandlerType 跳过/换人）。
        /// 退回/撤回/驳回等 Backward 建任务时应为 false，避免落点被改写。
        /// </summary>
        public bool AllowSameAsStarterPolicy { get; set; } = true;

        /// <summary>
        /// Construct function
        /// 构造函数
        /// </summary>
        /// <param name="context"></param>
        /// <param name="nextActivityPerformers"></param>
        /// <param name="conditionKeyValuePair"></param>
        public ActivityResource(FlowCommandContext context,
            IDictionary<string, PerformerList> nextActivityPerformers,
            IDictionary<string, string> conditionKeyValuePair = null)
        {
            Context = context;
            NextActivityPerformers = nextActivityPerformers;
            ConditionKeyValuePair = conditionKeyValuePair;
        }

        /// <summary>
        /// Obtain the list of performers handling the previous step
        /// 获取上一步骤的办理人员列表
        /// </summary>
        internal PerformerList GetPreviousPerformerList(IList<KeyValuePairWrapper> previousActivityPerformers,
            string activityId)
        {
            PerformerList performerList = null;
            foreach (var kvp in previousActivityPerformers)
            {
                if (kvp.ActivityId == activityId)
                {
                    performerList = kvp.PerformerList;
                    break;
                }
            }
            return performerList;
        }
        #endregion

        #region Create a list of next activity performers 创建下一步活动执行者列表
        /// <summary>、
        /// Create a list of next activity performers
        /// 创建下一步活动执行者列表
        /// </summary>
        internal static IDictionary<string, PerformerList> CreateNextActivityPerformers(string activityId,
            string userId,
            string userName)
        {
            var nextActivityPerformers = new Dictionary<string, PerformerList>();
            var performerList = PerformerBuilder.CreatePerformerList(userId, userName);
            nextActivityPerformers.Add(activityId, performerList);

            return nextActivityPerformers;
        }

        /// <summary>
        /// Create a list of next activity performers
        /// 创建下一步活动执行者列表
        /// </summary>
        internal static IDictionary<string, PerformerList> CreateNextActivityPerformers(IList<NodeView> nextActivityTree,
            string userId,
            string userName)
        {
            var nextActivityPerformers = new Dictionary<string, PerformerList>();
            var performList = PerformerBuilder.CreatePerformerList(userId, userName);
            foreach (var node in nextActivityTree)
            {
                nextActivityPerformers.Add(node.ActivityId, performList);
            }
            return nextActivityPerformers;
        }

        /// <summary>
        /// Create a list of next activity performers
        /// 创建下一步活动执行者列表
        /// </summary>
        internal static IDictionary<string, PerformerList> CreateNextActivityPerformers(string activityId,
            IList<Role> roleList)
        {
            var performerList = PerformerBuilder.CreatePerformerList(roleList);
            var nextActivityPerformers = new Dictionary<string, PerformerList>();

            nextActivityPerformers.Add(activityId, performerList);

            return nextActivityPerformers;
        }

        /// <summary>
        /// Create a list of next activity performers
        /// 创建下一步活动执行者列表
        /// </summary>
        internal static void CreateNextActivityPerformers(IDictionary<string, PerformerList> nextActivityPerformers,
            string activityId,
            IList<Role> roleList)
        {
            var performerList = PerformerBuilder.CreatePerformerList(roleList);
            nextActivityPerformers.Add(activityId, performerList);
        }

        /// <summary>
        /// Create a list of next activity performers
        /// 创建下一步活动执行者列表
        /// </summary>
        internal static IDictionary<string, PerformerList> CreateNextActivityPerformers(string activityId, 
            PerformerList performerList)
        {
            var nextActivityPerformers = new Dictionary<string, PerformerList>();
            nextActivityPerformers.Add(activityId, performerList);

            return nextActivityPerformers;
        }
        #endregion
    }
}
