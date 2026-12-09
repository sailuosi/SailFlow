using sailflow.result;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.result
{
    /// <summary>
    /// 数据管理类操作结果（定义维护、归档等非流转命令）：状态 + 消息。
    /// </summary>
    public class WfDataManagedResult
    {
        /// <summary>结果说明或错误消息。</summary>
        public string Message { get; set; }
        /// <summary>结果状态。</summary>
        public WfDataManagedStatusEnum Status { get; set; }

        /// <summary>
        /// 初始化 WfDataManagedResult 的新实例。
        /// </summary>
        public WfDataManagedResult()
        {
            Status = WfDataManagedStatusEnum.Default;
            Message = string.Empty;
        }

        /// <summary>缺省结果（未判定）。</summary>
        public static WfDataManagedResult Default()
        {
            return new WfDataManagedResult();
        }

        /// <summary>成功。</summary>
        public static WfDataManagedResult Success()
        {
            var result = new WfDataManagedResult();
            result.Status = WfDataManagedStatusEnum.Success;
            return result;
        }

        /// <summary>业务失败（带错误消息）。</summary>
        public static WfDataManagedResult Failed(string errorMessage)
        {
            var result = new WfDataManagedResult();
            result.Status = WfDataManagedStatusEnum.Failed;
            result.Message = errorMessage;
            return result;
        }

        /// <summary>异常失败（带异常消息）。</summary>
        public static WfDataManagedResult Exception(string exceptionMessage)
        {
            var result = new WfDataManagedResult();
            result.Status = WfDataManagedStatusEnum.Exception;
            result.Message = exceptionMessage;
            return result;
        }
    }
}
