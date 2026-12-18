using sailflow.hosting;
using sailflow.result;

namespace sailflow.result
{
    /// <summary>
    /// <see cref="SailClient"/> 数据管理类结果工厂：消息键 → 本地化 → <see cref="WfDataManagedResult.Exception"/>。
    /// </summary>
    public static class SailClientDataManagedExtensions
    {
        /// <summary>按引擎消息键构造异常结果。</summary>
        public static WfDataManagedResult DataManageErrorAt(this SailClient sail, string key)
        {
            var messages = sail?.Messages;
            var text = messages != null
                ? messages.GetEngineMessage(key)
                : key ?? string.Empty;
            return WfDataManagedResult.Exception(text);
        }

        /// <summary>按引擎消息键构造异常结果，并附加细节（译文:detail）。</summary>
        public static WfDataManagedResult DataManageErrorAt(this SailClient sail, string key, string detail)
        {
            var messages = sail?.Messages;
            var text = messages != null
                ? messages.GetEngineMessage(key, detail)
                : string.Format("{0}:{1}", key ?? string.Empty, detail);
            return WfDataManagedResult.Exception(text);
        }
    }
}
