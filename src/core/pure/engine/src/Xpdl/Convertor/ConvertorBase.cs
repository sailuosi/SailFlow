using System;
using System.Xml;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.xml
{
    /// <summary>
    /// 转换器基类
    /// </summary>
    public abstract class ConvertorBase : IConvert
    {
        #region Property and Constructor
        /// <summary>
        /// ConvertElementDetail。
        /// </summary>
        abstract public Activity ConvertElementDetail(Activity entity);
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

        /// <summary>
        /// 初始化 ConvertorBase 的新实例。
        /// </summary>
        public ConvertorBase(XmlNode node, XmlNamespaceManager xnmgr)
        {
            xmlNode = node;
            xmlNamespaceManager = xnmgr;
        }
        #endregion

        /// <summary>
        /// 转换
        /// </summary>
        /// <returns></returns>
        public Activity Convert()
        {
            var activity = new Activity();
            if (XMLNode == null || XMLNamespaceManager == null || activity == null)
                throw new ArgumentNullException("Argument can't be null when converting xmlnode to activity entity");
            var convertorBuilder = new ConvertorBuilder(XMLNode, XMLNamespaceManager, activity);
            convertorBuilder.ConvertGeneral()
                .ConvertPartakers()
                .ConvertAssigneeConfig()
                .ConvertNodePolicyReject()
                .ConvertOpinionPolicy()
                .ConvertActions()
                .ConvertSections()
                .ConvertServices()
                .ConvertAIServices()
                .ConvertScripts()
                .ConvertBoundires()
                .ConvertRuleConfigs()
                .ConvertVariables()
                .ConvertNotifications();

            ConvertElementDetail(activity);
            convertorBuilder.ApplyLegacyCompleteOrderToLeaveParams();
            return activity;
        }
    }
}
