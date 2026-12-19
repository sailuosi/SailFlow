using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.events;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.hub.External
{
    /// <summary>
    /// In-memory <see cref="IEventService"/> for exercising samples/demos/hooks services without a real engine run.
    /// </summary>
    public sealed class MockEventService : IEventService
    {
        private readonly Dictionary<string, string> _variables = new(StringComparer.OrdinalIgnoreCase);
        private readonly string _processInstanceId;

        public MockEventService(string processInstanceId = "90001")
        {
            _processInstanceId = processInstanceId;
        }

        public MockEventService(int processInstanceId)
            : this(processInstanceId.ToString())
        {
        }

        public SailClient Sail =>
            throw new NotSupportedException("MockEventService does not host a SailClient.");

        public string GetProcessInstanceId() => _processInstanceId;

        public SQLBuilder GetKit() => null!;

        public string GetVariable(ProcessVariableScopeEnum variableType, string name) =>
            GetVariableByScopePriority(name);

        public string GetVariableByScopePriority(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            return _variables.TryGetValue(name.Trim(), out var v) ? (v ?? string.Empty) : string.Empty;
        }

        public void SaveVariable(ProcessVariableScopeEnum variableType, string name, string value)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            _variables[name.Trim()] = value ?? string.Empty;
        }

        public string GetCondition(string name) => string.Empty;

        public void SetCondition(string name, string value) { }

        public T GetInstance<T>(string id) where T : class => null!;

        public void SetVariable(string name, string value)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            _variables[name.Trim()] = value ?? string.Empty;
        }

        public IReadOnlyDictionary<string, string> Variables => _variables;
    }
}
