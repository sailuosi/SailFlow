using System;

namespace sailflow.run{
    /// <summary>
    /// Func 委托的返回值包装：允许显式指定输出变量名，避免依赖引擎内部的默认约定。
    /// </summary>
    /// <example>
    /// <code>
    /// reg.Register("CalcAmount", (IEventService svc) =>
    /// {
    ///     var total = 100.5;
    ///     return new ServiceTaskResult("OrderTotal", total);  // 写入 OrderTotal，而非 ServiceResult
    /// });
    /// </code>
    /// </example>
    public class ServiceTaskResult
    {
        /// <summary>
        /// 写入的变量名。
        /// </summary>
        public string VariableName { get; }

        /// <summary>
        /// 要写入的值。
        /// </summary>
        public object Value { get; }

        /// <summary>
        /// 创建带显式变量名的结果。
        /// </summary>
        /// <param name="variableName">结果要写入的变量名（例如 "OrderTotal"）。</param>
        /// <param name="value">要写入的值。</param>
        public ServiceTaskResult(string variableName, object value)
        {
            VariableName = variableName ?? throw new ArgumentNullException(nameof(variableName));
            Value = value;
        }
    }
}
