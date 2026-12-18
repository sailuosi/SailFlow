using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.data.HotShard;
using sailflow.log;
using sailflow.xml;
using sailflow.hub.Localize;
using sailflow.nextStep;
using sailflow.run;
using sailflow.storage;

namespace sailflow.data
{
    /// <summary>
    /// 流程运行变量（sf_proc_variable / 白名单热分表）。
    /// 终态：无事务从 Client 取 kit；有事务只用传入的同一个 kit。
    /// </summary>
    public class ProcessVariableManager : IProcessVariableManager
    {
        public ProcessVariableManager(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        protected SailClient Sail { get; }

        protected IProcessVariableStorage Storage =>
            Sail.Storages.GetRequired<IProcessVariableStorage>();

        Exception FailThrow(Exception ex, string op, string detail = null)
        {
            SailFailLog.Exception(Sail, SailLogCategories.Engine, "ProcessVariable." + op, ex, detail);
            return ex;
        }

        ISailHotShardRouter Router => Sail.HotShard;

        /// <summary>同库同事务的新 kit，避免链式 select 状态互相污染。</summary>
        public ProcessVariableEntity GetVariableById(string processId, string variableId)
            => GetVariableById(Sail.UseRunSQL(), processId, variableId);

        public ProcessVariableEntity GetVariableById(SQLBuilder kit, string processId, string variableId)
        {
            // 此处不做特殊判断，由 Router 保证返回的表有效！
            var table = Router.ResolveVariableTable(processId);
            var row = Storage.GetById(kit, table, variableId);
            if (row != null)
                return row;
            if (Router.IsSharded(processId)
                && !string.Equals(table, Router.DefaultVariableTable, StringComparison.OrdinalIgnoreCase))
                return Storage.GetById(kit, Router.DefaultVariableTable, variableId);
            return null;
        }


        public string GetVariable(
            SQLBuilder kit,
            ProcessVariableScopeEnum variableType,
            string name,
            EventContext eventContext)
        {
            if (variableType == ProcessVariableScopeEnum.Activity)
            {
                var activityVariableEntity = GetVariableByActivity(
                    kit, eventContext.ProcessInstanceId, eventContext.ActivityInstanceId, name);
                return activityVariableEntity?.Value ?? string.Empty;
            }

            var processVariableEntity = GetVariableByProcess(kit, eventContext.ProcessInstanceId, name);
            return processVariableEntity?.Value ?? string.Empty;
        }


        public string GetVariableByScopePriority(SQLBuilder kit, string name, EventContext eventContext)
        {
            var activityVariableEntity = GetVariableByActivity(
                kit, eventContext.ProcessInstanceId, eventContext.ActivityInstanceId, name);
            if (activityVariableEntity != null)
                return activityVariableEntity.Value;

            var processVariableEntity = GetVariableByProcess(kit, eventContext.ProcessInstanceId, name);
            return processVariableEntity?.Value ?? string.Empty;
        }

        public IDictionary<string, string> GetVariableByTask(
            SQLBuilder kit,
            TaskViewEntity taskView,
            IDictionary<string, string> condition)
        {
            condition ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (taskView == null)
                return condition;

            var variableList = GetVariableList(kit, taskView.ProcessInstanceId, taskView.ActivityInstanceId);
            if (variableList == null || variableList.Count == 0)
                return condition;

            foreach (var variable in variableList)
            {
                if (variable == null || string.IsNullOrEmpty(variable.Name))
                    continue;
                if (!condition.ContainsKey(variable.Name))
                    condition.Add(variable.Name, variable.Value);
            }
            return condition;
        }

        public IList<ProcessVariableEntity> GetVariableList(string processInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetVariableList(kit, processInstanceId);
        }

        public IList<ProcessVariableEntity> GetVariableList(SQLBuilder kit, string processInstanceId)
        {
            var processId = ResolveProcessId(kit, processInstanceId);
            return QueryWithFallback(kit, processId,
                table => Storage.ListByProcessInstance(kit, table, processInstanceId)?.ToList()
                         ?? new List<ProcessVariableEntity>());
        }

        public IList<ProcessVariableEntity> GetVariableList(
            SQLBuilder kit, string processInstanceId, string activityInstanceId)
        {
            var processId = ResolveProcessId(kit, processInstanceId);
            return QueryWithFallback(kit, processId,
                table => Storage.ListByActivityInstance(
                             kit, table, processInstanceId, activityInstanceId)?.ToList()
                         ?? new List<ProcessVariableEntity>());
        }

        public ProcessVariableEntity GetVariableEntity(ProcessVariableQuery query)
        {
            var kit = Sail.UseRunSQL();
            return GetVariableEntity(kit, query);
        }

        public ProcessVariableEntity GetVariableEntity(SQLBuilder kit, ProcessVariableQuery query)
            => Query(kit, query);


        private ProcessVariableEntity Query(SQLBuilder kit, ProcessVariableQuery query)
        {
            if (query.VariableSceope == ProcessVariableScopeEnum.Process)
                return GetVariableByProcess(kit, query.ProcessInstanceId, query.Name);
            if (query.VariableSceope == ProcessVariableScopeEnum.Activity)
                return GetVariableByActivity(kit, query.ProcessInstanceId, query.ActivityInstanceId, query.Name);
            return null;
        }


        public ProcessVariableEntity GetVariableByProcess(SQLBuilder kit, string processInstanceId, string name)
        {
            var processId = ResolveProcessId(kit, processInstanceId);
            return QueryWithFallback(kit, processId,
                    table => Storage.ListByProcessScopeName(kit, table, processInstanceId, name)?.ToList()
                             ?? new List<ProcessVariableEntity>())
                .FirstOrDefault();
        }


        public ProcessVariableEntity GetVariableByActivity(
            SQLBuilder kit, string processInstanceId, string activityInstanceId, string name)
        {
            var processId = ResolveProcessId(kit, processInstanceId);
            return QueryWithFallback(kit, processId,
                    table => Storage.ListByActivityScopeName(
                                 kit, table, processInstanceId, activityInstanceId, name)?.ToList()
                             ?? new List<ProcessVariableEntity>())
                .FirstOrDefault();
        }


        public IList<ProcessVariableEntity> GetVariableListByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId,
            IList<string> variableNameList)
        {
            var processId = ResolveProcessId(kit, processInstanceId);
            return QueryWithFallback(kit, processId,
                table => Storage.ListByActivityScopeNames(
                             kit, table, processInstanceId, activityInstanceId, variableNameList)?.ToList()
                         ?? new List<ProcessVariableEntity>());
        }


        public string SaveVariable(ProcessVariableEntity entity)
        {
            var kit = Sail.UseRunSQL();
            return SaveVariable(kit, entity);
        }

        public string SaveVariable(SQLBuilder kit, ProcessVariableEntity entity)
        {
            if (string.IsNullOrEmpty(entity.Name) || string.IsNullOrEmpty(entity.Value))
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("processvariablemanager.savevariable.error")), "SaveVariable");

            if (string.IsNullOrWhiteSpace(entity.ProcessId) && !string.IsNullOrWhiteSpace(entity.ProcessInstanceId))
                entity.ProcessId = ResolveProcessId(kit, entity.ProcessInstanceId);

            ProcessVariableEntity existProcessVariable = null;
            // Id 未赋值（null/空）视为新建
            if (!string.IsNullOrWhiteSpace(entity.ProcessVariableId))
            {
                existProcessVariable = GetVariableById(kit, entity.ProcessId, entity.ProcessVariableId);
            }
            else if (!string.IsNullOrWhiteSpace(entity.ProcessInstanceId))
            {
                var isProcessScope = string.Equals(
                    entity.VariableScope,
                    ProcessVariableScopeEnum.Process.ToString(),
                    StringComparison.OrdinalIgnoreCase);
                if (isProcessScope)
                {
                    existProcessVariable = GetVariableByProcess(kit, entity.ProcessInstanceId, entity.Name);
                }
                else if (!string.IsNullOrWhiteSpace(entity.ActivityInstanceId))
                {
                    existProcessVariable = GetVariableByActivity(
                        kit, entity.ProcessInstanceId, entity.ActivityInstanceId, entity.Name);
                }
            }

            if (existProcessVariable != null)
            {
                var now = DateTime.UtcNow;
                existProcessVariable.Value = entity.Value;
                existProcessVariable.UpdatedDateTime = now;
                if (string.IsNullOrWhiteSpace(existProcessVariable.ProcessId))
                    existProcessVariable.ProcessId = entity.ProcessId;
                Update(kit, new ProcessVariableEntity
                {
                    ProcessVariableId = existProcessVariable.ProcessVariableId,
                    ProcessId = existProcessVariable.ProcessId,
                    Value = existProcessVariable.Value,
                    UpdatedDateTime = now
                });
                return existProcessVariable.ProcessVariableId;
            }

            // 新建：清空 Id，由 AutoKey=SailId 发号
            entity.ProcessVariableId = null;
            entity.UpdatedDateTime = DateTime.UtcNow;
            return Insert(kit, entity);
        }

        public bool ValidateProcessVariable(string processInstanceId, string expression)
        {
            var kit = Sail.UseRunSQL();
            return ValidateProcessVariable(kit, processInstanceId, expression);
        }

        public bool ValidateProcessVariable(SQLBuilder kit, string processInstanceId, string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return false;

            var keyValuePair = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var list = GetVariableList(kit, processInstanceId) ?? new List<ProcessVariableEntity>();
            foreach (var row in list)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Name))
                    continue;
                keyValuePair[row.Name] = row.Value;
                keyValuePair["@" + row.Name] = row.Value;
            }

            var pipeline = NextStepConditionRequire.GetPipelineRequired(Sail);
            return pipeline.Evaluate(new ConditionEvaluateContext
            {
                Sail = Sail,
                Expression = expression,
                Variables = keyValuePair,
                Phase = NextStepRoutePhase.Send
            });
        }

        private string Insert(SQLBuilder kit, ProcessVariableEntity entity)
        {
            var table = Router.ResolveVariableTable(entity?.ProcessId);
            return Storage.Insert(kit, entity, table);
        }

        private void Update(SQLBuilder kit, ProcessVariableEntity entity)
        {
            var table = Router.ResolveVariableTable(entity?.ProcessId);
            // 旧行可能仍在默认表：先试解析表，失败再探测
            try
            {
                Storage.Update(kit, entity, table);
            }
            catch
            {
                if (!Router.IsSharded(entity?.ProcessId))
                    throw;
                Storage.Update(kit, entity, Router.DefaultVariableTable);
                return;
            }

            if (Router.IsSharded(entity?.ProcessId)
                && !string.Equals(table, Router.DefaultVariableTable, StringComparison.OrdinalIgnoreCase)
                && Storage.GetById(kit, table, entity.ProcessVariableId) == null
                && Storage.GetById(kit, Router.DefaultVariableTable, entity.ProcessVariableId) != null)
            {
                Storage.Update(kit, entity, Router.DefaultVariableTable);
            }
        }

        public void DeleteVariable(string processId, string variableId)
            => DeleteVariable(Sail.UseRunSQL(), processId, variableId);

        public void DeleteVariable(SQLBuilder kit, string processId, string variableId)
        {
            // 由 router 保证表，异常自然抛出，便于业务侧调试期间就发现问题
            var table = Router.ResolveVariableTable(processId);
            Storage.DeleteById(kit, table, variableId);
            if (Router.IsSharded(processId)
                && !string.Equals(table, Router.DefaultVariableTable, StringComparison.OrdinalIgnoreCase))
                Storage.DeleteById(kit, Router.DefaultVariableTable, variableId);
        }

        private string ResolveProcessId(SQLBuilder kit, string processInstanceId)
        {
            if (kit == null || string.IsNullOrWhiteSpace(processInstanceId))
                return null;
            return Sail.Storages.GetRequired<IProcessInstanceStorage>()
                .GetById(kit, processInstanceId)?.ProcessId;
        }

        private List<ProcessVariableEntity> QueryWithFallback(
            SQLBuilder kit,
            string processId,
            Func<string, List<ProcessVariableEntity>> query)
        {
            var primary = Router.ResolveVariableTable(processId);
            List<ProcessVariableEntity> rows;
            try
            {
                rows = query(primary) ?? new List<ProcessVariableEntity>();
            }
            catch
            {
                rows = new List<ProcessVariableEntity>();
            }

            if (!Router.IsSharded(processId))
                return rows;

            var def = Router.DefaultVariableTable;
            if (string.Equals(primary, def, StringComparison.OrdinalIgnoreCase))
                return rows;

            List<ProcessVariableEntity> legacy;
            try
            {
                legacy = query(def) ?? new List<ProcessVariableEntity>();
            }
            catch
            {
                return rows;
            }

            if (legacy.Count == 0)
                return rows;

            var seen = new HashSet<string>(rows.Where(x => !string.IsNullOrWhiteSpace(x.ProcessVariableId)).Select(x => x.ProcessVariableId));
            foreach (var row in legacy)
            {
                if (!string.IsNullOrWhiteSpace(row.ProcessVariableId) && seen.Contains(row.ProcessVariableId))
                    continue;
                rows.Add(row);
            }
            return rows;
        }

    }
}
