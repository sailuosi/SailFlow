using sailflow.AI;
using sailflow.data;
using sailflow.utils;
using sailflow.xml;
using System;
using System.Collections.Generic;
using System.Xml;

using sailflow.hosting;
namespace sailflow.xml
{
    /// <summary>
    /// 转换器构建类
    /// </summary>
    public class ConvertorBuilder
    {
        /// <summary>
        /// 初始化 ConvertorBuilder 的新实例。
        /// </summary>
        public ConvertorBuilder(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        protected SailClient Sail { get; }

        #region Property and Constructor
        private XmlNode xmlNode;
        /// <summary>
        /// 获取或设置 XMLNode。
        /// </summary>
        public XmlNode XMLNode
        {
            get
            {
                return xmlNode;
            }
        }

        private XmlNamespaceManager xmlNamespaceManager;
        /// <summary>
        /// 获取或设置 XMLNamespaceManager。
        /// </summary>
        public XmlNamespaceManager XMLNamespaceManager
        {
            get
            {
                return xmlNamespaceManager;
            }
        }

        private Activity mActivityEntity;
        /// <summary>
        /// 获取或设置 ActivityEntity。
        /// </summary>
        public Activity ActivityEntity
        {
            get
            {
                return mActivityEntity;
            }
        }

        /// <summary>
        /// 初始化 ConvertorBuilder 的新实例。
        /// </summary>
        public ConvertorBuilder(XmlNode node, XmlNamespaceManager mgr, Activity entity)
        {
            xmlNode = node;
            xmlNamespaceManager = mgr;
            mActivityEntity = entity;
        }
        #endregion

        #region Get Method
        /// <summary>
        /// 获取Forms的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetFormsNode()
        {
            var formsNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Forms, XMLNamespaceManager);
            return formsNode;
        }

        /// <summary>
        /// 获取Action的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetActionsNode()
        {
            var actionsNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Actions, XMLNamespaceManager);
            return actionsNode;
        }

        /// <summary>
        /// GetVariablesNode。
        /// </summary>
        protected XmlNode GetVariablesNode()
        {
            var variablesNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Variables, XMLNamespaceManager);
            return variablesNode;
        }

        /// <summary>
        /// 获取Boundary的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetBoundariesNode()
        {
            var boundariesNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Boundaries, XMLNamespaceManager);
            return boundariesNode;
        }

        /// <summary>
        /// 获取Section的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetSectionsNode()
        {
            var sectionsNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Sections, XMLNamespaceManager);
            return sectionsNode;
        }

        /// <summary>
        /// 获取Performer的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetPerformersNode()
        {
            var performersNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Performers, XMLNamespaceManager);
            return performersNode;
        }

        /// <summary>
        /// 获取Services的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetServicesNode()
        {
            var servicesNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Services, XMLNamespaceManager);
            return servicesNode;
        }

        /// <summary>
        /// 获取Services的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetAIServicesNode()
        {
            var aiServicesNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_AiServices, XMLNamespaceManager);
            return aiServicesNode;
        }

        /// <summary>
        /// 获取Scripts的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetScriptsNode()
        {
            var scriptsNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Scripts, XMLNamespaceManager);
            return scriptsNode;
        }

        /// <summary>
        /// GetRuleConfigsNode。
        /// </summary>
        protected XmlNode GetRuleConfigsNode()
        {
            return XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_RuleConfigs, XMLNamespaceManager);
        }

        /// <summary>
        /// 获取Notifications的XML节点
        /// </summary>
        /// <returns></returns>
        protected XmlNode GetNotificationsNode()
        {
            var notificationsNode = XMLNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_Notifications, XMLNamespaceManager);
            return notificationsNode;
        }
        #endregion

        #region Convert method
        /// <summary>
        /// 转换通用属性
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertGeneral()
        {
            mActivityEntity.ActivityId = XMLHelper.GetXmlAttribute(XMLNode, "id");
            var name = XMLHelper.GetXmlAttribute(XMLNode, "name");
            if (string.IsNullOrEmpty(name))
            {
                mActivityEntity.ActivityName = mActivityEntity.ActivityId;
            }
            else
            {
                mActivityEntity.ActivityName = XMLHelper.GetXmlAttribute(XMLNode, "name");
            }
            mActivityEntity.ActivityCode = XMLHelper.GetXmlAttribute(XMLNode, "sf:code");
            mActivityEntity.ActivityUrl = XMLHelper.GetXmlAttribute(XMLNode, "sf:url");

            if (bool.TryParse(XMLHelper.GetXmlAttribute(XMLNode, "sf:fissionEnabled"), out var allowItems))
                mActivityEntity.FissionEnabled = allowItems;
            mActivityEntity.FissionJoin = bool.TryParse(XMLHelper.GetXmlAttribute(XMLNode, "sf:fissionJoin"), out var join) && join;
            mActivityEntity.UnnamedDefault = XMLHelper.GetXmlAttribute(XMLNode, "sf:unnamedDefault");
            mActivityEntity.BizStage = XMLHelper.GetXmlAttribute(XMLNode, "sf:bizStage");
            var bizStateRaw = XMLHelper.GetXmlAttribute(XMLNode, "sf:bizState");
            if (!string.IsNullOrWhiteSpace(bizStateRaw) && int.TryParse(bizStateRaw, out var bizState))
                mActivityEntity.BizState = bizState;
            mActivityEntity.BizCode = XMLHelper.GetXmlAttribute(XMLNode, "sf:bizCode");

            //描述信息
            //Description
            XmlNode descNode = XMLNode.SelectSingleNode("documentation");
            if (descNode != null) mActivityEntity.Description = (descNode != null) ? descNode.InnerText : string.Empty;

            return this;
        }

        /// <summary>
        /// 转换表单信息
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertForms()
        {
            return null;
        }

        /// <summary>
        /// 转换Action节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertActions()
        {
            var actionsNode = GetActionsNode();
            if (actionsNode != null)
            {
                var xmlActionList = actionsNode.ChildNodes;
                var actionList = new List<sailflow.xml.Action>();
                foreach (XmlNode element in xmlActionList)
                {
                    actionList.Add(ConvertXmlActionNodeToActionEntity(element));
                }
                mActivityEntity.ActionList = actionList;
            }
            return this;
        }

        /// <summary>
        /// 转换Variables节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertVariables()
        {
            var variablesNode = GetVariablesNode();
            if (variablesNode != null)
            {
                var xmlVariableList = variablesNode.ChildNodes;
                var variableList = new List<VariableDetail>();
                foreach (XmlNode element in xmlVariableList)
                {
                    variableList.Add(ConvertXmlVariableNodeToVariableEntity(element));
                }
                mActivityEntity.VariableList = variableList;
            }
            return this;
        }

        /// <summary>
        /// 转换Boundaries节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertBoundires()
        {
            var boundariesNode = GetBoundariesNode();
            if (boundariesNode != null)
            {
                XmlNodeList xmlBoundaryList = boundariesNode.ChildNodes;
                List<Boundary> boundaryList = new List<Boundary>();
                foreach (XmlNode element in xmlBoundaryList)
                {
                    boundaryList.Add(ConvertXmlBoundaryNodeToBoundaryEntity(element));
                }
                mActivityEntity.BoundaryList = boundaryList;
            }
            return this;
        }

        /// <summary>
        /// 转换Performers节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertPartakers()
        {
            var performersNode = GetPerformersNode();
            if (performersNode != null)
            {
                XmlNodeList xmlPerformerList = performersNode.ChildNodes;
                List<Partaker>  partakerList = new List<Partaker>();
                foreach (XmlNode element in xmlPerformerList)
                {
                    partakerList.Add(ConvertXmlPerformerNodeToPartakerEntity(element));
                }
                mActivityEntity.PartakerList = partakerList;
            }

            return this;
        }

        /// <summary>
        /// 主办为父节点；可选子元素 assist / inform（无子=无该席）。
        /// </summary>
        public ConvertorBuilder ConvertAssigneeConfig()
        {
            var resolveNode = XMLNode.SelectSingleNode(
                XPDLDefinition.Sf_StrXmlPath_AssigneeResolve, XMLNamespaceManager);
            var specs = new List<AssigneeResolveSpec>();
            if (resolveNode != null)
            {
                mActivityEntity.AssigneeResolveType = XMLHelper.GetXmlAttribute(resolveNode, "type");
                mActivityEntity.AssigneeSelectModel = XMLHelper.GetXmlAttribute(resolveNode, "selectModel");
                mActivityEntity.AssigneeResolveParams = XMLHelper.GetXmlAttribute(resolveNode, "params");
                specs.Add(new AssigneeResolveSpec
                {
                    Role = (int)AssigneeRoleEnum.Host,
                    Type = mActivityEntity.AssigneeResolveType,
                    SelectModel = mActivityEntity.AssigneeSelectModel,
                    Params = mActivityEntity.AssigneeResolveParams
                });

                bool hasAssist = false, hasInform = false;
                foreach (XmlNode child in resolveNode.ChildNodes)
                {
                    if (child == null || child.NodeType != XmlNodeType.Element)
                        continue;
                    var local = child.LocalName ?? "";
                    if (string.Equals(local, "assist", StringComparison.OrdinalIgnoreCase))
                    {
                        if (hasAssist)
                            continue;
                        hasAssist = true;
                        specs.Add(new AssigneeResolveSpec
                        {
                            Role = (int)AssigneeRoleEnum.Assist,
                            Type = XMLHelper.GetXmlAttribute(child, "type"),
                            SelectModel = XMLHelper.GetXmlAttribute(child, "selectModel"),
                            Params = XMLHelper.GetXmlAttribute(child, "params")
                        });
                    }
                    else if (string.Equals(local, "inform", StringComparison.OrdinalIgnoreCase))
                    {
                        if (hasInform)
                            continue;
                        hasInform = true;
                        specs.Add(new AssigneeResolveSpec
                        {
                            Role = (int)AssigneeRoleEnum.Inform,
                            Type = XMLHelper.GetXmlAttribute(child, "type"),
                            SelectModel = XMLHelper.GetXmlAttribute(child, "selectModel"),
                            Params = XMLHelper.GetXmlAttribute(child, "params")
                        });
                    }
                }
            }

            mActivityEntity.AssigneeResolveSpecs = specs;

            var leaveNode = XMLNode.SelectSingleNode(
                XPDLDefinition.Sf_StrXmlPath_LeaveJudge, XMLNamespaceManager);
            if (leaveNode != null)
            {
                mActivityEntity.LeaveJudgeType = XMLHelper.GetXmlAttribute(leaveNode, "type");
                // 属性优先，缺失键再从旧 @params 补齐；内存仍存 Params JSON 供 AI 快照 / Judges
                mActivityEntity.LeaveJudgeParams = LeaveJudgeXml.MergeParamsJson(leaveNode);
            }

            var roleLeaveNode = XMLNode.SelectSingleNode(
                XPDLDefinition.Sf_StrXmlPath_RoleLeave, XMLNamespaceManager);
            if (roleLeaveNode != null)
            {
                mActivityEntity.RoleLeaveAssist = XMLHelper.GetXmlAttribute(roleLeaveNode, "assist");
                mActivityEntity.RoleLeaveInform = XMLHelper.GetXmlAttribute(roleLeaveNode, "inform");
            }

            return this;
        }

        /// <summary>
        /// Convert <c>sf:NodePolicy</c> 驳回落点（rejectHandlerType / returnNodeId → Activity.RejectMode）。
        /// </summary>
        public ConvertorBuilder ConvertNodePolicyReject()
        {
            if (NodePolicyRejectXml.TryRead(XMLNode, out var mode, out var returnId))
            {
                mActivityEntity.RejectMode = mode;
                mActivityEntity.RejectReturnActivityId = returnId ?? "";
            }
            return this;
        }

        /// <summary>
        /// Convert <c>sf:opinionPolicy</c>（节点批示策略；供落轨带 GroupKey）。
        /// </summary>
        public ConvertorBuilder ConvertOpinionPolicy()
        {
            var policyNode = XMLNode.SelectSingleNode(
                XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, XMLNamespaceManager);
            if (policyNode != null)
                mActivityEntity.OpinionPolicy = OpinionWallXml.ParsePolicyNode(policyNode);
            return this;
        }

        /// <summary>
        /// 导入期：旧 MultiSign completeOrder 一次性写入 leaveJudge completeCount|completeRate。
        /// 运行时不再读 CompleteOrder 当通过率。须在 ConvertElementDetail 写入 MultiSign 之后调用。
        /// </summary>
        public void ApplyLegacyCompleteOrderToLeaveParams()
        {
            var ms = mActivityEntity?.MultiSignDetail;
            if (ms?.CompleteOrder == null)
                return;

            var existing = mActivityEntity.LeaveJudgeParams ?? "";
            if (LeaveJudgeXml.HasCompleteCondition(existing))
                return;

            var order = ms.CompleteOrder.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (ms.CompareType == CompareTypeEnum.Percentage)
                mActivityEntity.LeaveJudgeParams = "{\"completeRate\":" + order + "}";
            else
                mActivityEntity.LeaveJudgeParams = "{\"completeCount\":" + order + "}";
        }

        /// <summary>
        /// 转换Services节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertServices()
        {
            var servicesNode = GetServicesNode();
            if (servicesNode != null)
            {
                XmlNodeList xmlServiceList = servicesNode.ChildNodes;
                List<ServiceDetail> serviceList = new List<ServiceDetail>();
                foreach (XmlNode element in xmlServiceList)
                {
                    if (element == null || element.NodeType != XmlNodeType.Element)
                        continue;
                    serviceList.Add(ConvertXmlServiceNodeToServiceEntity(element));
                }
                mActivityEntity.ServiceList = serviceList;
            }
            return this;
        }

        /// <summary>
        /// 转换AI Services节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertAIServices()
        {
            var aiServicesNode = GetAIServicesNode();
            if (aiServicesNode != null)
            {
                var xmlAIServiceList = aiServicesNode.ChildNodes;
                var aiServiceList = new List<AiServiceDetail>();
                foreach (XmlNode element in xmlAIServiceList)
                {
                    aiServiceList.Add(ConvertXmlAIServiceNodeToAIServiceEntity(element));
                }
                mActivityEntity.AIServiceList = aiServiceList;
            }
            return this;
        }

        /// <summary>
        /// 转换Scripts节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertScripts()
        {
            var scriptsNode = GetScriptsNode();
            if (scriptsNode != null)
            {
                var xmlScriptList = scriptsNode.ChildNodes;
                List<ScriptDetail> scriptList = new List<ScriptDetail>();
                foreach (XmlNode element in xmlScriptList)
                {
                    if (element == null || element.NodeType != XmlNodeType.Element)
                        continue;
                    scriptList.Add(ConvertXmlScriptNodeToScriptEntity(element));
                }
                mActivityEntity.ScriptList = scriptList;
            }
            return this;
        }

        /// <summary>
        /// 转换规则任务配置（sf:ruleConfigs / sf:ruleConfig）
        /// </summary>
        public ConvertorBuilder ConvertRuleConfigs()
        {
            var ruleConfigsNode = GetRuleConfigsNode();
            if (ruleConfigsNode == null) return this;

            foreach (XmlNode element in ruleConfigsNode.ChildNodes)
            {
                if (element.NodeType != XmlNodeType.Element) continue;
                if (!string.Equals(element.LocalName, "ruleConfig", StringComparison.OrdinalIgnoreCase)) continue;

                var code = XMLHelper.GetXmlAttribute(element, "ruleSetCode");
                var detail = new RuleConfigDetail
                {
                    RuleSetCode = code
                };
                if (!string.IsNullOrWhiteSpace(code))
                {
                    var ruleSet = Sail.ManagerFactory.RuleSets.GetByCode(code.Trim());
                    if (ruleSet != null)
                        detail.MergeFrom(ruleSet);
                }
                mActivityEntity.RuleConfigDetail = detail;
                break;
            }

            return this;
        }

        /// <summary>
        /// 转换Sections节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertSections()
        {
            var sectionsNode = GetSectionsNode();
            if (sectionsNode != null)
            {
                XmlNodeList xmlSectionList = sectionsNode.ChildNodes;
                List<SectionDetail> sectionList = new List<SectionDetail>();
                foreach (XmlNode element in xmlSectionList)
                {
                    sectionList.Add(ConvertXmlSectionNodeToSectionEntity(element));
                }
                mActivityEntity.SectionList = sectionList;
            }
            return this;
        }

        /// <summary>
        /// 转换Notificaitons节点
        /// </summary>
        /// <returns></returns>
        public ConvertorBuilder ConvertNotifications()
        {
            var notificationsNode = GetNotificationsNode();
            if (notificationsNode != null)
            {
                XmlNodeList xmlNotificationList = notificationsNode.ChildNodes;
                List<Partaker> partakerList = new List<Partaker>();
                foreach (XmlNode element in xmlNotificationList)
                {
                    partakerList.Add(ConvertXmlNotificationNodeToPartakerEntity(element));
                }
                mActivityEntity.NotificationList = partakerList;
            }

            return this;
        }

        /// <summary>
        /// 转换Action实体
        /// </summary>
        /// <param name="node">XML节点</param>
        /// <returns>操作实体</returns>
        private sailflow.xml.Action ConvertXmlActionNodeToActionEntity(XmlNode node)
        {
            if (node == null) return null;

            sailflow.xml.Action action = new sailflow.xml.Action();
            var actionType = XMLHelper.GetXmlAttribute(node, "type");
            action.ActionType = EnumHelper.TryParseEnum<ActionTypeEnum>(actionType);

            var actionMethod = XMLHelper.GetXmlAttribute(node, "method");
            action.ActionMethod = EnumHelper.TryParseEnum<ActionMethodEnum>(actionMethod);

            if (action.ActionMethod != ActionMethodEnum.None)
            {
                var subMethod = XMLHelper.GetXmlAttribute(node, "subMethod");
                action.SubMethod = EnumHelper.TryParseEnum<SubMethodEnum>(subMethod);

                var fireType = XMLHelper.GetXmlAttribute(node, "fire");
                action.FireType = EnumHelper.TryParseEnum<FireTypeEnum>(fireType);

                if (action.ActionType == ActionTypeEnum.Event)
                {
                    action.Arguments = XMLHelper.GetXmlAttribute(node, "arguments");
                    action.Expression = XMLHelper.GetXmlAttribute(node, "expression");

                    if (action.ActionMethod == ActionMethodEnum.CSharpLibrary)
                    {
                        var methodInfoNode = node.SelectSingleNode("MethodInfo");
                        if (methodInfoNode != null)
                        {
                            var methodInfo = action.MethodInfo = new MethodInfo();
                            methodInfo.AssemblyFullName = XMLHelper.GetXmlAttribute(methodInfoNode, "assemblyFullName");
                            methodInfo.TypeFullName = XMLHelper.GetXmlAttribute(methodInfoNode, "typeFullName");
                            //method.ConstructorParameters = XMLHelper.GetXmlAttribute(methodNode, "constructorParameters");
                            methodInfo.MethodName = XMLHelper.GetXmlAttribute(methodInfoNode, "methodName");
                            //method.MethodParameters = XMLHelper.GetXmlAttribute(methodNode, "methodParameters");
                        }
                    }
                    else if (action.ActionMethod == ActionMethodEnum.SQL
                        || action.ActionMethod == ActionMethodEnum.Python)
                    {
                        var codeInfoNode = node.SelectSingleNode("CodeInfo");
                        if (codeInfoNode != null)
                        {
                            var codeInfo = action.CodeInfo = new CodeInfo();
                            codeInfo.CodeText = codeInfoNode.InnerText;
                            codeInfo.CodeText = codeInfo.CodeText.Replace('\t', ' ');
                        }
                    }
                }
            }
            return action;
        }

        private VariableDetail ConvertXmlVariableNodeToVariableEntity(XmlNode node)
        {
            var variable = new VariableDetail();

            var name = XMLHelper.GetXmlAttribute(node, "name");
            variable.Name = name;

            var type = XMLHelper.GetXmlAttribute(node, "type");
            variable.DataType = EnumHelper.TryParseEnum<VariableDataTypeEnum>(type);

            var defaultValue = XMLHelper.GetXmlAttribute(node, "defaultValue");
            variable.DefaultValue = defaultValue;

            var direction = XMLHelper.GetXmlAttribute(node, "direction");
            variable.DirectionType = EnumHelper.TryParseEnum<VariableDirectionTypeEnum>(direction);

            var isReferenced = XMLHelper.GetXmlAttribute(node, "isReferenced");
            variable.IsReferenced = !string.IsNullOrWhiteSpace(isReferenced) && Boolean.TryParse(isReferenced.Trim(), out var refVal) && refVal;

            var isRequired = XMLHelper.GetXmlAttribute(node, "isRequired");
            variable.IsRequired = !string.IsNullOrWhiteSpace(isRequired) && Boolean.TryParse(isRequired.Trim(), out var reqVal) && reqVal;

            if (variable.IsReferenced == true)
            {
                var varRefDetailNode = node.SelectSingleNode("varRefDetail");
                if (varRefDetailNode != null)
                {
                    var variableRefDetail = new VariableRefDetail();

                    var sourceRef = XMLHelper.GetXmlAttribute(varRefDetailNode, "sourceRef");
                    variableRefDetail.SourceRef = sourceRef;

                    var variableName = XMLHelper.GetXmlAttribute(varRefDetailNode, "variableName");
                    variableRefDetail.VariableName = variableName;

                    variable.VariableRefDetail = variableRefDetail;
                }

            }
            return variable;
        }

        /// <summary>
        /// 转换Service实体
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private ServiceDetail ConvertXmlServiceNodeToServiceEntity(XmlNode node)
        {
            var service = new ServiceDetail();

            var serviceMethod = XMLHelper.GetXmlAttribute(node, "methodType");
            service.Method = EnumHelper.TryParseEnum<ServiceMethodEnum>(serviceMethod);

            var subMethod = XMLHelper.GetXmlAttribute(node, "subMethod");
            service.SubMethod = EnumHelper.TryParseEnum<SubMethodEnum>(subMethod);

            service.Arguments = XMLHelper.GetXmlAttribute(node, "argus");
            service.Expression = XMLHelper.GetXmlAttribute(node, "expression");

            if (service.Method == ServiceMethodEnum.CSharpLibrary)
            {
                var methodInfoNode = node.SelectSingleNode("MethodInfo");
                if (methodInfoNode != null)
                {
                    var methodInfo = service.MethodInfo = new MethodInfo();
                    methodInfo.AssemblyFullName = XMLHelper.GetXmlAttribute(methodInfoNode, "assemblyFullName");
                    methodInfo.TypeFullName = XMLHelper.GetXmlAttribute(methodInfoNode, "typeFullName");
                    //method.ConstructorParameters = XMLHelper.GetXmlAttribute(methodNode, "constructorParameters");
                    methodInfo.MethodName = XMLHelper.GetXmlAttribute(methodInfoNode, "methodName");
                    //method.MethodParameters = XMLHelper.GetXmlAttribute(methodNode, "methodParameters");
                }
            }
            return service;
        }

        /// <summary>
        /// 转换AI Service实体
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private AiServiceDetail ConvertXmlAIServiceNodeToAIServiceEntity(XmlNode node)
        {
            var aIServiceDetail = new AiServiceDetail();
            var configUUID = XMLHelper.GetXmlAttribute(node, "configUUID");
            aIServiceDetail.ConfigUUID = configUUID;

            var aiServiceType = XMLHelper.GetXmlAttribute(node, "type");
            aIServiceDetail.AIServiceType = EnumHelper.TryParseEnum<AiServiceTypeEnum>(aiServiceType);

            var toolSetName = XMLHelper.GetXmlAttribute(node, "toolSetName");
            if (!string.IsNullOrWhiteSpace(toolSetName))
                aIServiceDetail.ToolSetName = toolSetName;

            return aIServiceDetail;
        }

        /// <summary>
        /// 转换脚本任务节点
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private ScriptDetail ConvertXmlScriptNodeToScriptEntity(XmlNode node)
        {
            ScriptDetail script = new ScriptDetail();

            var scriptMethod = XMLHelper.GetXmlAttribute(node, "method");
            script.Method = EnumHelper.TryParseEnum<ScriptMethodEnum>(scriptMethod);

            script.Arguments = XMLHelper.GetXmlAttribute(node, "argus");
            script.ScriptText = node.InnerText;

            return script;
        }

        /// <summary>
        /// 转换Partaker节点
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private Partaker ConvertXmlPerformerNodeToPartakerEntity(XmlNode node)
        {
            Partaker partaker = new Partaker();
            var type = XMLHelper.GetXmlAttribute(node, "outerType");
            partaker.OuterType = type;
            partaker.OuterId = XMLHelper.GetXmlAttribute(node, "outerId");
            partaker.Name = XMLHelper.GetXmlAttribute(node, "name");
            partaker.OuterCode = XMLHelper.GetXmlAttribute(node, "outerCode");

            return partaker;
        }

        /// <summary>
        /// 转换Boundary节点
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private Boundary ConvertXmlBoundaryNodeToBoundaryEntity(XmlNode node)
        {
            Boundary boundary = new Boundary();
            var eventType = XMLHelper.GetXmlAttribute(node, "event");
            boundary.EventTriggerType = EnumHelper.TryParseEnum<EventTriggerEnum>(eventType);

            if (boundary.EventTriggerType == EventTriggerEnum.Timer)
            {
                boundary.Expression = XMLHelper.GetXmlAttribute(node, "expression");
            }
            return boundary;
        }

        /// <summary>
        /// 转换Section节点
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private SectionDetail ConvertXmlSectionNodeToSectionEntity(XmlNode node)
        {
            SectionDetail section = new SectionDetail();
            section.Name = XMLHelper.GetXmlAttribute(node, "name");
            section.Value = node.InnerText;

            return section;
        }

        /// <summary>
        /// 转换Partaker节点
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        private Partaker ConvertXmlNotificationNodeToPartakerEntity(XmlNode node)
        {
            Partaker partaker = new Partaker();
            var type = XMLHelper.GetXmlAttribute(node, "outerType");
            partaker.OuterType = type;
            partaker.OuterId = XMLHelper.GetXmlAttribute(node, "outerId");
            partaker.Name = XMLHelper.GetXmlAttribute(node, "name");
            partaker.OuterCode = XMLHelper.GetXmlAttribute(node, "outerCode");

            return partaker;
        }
        #endregion
    }
}
