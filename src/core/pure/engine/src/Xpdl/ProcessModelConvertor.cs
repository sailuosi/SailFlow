using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using System.Linq;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 流程模型转换器
    /// </summary>
    public class ProcessModelConvertor
    {
        /// <summary>
        /// 从 XML 转换流程模型
        /// </summary>
        public static Process ConvertProcessModelFromXML(XmlNode xmlNodeProcess)
        {
            Process process = null;

            if (xmlNodeProcess != null)
            {
                //Process attribute
                process = ConvertProcessAttribute(xmlNodeProcess);

                //Process child ndoes
                var childNodeList = xmlNodeProcess.ChildNodes;
                foreach (XmlNode child in childNodeList)
                {
                    if (child.Name != XPDLDefinition.BPMN_ElementName_SequenceFlow)
                    {
                        ConvertXmlChildNode(child, process);
                    }
                }

                //process transition
                foreach (XmlNode child in childNodeList)
                {
                    if (child.Name == XPDLDefinition.BPMN_ElementName_SequenceFlow)
                    {
                        ConvertXmlChildNode(child, process);
                    }
                }
            }
            return process;
        }

        /// <summary>
        /// 流程属性
        /// </summary>
        private static Process ConvertProcessAttribute(XmlNode xmlNode)
        {
            var process = new Process();
            process.ProcessId = XMLHelper.GetXmlAttribute(xmlNode, "id");
            process.Name = XMLHelper.GetXmlAttribute(xmlNode, "name");
            process.Code = XMLHelper.GetXmlAttribute(xmlNode, "sf:code");
            process.GroupCode = XMLHelper.GetXmlAttribute(xmlNode, "sf:groupCode");
            ApplyProcessFissionAttributes(process, xmlNode);
            return process;
        }

        static void ApplyProcessFissionAttributes(Process process, XmlNode xmlNode)
        {
            if (process == null || xmlNode == null)
                return;

            var enabledRaw = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionEnabled");
            if (enabledRaw != null)
            {
                if (bool.TryParse(enabledRaw, out var enabled))
                    process.FissionEnabled = enabled;
                else if (string.Equals(enabledRaw, "1", StringComparison.OrdinalIgnoreCase))
                    process.FissionEnabled = true;
                else if (string.Equals(enabledRaw, "0", StringComparison.OrdinalIgnoreCase))
                    process.FissionEnabled = false;
                else
                    process.FissionEnabled = false;
            }

            if (bool.TryParse(XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionRequired"), out var required))
                process.FissionRequired = required && process.FissionEnabled == true;

            if (int.TryParse(XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionMaxItems"), out var maxItems) && maxItems > 0)
                process.FissionMaxItems = maxItems;
            if (int.TryParse(XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionMaxLiveCohorts"), out var maxCohorts) && maxCohorts > 0)
                process.FissionMaxLiveCohorts = maxCohorts;
            if (int.TryParse(XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionMaxGeneration"), out var maxGen) && maxGen >= 0)
                process.FissionMaxGeneration = maxGen;

            process.FissionJoinPolicy = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionJoinPolicy");
            process.FissionThreshold = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionThreshold");
            process.FissionLateItemArrival = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionLateItemArrival");
            process.FissionThresholdRemainder = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionThresholdRemainder");
            process.FissionReturnFuse = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionReturnFuse");
            process.UnnamedDefault = XMLHelper.GetXmlAttribute(xmlNode, "sf:unnamedDefault");

            var fuseSameRaw = XMLHelper.GetXmlAttribute(xmlNode, "sf:fissionFuseSameActivity");
            if (fuseSameRaw != null && bool.TryParse(fuseSameRaw, out var fuseSame))
                process.FissionFuseSameActivity = fuseSame;
        }

        /// <summary>
        /// 转换 XML 子节点
        /// </summary>
        private static void ConvertXmlChildNode(XmlNode node, Process process)
        {
            // 跳过注释 / 空白 / 文本等非元素节点，避免 ConvertHelper 报 Not supported node name:#comment
            if (node == null || node.NodeType != XmlNodeType.Element)
                return;

            if (node.Name == XPDLDefinition.BPMN_ElementName_ExtensionElements)
            {
                // 流程级扩展：sf:forms + sf:opinionWall（落轨带 GroupKey）；未知扩展忽略不抛。
                var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(node.OwnerDocument);
                var formsXmlElement = node.SelectSingleNode(XPDLDefinition.Sf_ElementName_Forms, nsmgr);
                if (formsXmlElement != null)
                {
                    var childNodes = formsXmlElement.ChildNodes;
                    foreach (XmlNode child in childNodes)
                    {
                        if (child.NodeType != XmlNodeType.Element)
                            continue;
                        var form = ConvertHelper.ComnvertXmlFormNodeToFormEntity(child, nsmgr, process.ProcessId);
                        process.FormList.Add(form);
                    }
                }
                var wallNode = node.SelectSingleNode(XPDLDefinition.Sf_ElementName_OpinionWall, nsmgr)
                               ?? node.SelectSingleNode(".//*[local-name()='opinionWall']", nsmgr);
                if (wallNode != null)
                    process.OpinionWall = OpinionWallXml.ParseWallNode(wallNode);
            }
            else if (node.Name == XPDLDefinition.BPMN_ElementName_SubProcess)
            {
                ActivityTypeEnum subProcessActivityType = ActivityTypeEnum.Unknown;
                var subConvertor = ConvertHelper.CreateConvertor(node, XPDLHelper.GetSailflowXmlNamespaceManager(node.OwnerDocument), out subProcessActivityType);
                var subProcessActivity = subConvertor.Convert();
                subProcessActivity.ActivityType = subProcessActivityType;
                subProcessActivity.ProcessId = process.ProcessId;

                //add subprocess into activitylist
                process.ActivityList.Add(subProcessActivity);
            }
            else if (node.Name == XPDLDefinition.BPMN_ElementName_SequenceFlow)
            {
                var transition = ConvertTransition(node, process);
                process.TransitionList.Add(transition);
            }
            else if(node.Name == XPDLDefinition.BPMN_StrXmlPath_Incoming
                || node.Name == XPDLDefinition.BPMN_StrXmlPath_Outgoing
                || node.Name == XPDLDefinition.BPMN_StrXmlPath_LaneSet)
            {
                ;
            }
            else
            {
                //不同节点类型的处理
                //Processing of different node types
                ActivityTypeEnum activityType = ActivityTypeEnum.Unknown;
                var convertor = ConvertHelper.CreateConvertor(node, XPDLHelper.GetSailflowXmlNamespaceManager(node.OwnerDocument), out activityType);
                var activity = convertor.Convert();
                activity.ActivityType = activityType;
                activity.WorkItemType = GetWorkItemType(activityType);
                activity.ProcessId = process.ProcessId;

                process.ActivityList.Add(activity);
            }
        }

        /// <summary>
        /// 根据活动类型获取工作项类型
        /// </summary>
        private static WorkItemTypeEnum GetWorkItemType(ActivityTypeEnum activityType)
        {
            WorkItemTypeEnum workItemType = WorkItemTypeEnum.NonWorkItem;

            if (activityType == ActivityTypeEnum.TaskNode
                || activityType == ActivityTypeEnum.MultiSignNode
                || activityType == ActivityTypeEnum.SubProcessNode)
            {
                workItemType = WorkItemTypeEnum.IsWorkItem;
            }
            return workItemType;
        }

        /// <summary>
        /// 转换子流程
        /// </summary>
        public static Process ConvertSubProcess(XmlNode node)
        {
            //subprocess
            var subProcess = ConvertProcessAttribute(node);

            //child nodes
            var childNodeList = node.ChildNodes;
            foreach (XmlNode child in childNodeList)
            {
                if (child.Name != XPDLDefinition.BPMN_ElementName_SequenceFlow)
                {
                    ConvertXmlChildNode(child, subProcess);
                }
            }

            //transitions
            foreach (XmlNode child in childNodeList)
            {
                if (child.Name == XPDLDefinition.BPMN_ElementName_SequenceFlow)
                {
                    ConvertXmlChildNode(child, subProcess);
                }
            }
            return subProcess;
        }

        /// <summary>
        /// 转换为转移连线
        /// </summary>
        public static Transition ConvertTransition(XmlNode node, Process process)
        {
            Transition transition = new Transition();
            transition.TransitionId = XMLHelper.GetXmlAttribute(node, "id");
            transition.FromActivityId = XMLHelper.GetXmlAttribute(node, "sourceRef");
            transition.ToActivityId = XMLHelper.GetXmlAttribute(node, "targetRef");

            transition.FromActivity = ProcessModelHelper.GetActivity(process, transition.FromActivityId);
            transition.ToActivity = ProcessModelHelper.GetActivity(process, transition.ToActivityId);

            //Condition node
            var conditionNode = node.SelectSingleNode(XPDLDefinition.BPMN_ElementName_ConditionExpression,
                XPDLHelper.GetSailflowXmlNamespaceManager(node.OwnerDocument));
            if (conditionNode != null)
            {
                var conditionDetail = new ConditionDetail();
                conditionDetail.ConditionType = ConditionTypeEnum.Expression;
                conditionDetail.ConditionText = conditionNode.InnerText;
                transition.Condition = conditionDetail;
            }

            //Group behavious
            var groupBehavioursNode = node.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_SequenceFlow_GroupBehaviours,
                XPDLHelper.GetSailflowXmlNamespaceManager(node.OwnerDocument));
            if (groupBehavioursNode != null)
            {
                transition.GroupBehaviours = new GroupBehaviour();
                if (!string.IsNullOrEmpty(XMLHelper.GetXmlAttribute(groupBehavioursNode, "defaultBranch")))
                {
                    bool defaultBranch = false;
                    bool isDefaultParsed = Boolean.TryParse(XMLHelper.GetXmlAttribute(groupBehavioursNode, "defaultBranch"), out defaultBranch);
                    if (isDefaultParsed) transition.GroupBehaviours.DefaultBranch = defaultBranch;
                }

                if (!string.IsNullOrEmpty(XMLHelper.GetXmlAttribute(groupBehavioursNode, "priority")))
                {
                    short priority = 0;
                    bool isPriorityParsed = short.TryParse(XMLHelper.GetXmlAttribute(groupBehavioursNode, "priority"), out priority);
                    if (isPriorityParsed) transition.GroupBehaviours.Priority = priority;
                }

                if (!string.IsNullOrEmpty(XMLHelper.GetXmlAttribute(groupBehavioursNode, "forcedMerge")))
                {
                    bool isForced = false;
                    bool canBeParsed = Boolean.TryParse(XMLHelper.GetXmlAttribute(groupBehavioursNode, "forcedMerge"), out isForced);
                    if (canBeParsed) transition.GroupBehaviours.Forced = isForced;
                }

                if (!string.IsNullOrEmpty(XMLHelper.GetXmlAttribute(groupBehavioursNode, "approval")))
                {
                    var approval = XMLHelper.GetXmlAttribute(groupBehavioursNode, "approval");
                    transition.GroupBehaviours.Approval = EnumHelper.TryParseEnum<ApprovalStatusEnum>(approval);
                }
            }
            return transition;
        }
    }
}
