using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Text.Json;
using sailflow.utils;
using sailflow.xml;
using System.Xml;
using sailflow.data;

namespace sailflow.xml
{
    /// <summary>
    /// Process Validator
    /// </summary>
    internal class ProcessValidator
    {
        /// <summary>
        /// Validate
        /// </summary>
        internal static ProcessValidateResult Validate(ProcessEntity entity)
        {
            var result = new ProcessValidateResult();
            var xmlContent = entity.XmlContent;
            var xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(xmlContent);

            var root = xmlDoc.DocumentElement;
            var startEvent = XMLHelper.GetXmlNodeByXpath(xmlDoc, XPDLDefinition.BPMN_StrXmlPath_StartEvent,
                XPDLHelper.GetSailflowXmlNamespaceManager(xmlDoc));
            var endEvent = XMLHelper.GetXmlNodeByXpath(xmlDoc, XPDLDefinition.BPMN_StrXmlPath_EndEvent,
                XPDLHelper.GetSailflowXmlNamespaceManager(xmlDoc));

            //检验开始节点和结束节点
            //Check the start and end nodes
            if (startEvent == null)
            {
                result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.WithoutStartEvent;
                return result;
            }
            else if (endEvent == null)
            {
                result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.WithoutEndEvent;
                return result;
            }

            //检验开始到结束的关键路径是否存在
            //Check if there is a critical path from start to finish
            var process = ProcessModelHelper.ConvertToXPDLProcess(xmlDoc);
            if (process == null)
            {
                result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.WithoutStartEndPath;
                result.Message = "BPMN process node missing or unreadable.";
                return result;
            }

            var dangling = FindDanglingTransitionTargets(process);
            if (dangling.Count > 0)
            {
                result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.WithoutStartEndPath;
                result.Issues = dangling;
                result.Message = string.Join("; ", dangling);
                return result;
            }

            var startActivityId = XMLHelper.GetXmlAttribute(startEvent, "id");
            var activityList = process.ActivityList?.ToList() ?? new List<Activity>();
            var transitionList = process.TransitionList?.ToList() ?? new List<Transition>();
            activityList = activityList.Where(a => a != null && a.ActivityId != startActivityId).ToList();

            var isExistedStartEndPath = TranverseTransitonList(process, activityList, transitionList, startActivityId);
            if (isExistedStartEndPath == false)
            {
                result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.WithoutStartEndPath;
                return result;
            }

            // R6：用户任务发布前 Resolve + Leave Type 均不得为空
            var assigneeIssues = ValidateUserTaskAssigneeConfig(process.ActivityList);
            if (assigneeIssues.Count > 0)
            {
                result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.AssigneeConfigIncomplete;
                result.Issues = assigneeIssues;
                result.Message = string.Join("; ", assigneeIssues);
                return result;
            }

            result.ProcessValidatedResultType = ProcessValidateResultTypeEnum.Successed;
            return result;
        }

        /// <summary>
        /// R6 + 对象解析器：人工任务须具备合法 selectModel + LeaveJudge Type；
        /// Fixed 还须 Scope Type；Pick/Preselect 允许空 type（AnyMan）。不做历史 Type→Mode 推断。
        /// </summary>
        internal static IList<string> ValidateUserTaskAssigneeConfig(IList<Activity> activities)
        {
            var issues = new List<string>();
            if (activities == null)
                return issues;

            foreach (var a in activities)
            {
                if (a == null || a.ActivityType != ActivityTypeEnum.TaskNode)
                    continue;

                var label = string.IsNullOrWhiteSpace(a.ActivityName)
                    ? a.ActivityId
                    : a.ActivityName + "(" + a.ActivityId + ")";

                var specs = a.AssigneeResolveSpecs;
                if (specs == null || specs.Count == 0)
                {
                    // 兼容未填 Specs：回落旧三字段视为 Host
                    ValidateOneAssigneeSpec(
                        label,
                        "assigneeResolve",
                        a.AssigneeSelectModel,
                        a.AssigneeResolveType,
                        a.AssigneeResolveParams,
                        issues);
                }
                else
                {
                    var hostCount = 0;
                    var assistCount = 0;
                    var informCount = 0;
                    foreach (var spec in specs)
                    {
                        if (spec == null)
                            continue;
                        var role = spec.Role;
                        string tag;
                        if (role == (int)AssigneeRoleEnum.Assist)
                        {
                            assistCount++;
                            tag = "assist";
                        }
                        else if (role == (int)AssigneeRoleEnum.Inform)
                        {
                            informCount++;
                            tag = "inform";
                        }
                        else
                        {
                            hostCount++;
                            tag = "assigneeResolve";
                        }

                        ValidateOneAssigneeSpec(
                            label, tag, spec.SelectModel, spec.Type, spec.Params, issues);
                    }

                    if (hostCount == 0)
                        issues.Add("UserTask '" + label + "' missing host assigneeResolve");
                    if (assistCount > 1)
                        issues.Add("UserTask '" + label + "' duplicate sf:assist under assigneeResolve");
                    if (informCount > 1)
                        issues.Add("UserTask '" + label + "' duplicate sf:inform under assigneeResolve");
                }

                if (string.IsNullOrWhiteSpace(a.LeaveJudgeType))
                    issues.Add("UserTask '" + label + "' missing LeaveJudge Type");

                var roleLeaveErr = RoleLeavePolicy.TryValidate(
                    a.RoleLeaveAssist, a.RoleLeaveInform);
                if (!string.IsNullOrEmpty(roleLeaveErr))
                    issues.Add("UserTask '" + label + "' " + roleLeaveErr);

                var leave = a.LeaveJudgeType ?? "";
                var isCountersignLeave =
                    string.Equals(leave, "Collaborate", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(leave, "GroupCollaborate", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(leave, "Captain", StringComparison.OrdinalIgnoreCase);
                var merge = a.MultiSignDetail?.MergeType;
                var together = a.MultiSignDetail?.ComplexType == ComplexTypeEnum.SignTogether;
                if (isCountersignLeave && merge == MergeTypeEnum.Sequence && !together)
                {
                    issues.Add(
                        "UserTask '" + label
                        + "' Leave=" + leave
                        + " mergeType=Sequence requires MultiSignDetail SignTogether");
                }
            }

            return issues;
        }

        static void ValidateOneAssigneeSpec(
            string label,
            string tag,
            string selectModel,
            string resolveType,
            string paramsJson,
            IList<string> issues)
        {
            var mode = NormalizeSelectModel(selectModel);
            if (mode == null)
            {
                issues.Add(
                    "UserTask '" + label
                    + "' missing or invalid " + tag + " selectModel (Fixed|Pick|Preselect)");
            }
            else if (string.Equals(mode, "Fixed", StringComparison.OrdinalIgnoreCase)
                     && string.IsNullOrWhiteSpace(resolveType))
            {
                issues.Add(
                    "UserTask '" + label
                    + "' " + tag + " selectModel=Fixed requires type (Scope)");
            }

            if (string.Equals(resolveType, "OrgRelative", StringComparison.OrdinalIgnoreCase))
                ValidateOrgRelativeParams(label + "/" + tag, paramsJson, issues);
        }

        /// <summary>
        /// OrgRelative 发布校验（字符串级，不引用 biz）：合法 rule、禁笼统码、Form 须 sourceField、*Job 须 jobId。
        /// </summary>
        static void ValidateOrgRelativeParams(string label, string? paramsJson, IList<string> issues)
        {
            string? rule = null;
            string? source = null;
            string? sourceField = null;
            string? jobId = null;
            string? jobCode = null;

            if (!string.IsNullOrWhiteSpace(paramsJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(paramsJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        rule = GetJsonString(doc.RootElement, "rule");
                        source = GetJsonString(doc.RootElement, "source");
                        sourceField = GetJsonString(doc.RootElement, "sourceField");
                        jobId = GetJsonString(doc.RootElement, "jobId");
                        jobCode = GetJsonString(doc.RootElement, "jobCode");
                    }
                }
                catch (JsonException)
                {
                    issues.Add("UserTask '" + label + "' OrgRelative params JSON invalid");
                    return;
                }
            }

            if (string.IsNullOrWhiteSpace(rule))
            {
                issues.Add("UserTask '" + label + "' OrgRelative missing params.rule");
                return;
            }

            var ruleTrim = rule.Trim();
            if (IsOrgRelativeDeprecated(ruleTrim))
            {
                issues.Add(
                    "UserTask '" + label
                    + "' OrgRelative deprecated rule '" + ruleTrim
                    + "' (use UnitLeader/DeptLeader; OrgLeader/PrimaryOrg rejected)");
                return;
            }

            if (!IsOrgRelativeKnownRule(ruleTrim))
            {
                issues.Add(
                    "UserTask '" + label + "' OrgRelative unknown rule '" + ruleTrim + "'");
                return;
            }

            if (string.Equals(source, "Form", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(sourceField))
            {
                issues.Add(
                    "UserTask '" + label
                    + "' OrgRelative source=Form requires sourceField");
            }

            if (IsOrgRelativeJobRule(ruleTrim)
                && string.IsNullOrWhiteSpace(jobId)
                && string.IsNullOrWhiteSpace(jobCode))
            {
                issues.Add(
                    "UserTask '" + label
                    + "' OrgRelative rule=" + ruleTrim + " requires jobId/jobCode");
            }
        }

        static string? GetJsonString(JsonElement obj, string name)
        {
            foreach (var p in obj.EnumerateObject())
            {
                if (!string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                    continue;
                return p.Value.ValueKind == JsonValueKind.String
                    ? p.Value.GetString()
                    : p.Value.ToString();
            }
            return null;
        }

        static readonly HashSet<string> OrgRelativeKnownRules = new(StringComparer.OrdinalIgnoreCase)
        {
            "Self",
            "UnitLeader", "UnitChargeLeader", "ParentUnitLeader", "ParentUnitChargeLeader",
            "ChildUnitLeaders", "UnitJob", "ParentUnitJob",
            "DeptLeader", "DeptChargeLeader", "ParentDeptLeader", "ParentDeptChargeLeader",
            "ChildDeptLeaders", "DeptJob", "ParentDeptJob",
            "PositionPeers", "SuperiorPosition"
        };

        static readonly HashSet<string> OrgRelativeDeprecatedRules = new(StringComparer.OrdinalIgnoreCase)
        {
            "OrgLeader", "PrimaryOrg"
        };

        static readonly HashSet<string> OrgRelativeJobRules = new(StringComparer.OrdinalIgnoreCase)
        {
            "UnitJob", "ParentUnitJob", "DeptJob", "ParentDeptJob"
        };

        static bool IsOrgRelativeKnownRule(string rule) => OrgRelativeKnownRules.Contains(rule);
        static bool IsOrgRelativeDeprecated(string rule) => OrgRelativeDeprecatedRules.Contains(rule);
        static bool IsOrgRelativeJobRule(string rule) => OrgRelativeJobRules.Contains(rule);

        /// <summary>与 assignee.AssigneeSelectModelCodes 对齐（engine 不引用 assignee 包）。</summary>
        static string? NormalizeSelectModel(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;
            var t = raw.Trim();
            if (string.Equals(t, "Fixed", StringComparison.OrdinalIgnoreCase))
                return "Fixed";
            if (string.Equals(t, "Pick", StringComparison.OrdinalIgnoreCase))
                return "Pick";
            if (string.Equals(t, "Preselect", StringComparison.OrdinalIgnoreCase))
                return "Preselect";
            return null;
        }

        /// <summary>
        /// 连线 targetRef 指向未在 process 中声明的活动（仅有 BPMNDI 形状、无 bpmn:task 等）。
        /// </summary>
        internal static IList<string> FindDanglingTransitionTargets(Process process)
        {
            var issues = new List<string>();
            if (process?.TransitionList == null)
                return issues;

            var known = new HashSet<string>(
                (process.ActivityList ?? Array.Empty<Activity>())
                    .Where(a => a != null && !string.IsNullOrWhiteSpace(a.ActivityId))
                    .Select(a => a.ActivityId),
                StringComparer.Ordinal);

            foreach (var t in process.TransitionList)
            {
                if (t == null || string.IsNullOrWhiteSpace(t.ToActivityId))
                    continue;
                if (known.Contains(t.ToActivityId))
                    continue;
                issues.Add(
                    "Transition '" + (t.TransitionId ?? "?")
                    + "' targetRef='" + t.ToActivityId
                    + "' has no matching activity element in process.");
            }
            return issues;
        }

        /// <summary>
        /// Iterative verification method
        /// 迭代验证方法
        /// </summary>
        internal static Boolean TranverseTransitonList(Process process,
            IList<Activity> activityList,
            IList<Transition> transitionList,
            string activityId)
        {
            if (process == null || transitionList == null || string.IsNullOrEmpty(activityId))
                return false;

            var list = transitionList.Where(t => t != null && t.FromActivityId == activityId).ToList();
            foreach (var t in list)
            {
                var toActivityId = t.ToActivityId;
                var activity = ProcessModelHelper.GetActivity(process, toActivityId);
                // 断链 / 仅 DI 无元素：跳过该边，避免 NRE
                if (activity == null)
                    continue;
                if (activity.ActivityType == ActivityTypeEnum.EndNode)
                {
                    return true;
                }
                activityList = (activityList ?? Array.Empty<Activity>())
                    .Where(a => a != null && a.ActivityId != toActivityId)
                    .ToList();
                var isStartEndExisted = TranverseTransitonList(process, activityList, transitionList, toActivityId);
                if (isStartEndExisted == true)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
