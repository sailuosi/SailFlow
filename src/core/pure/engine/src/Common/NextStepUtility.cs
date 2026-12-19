using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.hosting;

namespace sailflow.utils
{
    /// <summary>
    /// 下一步工具类
    /// </summary>
    public class NextStepUtility
    {
        /// <summary>
        /// 根据文本内容反序列化下一步人员列表
        /// </summary>
        public static IDictionary<string, PerformerList> DeserializeNextStepPerformers(
            string jsonNextStep,
            IJsonSerializer json)
        {
            IDictionary<string, PerformerList> nextSteps = null;
            if (!string.IsNullOrEmpty(jsonNextStep))
            {
                if (json == null)
                    throw new InvalidOperationException(
                        "IJsonSerializer is not configured. Call UseBizJson / UseJsonSerializer.");
                nextSteps = json.Deserialize<IDictionary<string, PerformerList>>(jsonNextStep);
            }
            return nextSteps;
        }

        /// <summary>
        /// 序列化步骤人员列表
        /// </summary>
        public static string SerializeNextStepPerformers(
            IDictionary<string, PerformerList> nextSteps,
            IJsonSerializer json)
        {
            var jsonNextSteps = string.Empty;
            if (nextSteps != null
                && nextSteps.Count > 0
                && nextSteps.First().Value != null
                && nextSteps.First().Value.Count > 0)
            {
                if (json == null)
                    throw new InvalidOperationException(
                        "IJsonSerializer is not configured. Call UseBizJson / UseJsonSerializer.");
                jsonNextSteps = json.Serialize(nextSteps);
            }
            return jsonNextSteps;
        }

        /// <summary>
        /// 生成下一步人员列表
        /// </summary>
        public static IDictionary<string, PerformerList> CreateNextStepPerformerList(string activityId,
            string userId,
            string userName)
        {
            var performerList = PerformerBuilder.CreatePerformerList(userId, userName);
            var nextStep = new Dictionary<string, PerformerList>();
            nextStep.Add(activityId, performerList);
            return nextStep;
        }
    }
}
