using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 通用响应结果：状态、消息、新建标识与附加数据。
    /// </summary>
    public class ResponseResult
    {
        /// <summary>
        /// 状态：0 默认，1 成功，-1 失败。
        /// </summary>
        public int Status
        {
            get;
            set;
        }

        /// <summary>
        /// 提示信息。
        /// </summary>
        public string Message
        {
            get;
            set;
        }

        /// <summary>
        /// 新建记录的标识。
        /// </summary>
        public dynamic NewId
        {
            get;
            set;
        }

        /// <summary>
        /// 附加数据。
        /// </summary>
        public object ExtraData
        {
            get;
            set;
        }

        /// <summary>
        /// 默认结果（状态 0）。
        /// </summary>
        public static ResponseResult Default(string message = null)
        {
            var result = new ResponseResult();
            result.Status = 0;
            result.Message = message;

            return result;
        }

        /// <summary>
        /// 成功结果（状态 1）。
        /// </summary>
        public static ResponseResult Success(string message = null)
        {
            var result = new ResponseResult();
            result.Status = 1;
            result.Message = message;

            return result;
        }

        /// <summary>
        /// 成功结果，并带上新建标识。
        /// </summary>
        public static ResponseResult Success(dynamic newId, string message = null)
        {
            var result = new ResponseResult();
            result.NewId = newId;
            result.Status = 1;
            result.Message = message;

            return result;
        }

        /// <summary>
        /// 失败结果（状态 -1）。
        /// </summary>
        public static ResponseResult Error(string errorMessage)
        {
            var result = new ResponseResult();
            result.Status = -1;
            result.Message = errorMessage;
            return result;
        }
    }

    /// <summary>
    /// 带实体的响应结果。
    /// </summary>
    public class ResponseResult<T> where T : class
    {
        /// <summary>
        /// 状态：0 默认，1 成功，-1 失败。
        /// </summary>
        public int Status
        {
            get;
            set;
        }

        /// <summary>
        /// 提示信息。
        /// </summary>
        public string Message
        {
            get;
            set;
        }

        /// <summary>
        /// 新建记录的标识。
        /// </summary>
        public dynamic NewId
        {
            get;
            set;
        }

        /// <summary>
        /// 实体数据。
        /// </summary>
        public T Entity
        {
            get;
            set;
        }

        /// <summary>
        /// 总页数。
        /// </summary>
        public int TotalPages
        {
            get;
            set;
        }

        /// <summary>
        /// 总行数。
        /// </summary>
        public int TotalRowsCount
        {
            get;
            set;
        }

        /// <summary>
        /// 默认结果（状态 0，实体为空）。
        /// </summary>
        public static ResponseResult<T> Default()
        {
            var result = new ResponseResult<T>();
            result.Entity = null;
            result.Status = 0;
            result.Message = string.Empty;

            return result;
        }

        /// <summary>
        /// 成功结果，并带上实体。
        /// </summary>
        public static ResponseResult<T> Success(T t, string message = null)
        {
            var result = new ResponseResult<T>();
            result.Entity = t;
            result.Status = 1;
            result.Message = message;

            return result;
        }

        /// <summary>
        /// 成功结果，并带上新建标识。
        /// </summary>
        public static ResponseResult<T> Success(string newId, string message = null)
        {
            var result = new ResponseResult<T>();
            result.NewId = newId;
            result.Status = 1;
            result.Message = message;
            return result;
        }
        /// <summary>
        /// 失败结果（状态 -1，实体为空）。
        /// </summary>
        public static ResponseResult<T> Error(string message = null)
        {
            var result = new ResponseResult<T>();
            result.Entity = null;
            result.Status = -1;
            result.Message = message;

            return result;
        }
    }
}
