using System;

namespace sailflow.log
{
    /// <summary>
    /// 运行时诊断日志契约（Gate / Hook / Notifier 等）。非 <see cref="IEngineLogSink"/> 落库通道。
    /// </summary>
    public interface ISailLogger
    {
        /// <summary>该级别是否达到最小级别阈值。</summary>
        bool IsEnabled(SailLogLevel level);

        /// <summary>记录 Trace。</summary>
        void Trace(string category, string message);
        /// <summary>记录 Debug。</summary>
        void Debug(string category, string message);
        /// <summary>记录正常进度消息。</summary>
        void Message(string category, string message);
        /// <summary>记录警告。</summary>
        void Warning(string category, string message);
        /// <summary>记录错误。</summary>
        void Error(string category, string message);
        /// <summary>记录错误并附带异常。</summary>
        void Error(string category, string message, Exception ex);

        /// <summary>按格式串记录 Debug。</summary>
        void Debug(string category, string format, params object[] args);
        /// <summary>按格式串记录正常进度消息。</summary>
        void Message(string category, string format, params object[] args);
        /// <summary>按格式串记录警告。</summary>
        void Warning(string category, string format, params object[] args);
        /// <summary>按格式串记录错误并附带异常。</summary>
        void Error(string category, Exception ex, string format, params object[] args);
    }
}
