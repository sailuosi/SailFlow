using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.hosting;

namespace sailflow.hooks
{
    /// <summary>
    /// Client 级 Gate / Hook / Notifier 注册表；同名后注册覆盖并 Warning。
    /// </summary>
    public sealed class FlowCapabilityRegistry
    {
        private readonly Dictionary<string, GateRegistration> _gates = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HookRegistration> _hooks = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, NotifierRegistration> _notifiers = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, TasksNotifierRegistration> _tasksNotifiers =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, BatchNotifierRegistration> _batchNotifiers =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CopytoNotifierRegistration> _copytoNotifiers =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ProcessInstanceCreateHookRegistration> _createHooks =
            new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 获取或设置 Client。
        /// </summary>
        public SailClient Client { get; }

        /// <summary>
        /// 初始化 FlowCapabilityRegistry 的新实例。
        /// </summary>
        public FlowCapabilityRegistry(SailClient client)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary>
        /// Gates。
        /// </summary>
        public IReadOnlyCollection<GateRegistration> Gates => _gates.Values.OrderBy(g => g.Order).ToList();
        /// <summary>
        /// Hooks。
        /// </summary>
        public IReadOnlyCollection<HookRegistration> Hooks => _hooks.Values.OrderBy(h => h.Order).ToList();
        /// <summary>
        /// Notifiers。
        /// </summary>
        public IReadOnlyCollection<NotifierRegistration> Notifiers => _notifiers.Values.OrderBy(n => n.Order).ToList();

        /// <summary>动作批 Notifiers（含由单条 <see cref="ITaskNotifier"/> 适配的注册）。</summary>
        public IReadOnlyCollection<TasksNotifierRegistration> TasksNotifiers =>
            _tasksNotifiers.Values.OrderBy(n => n.Order).ToList();

        /// <summary>批档 Notifiers（Client 池；与 <see cref="Notifiers"/> 分簿）。</summary>
        public IReadOnlyCollection<BatchNotifierRegistration> BatchNotifiers =>
            _batchNotifiers.Values.OrderBy(n => n.Order).ToList();

        /// <summary>
        /// 获取或设置 CopytoNotifiers。
        /// </summary>
        public IReadOnlyCollection<CopytoNotifierRegistration> CopytoNotifiers =>
            _copytoNotifiers.Values.OrderBy(n => n.Order).ToList();
        /// <summary>
        /// 获取或设置 ProcessInstanceCreateHooks。
        /// </summary>
        public IReadOnlyCollection<ProcessInstanceCreateHookRegistration> ProcessInstanceCreateHooks =>
            _createHooks.Values.OrderBy(h => h.Order).ToList();

        /// <summary>
        /// RegisterGate。
        /// </summary>
        public void RegisterGate(IFlowGate gate, HookRegistrationOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(gate);
            RegisterGate(BuildGateRegistration(gate, options ?? new HookRegistrationOptions()));
        }

        /// <summary>
        /// RegisterGate。
        /// </summary>
        public void RegisterGate(GateRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("Gate Name is required.", nameof(registration));

            if (_gates.ContainsKey(registration.Name))
                TraceWarning($"Gate '{registration.Name}' overwritten by a later registration.");

            _gates[registration.Name] = registration;
        }

        /// <summary>
        /// RegisterHook。
        /// </summary>
        public void RegisterHook(IFlowHook hook, HookRegistrationOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(hook);
            RegisterHook(BuildHookRegistration(hook, options ?? new HookRegistrationOptions()));
        }

        /// <summary>
        /// RegisterHook。
        /// </summary>
        public void RegisterHook(HookRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("Hook Name is required.", nameof(registration));

            if (_hooks.ContainsKey(registration.Name))
                TraceWarning($"Hook '{registration.Name}' overwritten by a later registration.");

            _hooks[registration.Name] = registration;
        }

        /// <summary>
        /// RegisterNotifier。
        /// </summary>
        public void RegisterNotifier(ITaskNotifier notifier, HookRegistrationOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(notifier);
            RegisterNotifier(BuildNotifierRegistration(notifier, options ?? new HookRegistrationOptions()));
        }

        /// <summary>
        /// RegisterNotifier。
        /// </summary>
        public void RegisterNotifier(NotifierRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("Notifier Name is required.", nameof(registration));

            if (_notifiers.ContainsKey(registration.Name))
                TraceWarning($"Notifier '{registration.Name}' overwritten by a later registration.");

            if (_batchNotifiers.ContainsKey(registration.Name))
                TraceWarning(
                    $"Notifier '{registration.Name}' also registered as batch (AddNotifys); prefer one track (C4).");

            if (_tasksNotifiers.TryGetValue(registration.Name, out var existingTasks)
                && existingTasks.SingleHandler == null)
                TraceWarning(
                    $"Notifier '{registration.Name}' also registered as ITasksNotifier; prefer one track.");

            _notifiers[registration.Name] = registration;
            RegisterTasksNotifier(BuildAdaptedTasksNotifierRegistration(registration));
        }

        /// <summary>注册动作批 Notifier（同事务收集，提交前写 Outbox）。</summary>
        public void RegisterTasksNotifier(ITasksNotifier notifier, HookRegistrationOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(notifier);
            RegisterTasksNotifier(BuildTasksNotifierRegistration(notifier, options ?? new HookRegistrationOptions()));
        }

        /// <summary>注册动作批 Notifier。</summary>
        public void RegisterTasksNotifier(TasksNotifierRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("TasksNotifier Name is required.", nameof(registration));

            if (_tasksNotifiers.ContainsKey(registration.Name))
                TraceWarning($"TasksNotifier '{registration.Name}' overwritten by a later registration.");

            if (registration.SingleHandler == null && _notifiers.ContainsKey(registration.Name))
                TraceWarning(
                    $"TasksNotifier '{registration.Name}' also registered as single Notifier; prefer one track.");

            if (_batchNotifiers.ContainsKey(registration.Name))
                TraceWarning(
                    $"TasksNotifier '{registration.Name}' also registered as batch (AddNotifys); prefer one track (C4).");

            _tasksNotifiers[registration.Name] = registration;
        }

        /// <summary>注册批档 Notifier（提交后入 Client 池）。</summary>
        public void RegisterBatchNotifier(ITaskNotifys notifier, NotifyBatchOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(notifier);
            RegisterBatchNotifier(BuildBatchNotifierRegistration(notifier, options ?? new NotifyBatchOptions()));
        }

        /// <summary>注册批档 Notifier。</summary>
        public void RegisterBatchNotifier(BatchNotifierRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("BatchNotifier Name is required.", nameof(registration));

            if (_batchNotifiers.ContainsKey(registration.Name))
                TraceWarning($"BatchNotifier '{registration.Name}' overwritten by a later registration.");

            if (_notifiers.ContainsKey(registration.Name))
                TraceWarning(
                    $"BatchNotifier '{registration.Name}' also registered as single Notifier; prefer one track (C4).");

            _batchNotifiers[registration.Name] = registration;
            Client.NotifyBatchPool.EnsureLane(registration);
        }

        /// <summary>
        /// RegisterCopytoNotifier。
        /// </summary>
        public void RegisterCopytoNotifier(ICopytoNotifier notifier, HookRegistrationOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(notifier);
            RegisterCopytoNotifier(BuildCopytoNotifierRegistration(notifier, options ?? new HookRegistrationOptions()));
        }

        /// <summary>
        /// RegisterCopytoNotifier。
        /// </summary>
        public void RegisterCopytoNotifier(CopytoNotifierRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("CopytoNotifier Name is required.", nameof(registration));

            if (_copytoNotifiers.ContainsKey(registration.Name))
                TraceWarning($"CopytoNotifier '{registration.Name}' overwritten by a later registration.");

            _copytoNotifiers[registration.Name] = registration;
        }

        /// <summary>
        /// RegisterProcessInstanceCreateHook。
        /// </summary>
        public void RegisterProcessInstanceCreateHook(
            IProcessInstanceCreateHook hook,
            HookRegistrationOptions options = null)
        {
            ArgumentNullException.ThrowIfNull(hook);
            RegisterProcessInstanceCreateHook(
                BuildCreateHookRegistration(hook, options ?? new HookRegistrationOptions()));
        }

        /// <summary>
        /// RegisterProcessInstanceCreateHook。
        /// </summary>
        public void RegisterProcessInstanceCreateHook(ProcessInstanceCreateHookRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (string.IsNullOrWhiteSpace(registration.Name))
                throw new ArgumentException("ProcessInstanceCreateHook Name is required.", nameof(registration));

            if (_createHooks.ContainsKey(registration.Name))
                TraceWarning($"ProcessInstanceCreateHook '{registration.Name}' overwritten by a later registration.");

            _createHooks[registration.Name] = registration;
        }

        internal static GateRegistration BuildGateRegistration(IFlowGate gate, HookRegistrationOptions o) =>
            new()
            {
                Name = gate.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, gate.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                ActivityCodes = o.ActivityCodes,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                Handler = gate,
            };

        internal static HookRegistration BuildHookRegistration(IFlowHook hook, HookRegistrationOptions o) =>
            new()
            {
                Name = hook.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, hook.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                ActivityCodes = o.ActivityCodes,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                Events = o.Events,
                Mode = o.Mode,
                Handler = hook,
                TimeoutMs = o.TimeoutMs,
            };

        internal static NotifierRegistration BuildNotifierRegistration(ITaskNotifier notifier, HookRegistrationOptions o) =>
            new()
            {
                Name = notifier.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, notifier.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                ActivityCodes = o.ActivityCodes,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                TaskKinds = o.TaskKinds,
                Mode = o.Mode == HookMode.Sync ? HookMode.AsyncOutbox : o.Mode,
                Handler = notifier,
                InProcessThrottle = o.InProcessThrottle,
            };

        internal static TasksNotifierRegistration BuildTasksNotifierRegistration(
            ITasksNotifier notifier,
            HookRegistrationOptions o) =>
            new()
            {
                Name = notifier.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, notifier.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                ActivityCodes = o.ActivityCodes,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                TaskKinds = o.TaskKinds,
                Mode = o.Mode == HookMode.Sync ? HookMode.AsyncOutbox : o.Mode,
                Handler = notifier,
                InProcessThrottle = o.InProcessThrottle,
            };

        internal static TasksNotifierRegistration BuildAdaptedTasksNotifierRegistration(NotifierRegistration single) =>
            new()
            {
                Name = single.Name,
                Title = single.Title,
                Order = single.Order,
                Match = single.Match,
                ProcessCodes = single.ProcessCodes,
                ProcessIds = single.ProcessIds,
                ActivityCodes = single.ActivityCodes,
                BizChannels = single.BizChannels,
                BizTypes = single.BizTypes,
                GroupCodes = single.GroupCodes,
                AppTypes = single.AppTypes,
                TaskKinds = single.TaskKinds,
                Mode = single.Mode,
                Handler = new SingleTaskNotifierAdapter(single.Handler),
                InProcessThrottle = single.InProcessThrottle,
                SingleHandler = single.Handler,
            };

        internal static BatchNotifierRegistration BuildBatchNotifierRegistration(
            ITaskNotifys notifier,
            NotifyBatchOptions o)
        {
            o ??= new NotifyBatchOptions();
            o.Normalized();
            return new BatchNotifierRegistration
            {
                Name = notifier.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, notifier.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                ActivityCodes = o.ActivityCodes,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                TaskKinds = o.TaskKinds,
                Handler = notifier,
                Options = o,
            };
        }

        internal static CopytoNotifierRegistration BuildCopytoNotifierRegistration(
            ICopytoNotifier notifier,
            HookRegistrationOptions o) =>
            new()
            {
                Name = notifier.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, notifier.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                CopytoKinds = o.CopytoKinds,
                Mode = o.Mode == HookMode.Sync ? HookMode.AsyncOutbox : o.Mode,
                Handler = notifier,
            };

        internal static ProcessInstanceCreateHookRegistration BuildCreateHookRegistration(
            IProcessInstanceCreateHook hook,
            HookRegistrationOptions o) =>
            new()
            {
                Name = hook.Name,
                Title = CapabilityPluginNames.ResolveTitle(o.Title, hook.Title),
                Order = o.Order,
                Match = o.Match,
                ProcessCodes = o.ProcessCodes,
                ProcessIds = o.ProcessIds,
                BizChannels = o.BizChannels,
                BizTypes = o.BizTypes,
                GroupCodes = o.GroupCodes,
                AppTypes = o.AppTypes,
                Handler = hook,
                TimeoutMs = o.TimeoutMs,
            };

        private void TraceWarning(string message) =>
            Client.Log?.Warning("capability-registry", message);
    }
}
