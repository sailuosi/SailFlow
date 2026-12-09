using System;

namespace sailflow.log
{
    /// <summary>无操作运行时日志（测试或显式关闭）。</summary>
    public sealed class NullSailLogger : ISailLogger
    {
        /// <summary>
        /// Instance。
        /// </summary>
        public static readonly NullSailLogger Instance = new NullSailLogger();

        /// <summary>
        /// IsEnabled。
        /// </summary>
        public bool IsEnabled(SailLogLevel level) => false;

        /// <summary>
        /// Trace。
        /// </summary>
        public void Trace(string category, string message) { }
        /// <summary>
        /// Debug。
        /// </summary>
        public void Debug(string category, string message) { }
        /// <summary>
        /// Message。
        /// </summary>
        public void Message(string category, string message) { }
        /// <summary>
        /// Warning。
        /// </summary>
        public void Warning(string category, string message) { }
        /// <summary>
        /// Error。
        /// </summary>
        public void Error(string category, string message) { }
        /// <summary>
        /// Error。
        /// </summary>
        public void Error(string category, string message, Exception ex) { }

        /// <summary>
        /// Debug。
        /// </summary>
        public void Debug(string category, string format, params object[] args) { }
        /// <summary>
        /// Message。
        /// </summary>
        public void Message(string category, string format, params object[] args) { }
        /// <summary>
        /// Warning。
        /// </summary>
        public void Warning(string category, string format, params object[] args) { }
        /// <summary>
        /// Error。
        /// </summary>
        public void Error(string category, Exception ex, string format, params object[] args) { }
    }
}
