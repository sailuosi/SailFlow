using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.xml;

namespace sailflow.lanes
{
    /// <summary>BPMN Action 方法处理器注册表：按 <see cref="ActionMethodEnum"/> 查找。</summary>
    public sealed class ActionMethodRegistry
    {
        private readonly Dictionary<ActionMethodEnum, IActionMethodHandler> _handlers = new();

        /// <summary>
        /// Methods。
        /// </summary>
        public IReadOnlyCollection<ActionMethodEnum> Methods => _handlers.Keys.ToList();

        /// <summary>
        /// Register。
        /// </summary>
        public ActionMethodRegistry Register(IActionMethodHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (handler.Method == ActionMethodEnum.None)
                throw new ArgumentException("IActionMethodHandler.Method cannot be None.", nameof(handler));
            _handlers[handler.Method] = handler;
            return this;
        }

        /// <summary>
        /// TryGet。
        /// </summary>
        public bool TryGet(ActionMethodEnum method, out IActionMethodHandler handler)
            => _handlers.TryGetValue(method, out handler);

        /// <summary>
        /// GetRequired。
        /// </summary>
        public IActionMethodHandler GetRequired(ActionMethodEnum method)
        {
            if (TryGet(method, out var handler))
                return handler;

            var known = _handlers.Count == 0
                ? "(none registered)"
                : string.Join(", ", _handlers.Keys.OrderBy(x => (int)x));
            throw new InvalidOperationException(
                "No action method handler registered for \"" + method + "\". Registered: " + known +
                ". Call UseBizAction() / addActionMethod(...) for extensions (e.g. Python).");
        }
    }
}
