using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using sailflow.utils;
using sailflow.xml;
using sailflow.data;

using sailflow.hosting;
namespace sailflow.xml
{
    /// <summary>
    /// XPDL 帮助类
    /// </summary>
    public class XPDLHelper
    {
        /// <summary>
        /// 是否简单组件节点
        /// </summary>
        public static Boolean IsSimpleComponentNode(ActivityTypeEnum activityType)
        {
            if (activityType == ActivityTypeEnum.TaskNode
                    || activityType == ActivityTypeEnum.ServiceNode
                    || activityType == ActivityTypeEnum.AIServiceNode
                    || activityType == ActivityTypeEnum.ScriptNode
                    || activityType == ActivityTypeEnum.MultiSignNode
                    || activityType == ActivityTypeEnum.SubProcessNode
                    || activityType == ActivityTypeEnum.StartNode
                    || activityType == ActivityTypeEnum.EndNode)
            {
                return true;
            }
            else
                return false;
        }

        /// <summary>
        /// 是否复合逻辑处理节点
        /// </summary>
        public static Boolean IsGatewayComponentNode(ActivityTypeEnum activityType)
        {
            return activityType == ActivityTypeEnum.GatewayNode;
        }

        /// <summary>
        /// 是否中间事件或服务类型节点
        /// </summary>
        public static Boolean IsCrossOverComponentNode(ActivityTypeEnum activityType)
        {
            if (activityType == ActivityTypeEnum.IntermediateNode)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 是否为可自动穿越并继续前进的组件节点（AI/服务/脚本）。
        /// </summary>
        public static Boolean IsCrossOverComponentNodeContinueGoing(ActivityTypeEnum activityType)
        {
            if (activityType == ActivityTypeEnum.AIServiceNode
                || activityType == ActivityTypeEnum.ServiceNode
                || activityType == ActivityTypeEnum.ScriptNode)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 判断是否是中间Timer事件节点
        /// </summary>
        public static Boolean IsInterTimerEventComponentNode(Activity activity)
        {
            return activity.ActivityType == ActivityTypeEnum.IntermediateNode
                    && activity.TriggerDetail != null
                    && activity.TriggerDetail.TriggerType == TriggerTypeEnum.Timer;
        }

        /// <summary>
        /// 是否是可办理的任务节点
        /// </summary>
        public static Boolean IsWorkItem(ActivityTypeEnum activityType)
        {
            if (activityType == ActivityTypeEnum.TaskNode
                || activityType == ActivityTypeEnum.MultiSignNode
                || activityType == ActivityTypeEnum.SubProcessNode)
            {
                return true;
            }
            else
                return false;
        }

        /// <summary>
        /// 根据活动类型获取工作项类型
        /// </summary>
        public static WorkItemTypeEnum GetWorkItemType(ActivityTypeEnum activityType)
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
        /// 获取跨流程 XML 中 messageFlow 指向的捕获活动（按设计器 sourceRef/targetRef）。
        /// </summary>
        public static Activity GetMessageCatchActivity(SailClient client,
            ProcessInstanceEntity processInstance,
            Activity throwActivity,
            ActivityInstanceEntity throwActivityInstance,
            out ProcessEntity catchProcessEntity)
        {
            catchProcessEntity = null;
            if (throwActivity == null || string.IsNullOrWhiteSpace(throwActivity.ActivityId))
                throw new WfXpdlException(
                    "Message throw activity id is required. ReasonCode=MessageThrowActivityMissing");

            var pm = client.ManagerFactory.Processes;
            var processEntity = pm.GetByVersion(processInstance.ProcessId, processInstance.Version);
            if (processEntity == null || string.IsNullOrWhiteSpace(processEntity.XmlContent))
                throw new WfXpdlException(
                    "Message throw process definition not found. ReasonCode=MessageThrowProcessMissing");

            var xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(processEntity.XmlContent);
            var xnpmgr = GetSailflowXmlNamespaceManager(xmlDoc);
            var root = xmlDoc.DocumentElement
                ?? throw new WfXpdlException(
                    "Message throw definition root missing. ReasonCode=MessageThrowXmlInvalid");

            var xmlNodeCollaboration = root.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Collaboration, xnpmgr);
            if (xmlNodeCollaboration == null)
                throw new WfXpdlException(
                    "Message throw requires bpmn:collaboration. ReasonCode=MessageCollaborationMissing");

            // 设计器：messageFlow@sourceRef=throw 活动，@targetRef=catch 活动
            if (throwActivity.ActivityId.IndexOf('\'') >= 0)
                throw new WfXpdlException(
                    "Message throw activity id must not contain quotes. ReasonCode=MessageThrowActivityInvalid");

            var xmlMessageFlow = xmlNodeCollaboration.SelectSingleNode(
                string.Format("{0}[@sourceRef='{1}']", XPDLDefinition.BPMN_StrXmlPath_MessageFlow, throwActivity.ActivityId),
                xnpmgr);
            if (xmlMessageFlow == null)
                throw new WfXpdlException(
                    $"No bpmn:messageFlow with sourceRef='{throwActivity.ActivityId}'. ReasonCode=MessageFlowMissing");

            var catchActivityId = XMLHelper.GetXmlAttribute(xmlMessageFlow, "targetRef");
            if (string.IsNullOrWhiteSpace(catchActivityId))
                throw new WfXpdlException(
                    "messageFlow@targetRef is empty. ReasonCode=MessageFlowTargetMissing");
            if (catchActivityId.IndexOf('\'') >= 0)
                throw new WfXpdlException(
                    "messageFlow@targetRef must not contain quotes. ReasonCode=MessageFlowTargetInvalid");

            var catchActivityNode = root.SelectSingleNode(
                string.Format("//*[@id='{0}']", catchActivityId),
                xnpmgr);
            if (catchActivityNode == null)
                throw new WfXpdlException(
                    $"Catch activity '{catchActivityId}' not found in definition. ReasonCode=MessageCatchMissing");

            var catchProcessNode = catchActivityNode.ParentNode;
            while (catchProcessNode != null
                   && !string.Equals(catchProcessNode.Name, XPDLDefinition.BPMN_ElementName_Process, StringComparison.Ordinal))
            {
                catchProcessNode = catchProcessNode.ParentNode;
            }
            if (catchProcessNode == null)
                throw new WfXpdlException(
                    $"Catch activity '{catchActivityId}' is not under bpmn:process. ReasonCode=MessageCatchProcessMissing");

            catchProcessEntity = new ProcessEntity
            {
                ProcessName = XMLHelper.GetXmlAttribute(catchProcessNode, "name"),
                ProcessId = XMLHelper.GetXmlAttribute(catchProcessNode, "id"),
                Version = processInstance.Version,
                ProcessCode = XMLHelper.GetXmlAttribute(catchProcessNode, "code")
            };
            if (string.IsNullOrWhiteSpace(catchProcessEntity.ProcessCode)
                && catchProcessNode is XmlElement catchProcessEl)
            {
                catchProcessEntity.ProcessCode = catchProcessEl.GetAttribute("code", XPDLDefinition.Sf_NameSpacePrefix_Value)
                    ?? catchProcessEl.GetAttribute("code");
            }

            return ConvertHelper.ConvertXmlActivityNodeToActivityEntity(
                catchActivityNode, xnpmgr, catchProcessEntity.ProcessId);
        }


        /// <summary>
        /// 添加XML文档的命名空间
        /// </summary>
        public static XmlNamespaceManager GetSailflowXmlNamespaceManager(XmlDocument document, Boolean isBPMNDIContained = false)
        {
            var nsmgr = new XmlNamespaceManager(document.NameTable);
            nsmgr.AddNamespace(XPDLDefinition.BPMN_NameSpacePrefix, XPDLDefinition.BPMN_NameSpacePrefix_Value);

            // Prefer the document's declared sf URI so legacy saiflow.com XML still resolves.
            var sfUri = document?.DocumentElement?.GetNamespaceOfPrefix(XPDLDefinition.Sf_NameSpacePrefix);
            if (string.IsNullOrEmpty(sfUri))
                sfUri = XPDLDefinition.Sf_NameSpacePrefix_Value;
            nsmgr.AddNamespace(XPDLDefinition.Sf_NameSpacePrefix, sfUri);

            if (isBPMNDIContained)
            {
                nsmgr.AddNamespace(XPDLDefinition.BPMNDI_NameSpacePrefix, XPDLDefinition.BPMNDI_NameSpacePrefix_Value);
            }
            return nsmgr;
        }

        /// <summary>
        /// 获取流程节点的查找路径
        /// </summary>
        public static string GetXmlPathOfProcess(Boolean isSubProcess)
        {
            var strXmlPath = string.Empty;
            if (isSubProcess == false)
            {
                strXmlPath = XPDLDefinition.BPMN_StrXmlPath_Process;
            }
            else
            {
                strXmlPath = XPDLDefinition.BPMN_StrXmlPath_Process_Sub;
            }
            return strXmlPath;
        }

        /// <summary>
        /// 判断是否或网关
        /// </summary>
        public static bool IsOrGateway(XmlNode gatewayNode)
        {
            var isOr = gatewayNode.Name == XPDLDefinition.BPMN_ElementName_InclusiveGateway;
            return isOr;
        }

        /// <summary>
        /// 判断是否或网关
        /// </summary>
        public static bool IsXOrGateway(XmlNode gatewayNode)
        {
            var isXOr = gatewayNode.Name == XPDLDefinition.BPMN_ElementName_ExclusiveGateway;
            return isXOr;
        }

        /// <summary>
        /// 判断是否或网关
        /// </summary>
        public static bool IsAndGateway(XmlNode gatewayNode)
        {
            var isAnd = gatewayNode.Name == XPDLDefinition.BPMN_ElementName_ParallelGateway;
            return isAnd;
        }
    }
}
