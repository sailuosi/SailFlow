using System;
using System.Collections.Generic;
using System.Text;

namespace sailflow.hub.Logging
{
    /// <summary>
    /// 日志服务契约：宿主可替换落点（表/文件/外部 Logger）。
    /// </summary>
    public interface ILogService
    {
        /// <summary>记录一条日志实体。</summary>
        void Record(object logEntity);
    }
}
