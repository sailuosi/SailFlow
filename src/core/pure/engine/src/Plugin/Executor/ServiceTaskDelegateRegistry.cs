using System;
using System.Collections.Concurrent;
using sailflow.events;

namespace sailflow.run{
    /// <summary>
    /// ServiceTask 本地方法注册表（对齐 BPMN2 ##DelegateExpression 语义）：按键绑定 Action/Func。
    /// </summary>
    public interface IServiceTaskDelegateRegistry
    {
        /// <summary>
        /// 当 Func 返回普通 object（非 <see cref="ServiceTaskResult"/>）时，引擎写入的默认变量名。
        /// 调用方应用此常量读取，避免硬编码。
        /// </summary>
        string DefaultResultVariableName { get; }

        /// <summary>注册无返回值的委托。</summary>
        void Register(string key, Action<IEventService> action);

        /// <summary>
        /// 注册有返回值的委托：若返回 <see cref="ServiceTaskResult"/> 则按其 VariableName 落变量，
        /// 否则写入 <see cref="DefaultResultVariableName"/>。
        /// </summary>
        void Register(string key, Func<IEventService, object> func);

        /// <summary>按键解析已注册委托。</summary>
        bool TryResolve(string key, out Delegate resolved);

        /// <summary>按键取消注册。</summary>
        bool Unregister(string key);
    }

    /// <summary>线程安全的默认委托注册表实现。</summary>
    public class ServiceTaskDelegateRegistry : IServiceTaskDelegateRegistry
    {
        /// <summary>
        /// Func 返回普通 object 时的默认变量名；读取结果时请使用此常量，避免硬编码。
        /// </summary>
        public const string DefaultResultVariableName = "ServiceResult";

        string IServiceTaskDelegateRegistry.DefaultResultVariableName => DefaultResultVariableName;

        private readonly ConcurrentDictionary<string, Delegate> _delegates =
            new ConcurrentDictionary<string, Delegate>(StringComparer.OrdinalIgnoreCase);

        /// <summary>进程级全局注册表（流程级绑定时可复用）。</summary>
        public static readonly ServiceTaskDelegateRegistry Global = new ServiceTaskDelegateRegistry();

        /// <inheritdoc />
        public void Register(string key, Action<IEventService> d)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentNullException(nameof(key));
            _delegates[key] = d ?? throw new ArgumentNullException(nameof(d));
        }

        /// <inheritdoc />
        public void Register(string key, Func<IEventService, object> d)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentNullException(nameof(key));
            _delegates[key] = d ?? throw new ArgumentNullException(nameof(d));
        }

        /// <inheritdoc />
        public bool TryResolve(string key, out Delegate d)
        {
            d = null;
            if (string.IsNullOrWhiteSpace(key)) return false;
            return _delegates.TryGetValue(key, out d);
        }

        /// <inheritdoc />
        public bool Unregister(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            return _delegates.TryRemove(key, out _);
        }
    }
}
