using sailflow.run;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace sailflow.xml
{
    /// <summary>
    /// 流程定义 XML 中用到的命名空间、元素名与 XPath 常量。
    /// </summary>
    public class XPDLDefinition
    {
        /// <summary>BPMN 命名空间前缀（bpmn）。</summary>
        public static readonly string BPMN_NameSpacePrefix = "bpmn";
        /// <summary>BPMN MODEL 命名空间 URI。</summary>
        public static readonly string BPMN_NameSpacePrefix_Value = "http://www.omg.org/spec/BPMN/20100524/MODEL";

        /// <summary>sailflow 扩展命名空间前缀（sf）。</summary>
        public static readonly string Sf_NameSpacePrefix = "sf";
        /// <summary>sailflow 扩展命名空间 URI。</summary>
        public static readonly string Sf_NameSpacePrefix_Value = "http://www.sailflow.com/schema/sf";
        /// <summary>历史拼写错误的 URI；读取已有流程 XML 时仍接受。</summary>
        public static readonly string Sf_NameSpacePrefix_Value_Legacy = "http://www.saiflow.com/schema/sf";

        /// <summary>BPMNDI 命名空间前缀（bpmndi）。</summary>
        public static readonly string BPMNDI_NameSpacePrefix = "bpmndi";
        /// <summary>BPMNDI 命名空间 URI。</summary>
        public static readonly string BPMNDI_NameSpacePrefix_Value = "http://www.omg.org/spec/BPMN/20100524/DI";

        /// <summary>扩展元素路径（bpmn:extensionElements）。</summary>
        public static readonly string Sf_StrXmlPath_ExtensionElements = "bpmn:extensionElements";
        /// <summary>扩展表单路径（sf:forms）。</summary>
        public static readonly string Sf_StrXmlPath_Forms = "bpmn:extensionElements/sf:forms";
        /// <summary>扩展动作路径（sf:actions）。</summary>
        public static readonly string Sf_StrXmlPath_Actions = "bpmn:extensionElements/sf:actions";
        /// <summary>扩展变量路径（sf:variables）。</summary>
        public static readonly string Sf_StrXmlPath_Variables = "bpmn:extensionElements/sf:variables";
        /// <summary>扩展边界路径（sf:boundaries）。</summary>
        public static readonly string Sf_StrXmlPath_Boundaries = "bpmn:extensionElements/sf:boundaries";
        /// <summary>扩展分组行为路径（sf:groupBehaviours）。</summary>
        public static readonly string Sf_StrXmlPath_GroupBehaviours = "bpmn:extensionElements/sf:groupBehaviours";
        /// <summary>扩展网关明细路径（sf:gatewayDetail）。</summary>
        public static readonly string Sf_StrXmlPath_GatewayDetail = "bpmn:extensionElements/sf:gatewayDetail";
        /// <summary>扩展会签明细路径（sf:multiSignDetail）。</summary>
        public static readonly string Sf_StrXmlPath_MultiSignDetail = "bpmn:extensionElements/sf:multiSignDetail";
        /// <summary>扩展办理人解析路径（sf:assigneeResolve）。</summary>
        public static readonly string Sf_StrXmlPath_AssigneeResolve = "bpmn:extensionElements/sf:assigneeResolve";
        /// <summary>扩展离开判定路径（sf:leaveJudge）。</summary>
        public static readonly string Sf_StrXmlPath_LeaveJudge = "bpmn:extensionElements/sf:leaveJudge";
        /// <summary>节点离开时协办/知会处置（属性 assist/inform = Cancel|Complete|Keep）。</summary>
        public static readonly string Sf_StrXmlPath_RoleLeave = "bpmn:extensionElements/sf:roleLeave";
        /// <summary>扩展汇聚激活策略路径（sf:joinActivate）。</summary>
        public static readonly string Sf_StrXmlPath_JoinActivate = "bpmn:extensionElements/sf:joinActivate";
        /// <summary>扩展汇聚离开策略路径（sf:joinLeave）。</summary>
        public static readonly string Sf_StrXmlPath_JoinLeave = "bpmn:extensionElements/sf:joinLeave";
        /// <summary>扩展办理人路径（sf:performers）。</summary>
        public static readonly string Sf_StrXmlPath_Performers = "bpmn:extensionElements/sf:performers";
        /// <summary>扩展子流程信息路径（sf:subInfoes）。</summary>
        public static readonly string Sf_StrXmlPath_SubInfoes = "bpmn:extensionElements/sf:subInfoes";
        /// <summary>扩展分区路径（sf:sections）。</summary>
        public static readonly string Sf_StrXmlPath_Sections = "bpmn:extensionElements/sf:sections";
        /// <summary>扩展服务路径（sf:services）。</summary>
        public static readonly string Sf_StrXmlPath_Services = "bpmn:extensionElements/sf:services";
        /// <summary>扩展 AI 服务路径（sf:aiServices）。</summary>
        public static readonly string Sf_StrXmlPath_AiServices = "bpmn:extensionElements/sf:aiServices";
        /// <summary>扩展脚本路径（sf:scripts）。</summary>
        public static readonly string Sf_StrXmlPath_Scripts = "bpmn:extensionElements/sf:scripts";
        /// <summary>扩展规则配置路径（sf:ruleConfigs）。</summary>
        public static readonly string Sf_StrXmlPath_RuleConfigs = "bpmn:extensionElements/sf:ruleConfigs";
        /// <summary>扩展知会路径（sf:notifications）。</summary>
        public static readonly string Sf_StrXmlPath_Notifications = "bpmn:extensionElements/sf:notifications";
        /// <summary>扩展批示墙路径（sf:opinionWall）。</summary>
        public static readonly string Sf_StrXmlPath_OpinionWall = "bpmn:extensionElements/sf:opinionWall";
        /// <summary>扩展批示策略路径（sf:opinionPolicy）。</summary>
        public static readonly string Sf_StrXmlPath_OpinionPolicy = "bpmn:extensionElements/sf:opinionPolicy";
        /// <summary>节点产品策略（sf:NodePolicy；引擎仅读驳回落点相关字段）。</summary>
        public static readonly string Sf_StrXmlPath_NodePolicy = "bpmn:extensionElements/sf:NodePolicy";
        /// <summary>扩展标题规则路径（sf:titleRule）。</summary>
        public static readonly string Sf_StrXmlPath_TitleRule = "bpmn:extensionElements/sf:titleRule";
        /// <summary>扩展流程提醒路径（sf:processAlert）。</summary>
        public static readonly string Sf_StrXmlPath_ProcessAlert = "bpmn:extensionElements/sf:processAlert";
        /// <summary>顺序流元素路径（bpmn:sequenceFlow）。</summary>
        public static readonly string Sf_StrXmlPath_SequenceFlow = "bpmn:sequenceFlow";
        /// <summary>表单元素名（sf:forms）。</summary>
        public static readonly string Sf_ElementName_Forms= "sf:forms";
        /// <summary>服务元素名（sf:services）。</summary>
        public static readonly string Sf_ElementName_Services = "sf:services";
        /// <summary>AI 服务元素名（sf:aiServices）。</summary>
        public static readonly string Sf_ElementName_AiServices = "sf:aiServices";
        /// <summary>批示墙元素名（sf:opinionWall）。</summary>
        public static readonly string Sf_ElementName_OpinionWall = "sf:opinionWall";
        /// <summary>批示策略元素名（sf:opinionPolicy）。</summary>
        public static readonly string Sf_ElementName_OpinionPolicy = "sf:opinionPolicy";

        /// <summary>BPMN 根 definitions 元素名。</summary>
        public static readonly string BPMN_ElementName_Definitions = "bpmn:definitions";
        /// <summary>协作 collaboration 元素名。</summary>
        public static readonly string BPMN_ElementName_Collaboration = "bpmn:collaboration";
        /// <summary>参与者 participant 元素名。</summary>
        public static readonly string BPMN_ElementName_Participant = "bpmn:participant";
        /// <summary>流程 process 元素名。</summary>
        public static readonly string BPMN_ElementName_Process = "bpmn:process";
        /// <summary>扩展元素 extensionElements 元素名。</summary>
        public static readonly string BPMN_ElementName_ExtensionElements = "bpmn:extensionElements";
        /// <summary>子流程 subProcess 元素名。</summary>
        public static readonly string BPMN_ElementName_SubProcess = "bpmn:subProcess";
        /// <summary>顺序流 sequenceFlow 元素名。</summary>
        public static readonly string BPMN_ElementName_SequenceFlow = "bpmn:sequenceFlow";
        /// <summary>开始事件 startEvent 元素名。</summary>
        public static readonly string BPMN_ElementName_StartEvent = "bpmn:startEvent";
        /// <summary>结束事件 endEvent 元素名。</summary>
        public static readonly string BPMN_ElementName_EndEvent = "bpmn:endEvent";
        /// <summary>中间捕获事件 intermediateCatchEvent 元素名。</summary>
        public static readonly string BPMN_ElementName_IntermediateEvent_Catch = "bpmn:intermediateCatchEvent";
        /// <summary>中间抛出事件 intermediateThrowEvent 元素名。</summary>
        public static readonly string BPMN_ElementName_IntermediateEvent_Throw = "bpmn:intermediateThrowEvent";
        /// <summary>定时事件定义 timerEventDefinition 元素名。</summary>
        public static readonly string BPMN_ElementName_EventDefinition_Timer = "bpmn:timerEventDefinition";
        /// <summary>条件事件定义 conditionalEventDefinition 元素名。</summary>
        public static readonly string BPMN_ElementName_EventDefinition_Conditon = "bpmn:conditionalEventDefinition";
        /// <summary>消息事件定义 messageEventDefinition 元素名。</summary>
        public static readonly string BPMN_ElementName_EventDefinition_Message = "bpmn:messageEventDefinition";
        /// <summary>信号事件定义 signalEventDefinition 元素名。</summary>
        public static readonly string BPMN_ElementName_EventDefinition_Signal = "bpmn:signalEventDefinition";
        /// <summary>消息流 messageFlow 元素名。</summary>
        public static readonly string BPMN_ElementName_MessageFlow = "bpmn:messageFlow";
        /// <summary>消息 message 元素名。</summary>
        public static readonly string BPMN_ElementName_Message = "bpmn:message";

        /// <summary>通用任务 task 元素名。</summary>
        public static readonly string BPMN_ElementName_Task = "bpmn:task";
        /// <summary>用户任务 userTask 元素名。</summary>
        public static readonly string BPMNElementNameUserTask = "bpmn:userTask";
        /// <summary>手工任务 manualTask 元素名。</summary>
        public static readonly string BPMN_ElementName_ManualTask = "bpmn:manualTask";
        /// <summary>服务任务 serviceTask 元素名。</summary>
        public static readonly string BPMN_ElementName_ServiceTask = "bpmn:serviceTask";
        /// <summary>业务规则任务 businessRuleTask 元素名。</summary>
        public static readonly string BPMN_ElementName_BusinessRuleTask = "bpmn:businessRuleTask";
        /// <summary>脚本任务 scriptTask 元素名。</summary>
        public static readonly string BPMN_ElementName_ScriptTask = "bpmn:scriptTask";
        /// <summary>排他网关 exclusiveGateway 元素名。</summary>
        public static readonly string BPMN_ElementName_ExclusiveGateway = "bpmn:exclusiveGateway";
        /// <summary>包容网关 inclusiveGateway 元素名。</summary>
        public static readonly string BPMN_ElementName_InclusiveGateway = "bpmn:inclusiveGateway";
        /// <summary>并行网关 parallelGateway 元素名。</summary>
        public static readonly string BPMN_ElementName_ParallelGateway = "bpmn:parallelGateway";
        /// <summary>条件表达式 conditionExpression 元素名。</summary>
        public static readonly string BPMN_ElementName_ConditionExpression = "bpmn:conditionExpression";
        /// <summary>分组行为 groupBehaviours 元素名。</summary>
        public static readonly string BPMN_ElementName_GroupBehaviours = "sf:groupBehaviours";

        /// <summary>协作节点 XPath（bpmn:collaboration）。</summary>
        public static readonly string BPMN_StrXmlPath_Collaboration = "bpmn:collaboration";
        /// <summary>流程节点 XPath（bpmn:process）。</summary>
        public static readonly string BPMN_StrXmlPath_Process = "bpmn:process";
        /// <summary>流程下子流程 XPath。</summary>
        public static readonly string BPMN_StrXmlPath_Process_Sub = "bpmn:process/bpmn:subProcess";
        /// <summary>流程下顺序流 XPath。</summary>
        public static readonly string BPMN_StrXmlPath_SequenceFlow = "bpmn:process/bpmn:sequenceFlow";
        /// <summary>流程下开始事件 XPath。</summary>
        public static readonly string BPMN_StrXmlPath_StartEvent = "bpmn:process/bpmn:startEvent";
        /// <summary>流程下结束事件 XPath。</summary>
        public static readonly string BPMN_StrXmlPath_EndEvent = "bpmn:process/bpmn:endEvent";
        /// <summary>入边 incoming XPath。</summary>
        public static readonly string BPMN_StrXmlPath_Incoming = "bpmn:incoming";
        /// <summary>出边 outgoing XPath。</summary>
        public static readonly string BPMN_StrXmlPath_Outgoing = "bpmn:outgoing";
        /// <summary>泳道集 laneSet XPath。</summary>
        public static readonly string BPMN_StrXmlPath_LaneSet = "bpmn:laneSet";
        /// <summary>消息 message XPath。</summary>
        public static readonly string BPMN_StrXmlPath_Message = "bpmn:message";
        /// <summary>消息流 messageFlow XPath。</summary>
        public static readonly string BPMN_StrXmlPath_MessageFlow = "bpmn:messageFlow";
        /// <summary>信号 signal XPath。</summary>
        public static readonly string BPMN_StrXmlPath_Signal = "bpmn:signal";
        /// <summary>顺序流条件表达式 XPath。</summary>
        public static readonly string BPMN_StrXmlPath_SequenceFlow_Condition = "bpmn:sequenceFlow/bpmn:conditionExpression";
        /// <summary>顺序流分组行为 XPath。</summary>
        public static readonly string BPMN_StrXmlPath_SequenceFlow_GroupBehaviours = "bpmn:extensionElements/sf:groupBehaviours";

        /// <summary>BPMNDiagram 元素名。</summary>
        public static readonly string BPMN_ElementName_Diagram = "bpmndi:BPMNDiagram";
        /// <summary>BPMNPlane 元素名。</summary>
        public static readonly string BPMN_ElementName_Plane = "bpmndi:BPMNPlane";
        /// <summary>BPMNShape 元素名。</summary>
        public static readonly string BPMN_ElementName_Shape = "bpmndi:BPMNShape";
        /// <summary>图平面 XPath（Diagram/Plane）。</summary>
        public static readonly string BPMN_StrXmlPath_DiagramPlane = "bpmndi:BPMNDiagram/bpmndi:BPMNPlane";
    }
}
