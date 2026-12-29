using sailflow.xml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 网关转换器
    /// </summary>
    internal class GatewayConvertor : ConvertorBase, IConvert
    {
        public GatewayConvertor(XmlNode node, XmlNamespaceManager xnpmgr) : base(node, xnpmgr)
        {
        }

        public override Activity ConvertElementDetail(Activity entity)
        {
            var gatewayDetail = new GatewayDetail();
            var gatewayNode = base.XMLNode;

            //节点详细类型设置
            //Node detailed type setting
            var gatewatDetailNode = gatewayNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_GatewayDetail, base.XMLNamespaceManager);

            //区分Split和Join的类型
            //Distinguish between Split and Join types

            //Select sequenceflow list
            var xmlProcessNode = gatewayNode.ParentNode;
            var xmlPathIncoming = string.Format("{0}[@targetRef='{1}']", XPDLDefinition.BPMN_ElementName_SequenceFlow, entity.ActivityId);
            var xmlPathOutgoing = string.Format("{0}[@sourceRef='{1}']", XPDLDefinition.BPMN_ElementName_SequenceFlow, entity.ActivityId);
            var incomingCount = xmlProcessNode.SelectNodes(xmlPathIncoming, base.XMLNamespaceManager).Count;
            var outgoingCount = xmlProcessNode.SelectNodes(xmlPathOutgoing, base.XMLNamespaceManager).Count;

            //Select incoming and outgoing within the childnodes of the activity xml element
            //var incomingCount = gatewayNode.SelectNodes(XPDLDefinition.BPMN_StrXmlPath_Incoming, base.XMLNamespaceManager).Count;
            //var outgoingCount = gatewayNode.SelectNodes(XPDLDefinition.BPMN_StrXmlPath_Outgoing, base.XMLNamespaceManager).Count;

            if (bool.TryParse(XMLHelper.GetXmlAttribute(gatewayNode, "sf:fissionJoin"), out var fissionJoin) && fissionJoin)
            {
                if (incomingCount != 1 || outgoingCount != 1)
                    throw new WfXpdlException("裂变汇聚必须有一条入边和一条出边。");
                // 明细在前一岗等齐后，仅一条令牌经过图元。仍记录实际过图连线。
                gatewayDetail.SplitJoinType = GatewaySplitJoinTypeEnum.Split;
                gatewayDetail.DirectionType = GatewayDirectionEnum.XOrSplit;
            }
            else if (incomingCount == 1
                && outgoingCount > 1)
            {
                //Split 
                gatewayDetail.SplitJoinType = GatewaySplitJoinTypeEnum.Split;
                if (XPDLHelper.IsOrGateway(gatewayNode))
                {
                    gatewayDetail.DirectionType = GatewayDirectionEnum.OrSplit;
                    var strExtraSplitType = XMLHelper.GetXmlAttribute(gatewatDetailNode, "extraSplitType");
                    if (!string.IsNullOrEmpty(strExtraSplitType))
                    {
                        var extraSplitType = EnumHelper.TryParseEnum<GatewayDirectionEnum>(strExtraSplitType);
                        if (extraSplitType != GatewayDirectionEnum.None)
                        {
                            gatewayDetail.DirectionType = extraSplitType;
                        }
                    }
                }
                else if (XPDLHelper.IsXOrGateway(gatewayNode))
                {
                    gatewayDetail.DirectionType = GatewayDirectionEnum.XOrSplit;
                }
                else if (XPDLHelper.IsAndGateway(gatewayNode))
                {
                    gatewayDetail.DirectionType = GatewayDirectionEnum.AndSplit;
                }
                else
                {
                    throw new WfXpdlException(string.Format("GatewayConvertor:Unsupport gateway name:{0}", gatewayNode.Name));
                }
            }
            else if (outgoingCount == 1
                && incomingCount > 1)
            {
                // Join
                gatewayDetail.SplitJoinType = GatewaySplitJoinTypeEnum.Join;
                if (XPDLHelper.IsOrGateway(gatewayNode))
                {
                    gatewayDetail.DirectionType = GatewayDirectionEnum.OrJoin;
                    var strExtraJoinType = XMLHelper.GetXmlAttribute(gatewatDetailNode, "extraJoinType");
                    if (!string.IsNullOrEmpty(strExtraJoinType))
                    {
                        var extraJoinType = EnumHelper.TryParseEnum<GatewayDirectionEnum>(strExtraJoinType);
                        if (extraJoinType != GatewayDirectionEnum.None) 
                        {
                            gatewayDetail.DirectionType = extraJoinType;
                            if (extraJoinType == GatewayDirectionEnum.EOrJoin)
                            {
                                var strJoinPassType = XMLHelper.GetXmlAttribute(gatewatDetailNode, "joinPassType");
                                var joinPassType = EnumHelper.TryParseEnum<GatewayJoinPassEnum>(strJoinPassType);
                                gatewayDetail.JoinPassType = joinPassType;
                            }
                        }
                    }
                    else
                    {
                        gatewayDetail.DirectionType = GatewayDirectionEnum.OrJoin;
                    }
                }
                else if (XPDLHelper.IsXOrGateway(gatewayNode))
                {
                    gatewayDetail.DirectionType = GatewayDirectionEnum.XOrJoin;
                }
                else if (XPDLHelper.IsAndGateway(gatewayNode))
                {
                    gatewayDetail.DirectionType = GatewayDirectionEnum.AndJoin;
                }
                else
                {
                    throw new WfXpdlException(string.Format("GatewayConvertor:Unsupport gateway name:{0}", gatewayNode.Name));
                }
            }
            else if (outgoingCount == 1
                && incomingCount == 1)
            {
                //AndSplitMI and AndJoinMI
                var strExtraSplitType = XMLHelper.GetXmlAttribute(gatewatDetailNode, "extraSplitType");
                if (!string.IsNullOrEmpty(strExtraSplitType))
                {
                    var extraSplitType = EnumHelper.TryParseEnum<GatewayDirectionEnum>(strExtraSplitType);
                    gatewayDetail.DirectionType = extraSplitType;
                    gatewayDetail.SplitJoinType = GatewaySplitJoinTypeEnum.Split;
                }

                var strExtraJoinType = XMLHelper.GetXmlAttribute(gatewatDetailNode, "extraJoinType");
                if (!string.IsNullOrEmpty(strExtraJoinType))
                {
                    var extraJoinType = EnumHelper.TryParseEnum<GatewayDirectionEnum>(strExtraJoinType);
                    gatewayDetail.DirectionType = extraJoinType;
                    gatewayDetail.SplitJoinType = GatewaySplitJoinTypeEnum.Join;
                }
            }
            else
            {
                throw new WfXpdlException("GatewayCovnert:Unsupport incoming and outgoing count case");
            }
            entity.GatewayDetail = gatewayDetail;
            ConvertJoinPolicyConfig(entity, gatewayNode);

            return entity;
        }

        /// <summary>读 sf:joinActivate / sf:joinLeave（type + params）；缺省留空由运行时按方向推断。</summary>
        private void ConvertJoinPolicyConfig(Activity entity, XmlNode gatewayNode)
        {
            var activateNode = gatewayNode.SelectSingleNode(
                XPDLDefinition.Sf_StrXmlPath_JoinActivate, base.XMLNamespaceManager);
            if (activateNode != null)
            {
                entity.JoinActivateType = XMLHelper.GetXmlAttribute(activateNode, "type");
                entity.JoinActivateParams = XMLHelper.GetXmlAttribute(activateNode, "params");
            }

            var leaveNode = gatewayNode.SelectSingleNode(
                XPDLDefinition.Sf_StrXmlPath_JoinLeave, base.XMLNamespaceManager);
            if (leaveNode != null)
            {
                entity.JoinLeaveType = XMLHelper.GetXmlAttribute(leaveNode, "type");
                entity.JoinLeaveParams = XMLHelper.GetXmlAttribute(leaveNode, "params");
            }
        }
    }
}
