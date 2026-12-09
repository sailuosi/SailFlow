using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.xml;

namespace sailflow.lanes
{
    /// <summary>BPMN Script 方法处理器注册表：按 <see cref="ScriptMethodEnum"/> 查找。</summary>
    public sealed class ScriptMethodRegistry
    {
        private readonly Dictionary<ScriptMethodEnum, IScriptMethodHandler> _handlers = new();

        /// <summary>
        /// Methods。
        /// </summary>
        public IReadOnlyCollection<ScriptMethodEnum> Methods => _handlers.Keys.ToList();

        /// <summary>
        /// Register。
        /// </summary>
        public ScriptMethodRegistry Register(IScriptMethodHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (handler.Method == ScriptMethodEnum.None)
                throw new ArgumentException("IScriptMethodHandler.Method cannot be None.", nameof(handler));
            _handlers[handler.Method] = handler;
            return this;
        }

        /// <summary>
        /// TryGet。
        /// </summary>
        public bool TryGet(ScriptMethodEnum method, out IScriptMethodHandler handler)
            => _handlers.TryGetValue(method, out handler);

        /// <summary>
        /// GetRequired。
        /// </summary>
        public IScriptMethodHandler GetRequired(ScriptMethodEnum method)
        {
            if (TryGet(method, out var handler))
                return handler;

            var known = _handlers.Count == 0
                ? "(none registered)"
                : string.Join(", ", _handlers.Keys.OrderBy(x => (int)x));
            throw new InvalidOperationException(
                "No script method handler registered for \"" + method + "\". Registered: " + known +
                ". Call UseBizAction() / addScriptMethod(...) for extensions (e.g. Python).");
        }
    }
}
