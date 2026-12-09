using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using System;
using System.Collections.Generic;

namespace sailflow.run{
    /// <summary>
    /// 自动执行时的事件服务适配器：仅从 AutoExecutionContext.Variables 解析变量。
    /// </summary>
    internal sealed class AutoRunEventServiceAdapter : IEventService
    {
        private readonly AutoExecutionContext _context;

        public AutoRunEventServiceAdapter(AutoExecutionContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            Sail = context.Sail
                ?? throw new ArgumentException("AutoExecutionContext.Sail is required.", nameof(context));
        }

        public SailClient Sail { get; }

        /// <summary>供规则入参物化使用的非持久变量袋（与 RuleExecutor 同程序集）。</summary>
        internal IDictionary<string, string> VariablesSnapshot => _context?.Variables;

        public string GetProcessInstanceId() => null;

        public SQLBuilder GetKit() => null;

        public string GetVariable(ProcessVariableScopeEnum variableType, string name)
        {
            return GetVariableByScopePriority(name);
        }

        public string GetVariableByScopePriority(string name)
        {
            if (_context?.Variables == null || string.IsNullOrWhiteSpace(name))
                return string.Empty;
            return _context.Variables.TryGetValue(name.Trim(), out var v) ? (v ?? string.Empty) : string.Empty;
        }

        public void SaveVariable(ProcessVariableScopeEnum variableType, string name, string value)
        {
            if (_context?.Variables != null && !string.IsNullOrWhiteSpace(name))
                _context.Variables[name.Trim()] = value ?? string.Empty;
        }

        public string GetCondition(string name) => string.Empty;

        public void SetCondition(string name, string value) { }

        public T GetInstance<T>(string id) where T : class => null;
    }
}
