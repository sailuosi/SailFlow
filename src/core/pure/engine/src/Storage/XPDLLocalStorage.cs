using System;
using System.IO;
using System.Xml;
using sailflow.data;

namespace sailflow.xml
{
    /// <summary>
    /// Process definition file storage (local path from registered <c>SailConfig.WorkflowFileServer</c>).
    /// </summary>
    public class XPDLLocalStorage : IXPDLStorage
    {
        private readonly string _serverPath;

        /// <summary>
        /// 初始化 XPDLLocalStorage 的新实例。
        /// </summary>
        public XPDLLocalStorage(string workflowFileServer)
        {
            _serverPath = workflowFileServer
                ?? throw new ArgumentNullException(nameof(workflowFileServer));
        }

        /// <summary>
        /// Read。
        /// </summary>
        public XmlDocument Read(ProcessEntity entity)
        {
            string physicalFileName = string.Format("{0}\\{1}", _serverPath, entity.XmlFilePath);

            if (!File.Exists(physicalFileName))
            {
                throw new ApplicationException(
                    string.Format("Process Xml File Path:{0}", physicalFileName)
                );
            }

            var xmlDoc = new XmlDocument();
            xmlDoc.Load(physicalFileName);
            return xmlDoc;
        }

        /// <summary>
        /// Save。
        /// </summary>
        public void Save(string filePath, XmlDocument xmlDoc)
        {
            var physicalFileName = string.Format("{0}\\{1}", _serverPath, filePath);
            var path = Path.GetDirectoryName(physicalFileName);

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            xmlDoc.Save(physicalFileName);
        }
    }
}
