using System.Collections.Generic;
using System.Linq;
using sailflow.data;
using sailflow.hosting;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// BPMN XML 解析后，从 <c>sf_variable</c> 注入活动变量定义。
    /// 节点变量元数据不再从 XML 的 <c>sf:variables</c> 读取。
    /// </summary>
    public static class ProcessVariableDefinitionMerger
    {
        /// <summary>
        /// ApplyFromDatabase。
        /// </summary>
        public static void ApplyFromDatabase(SailClient client, Process process, string processId, string version)
        {
            if (process == null || string.IsNullOrEmpty(processId))
                return;

            if (string.IsNullOrEmpty(version))
                version = "1";

            ApplyToActivities(client, process.ActivityList, processId, version);
        }

        private static void ApplyToActivities(SailClient client, IList<Activity> activities, string processId, string version)
        {
            if (activities == null)
                return;

            var vm = client.ManagerFactory.Variables;

            foreach (var activity in activities)
            {
                var rows = vm.GetList(processId, version, activity.ActivityId);
                if (rows != null && rows.Count > 0)
                {
                    activity.VariableList = rows
                        .Select(VariableDefinitionMapper.ToVariableDetail)
                        .Where(v => v != null)
                        .ToList();
                }

                if (activity.Node is SubProcessNode spn && spn.SubProcessNested != null)
                {
                    var subProcessId = !string.IsNullOrEmpty(spn.SubProcessNested.ProcessId)
                        ? spn.SubProcessNested.ProcessId
                        : processId;

                    ApplyFromDatabase(client, spn.SubProcessNested, subProcessId, version);
                }
            }
        }
    }
}
