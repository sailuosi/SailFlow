using System;
using sailflow.data;
using sailflow.hosting;

namespace sailflow.data.Lifecycle
{
    /// <summary>流程归档闭包涉及的热表 → 逻辑基名（供 <see cref="SailDataLifecycleOptions.FormatHistTableName"/>）。</summary>
    public static class HistTableCatalog
    {
        public static readonly HistTableSpec ProcessInstance = Spec<ProcessInstanceEntity>("proc_instance");
        public static readonly HistTableSpec ActivityInstance = Spec<ActivityInstanceEntity>("act_instance");
        public static readonly HistTableSpec Task = Spec<TaskEntity>("task");
        public static readonly HistTableSpec TransitionInstance = Spec<TrackEntity>("track");
        public static readonly HistTableSpec ProcessVariable = Spec<ProcessVariableEntity>("proc_variable");

        public static readonly HistTableSpec FissionCohort = Spec<FissionCohortEntity>("fission_cohort");
        public static readonly HistTableSpec FissionItem = Spec<FissionItemEntity>("fission_item");
        public static readonly HistTableSpec FissionDecision = Spec<FissionDecisionEntity>("fission_decision");

        public static readonly HistTableSpec[] Closure =
        {
            ProcessInstance,
            ActivityInstance,
            Task,
            TransitionInstance,
            ProcessVariable, FissionCohort, FissionItem, FissionDecision
        };

        private static HistTableSpec Spec<TEntity>(string logicalBase) where TEntity : class
            => new HistTableSpec(typeof(TEntity), SailEntityMapper.ResolveTableName<TEntity>(), logicalBase);

        public static string ResolveHistName(SailDataLifecycleOptions options, HistTableSpec spec, int endedYear)
        {
            options ??= new SailDataLifecycleOptions();
            return options.FormatHistTableName(spec.LogicalBaseName, endedYear);
        }
    }

    /// <summary>
    /// 归档闭包中一张热表的规格：实体类型、热表名与逻辑基名。
    /// </summary>
    public sealed class HistTableSpec
    {
        /// <summary>按实体类型、热表名与逻辑基名构造规格。</summary>
        public HistTableSpec(Type entityType, string hotTableName, string logicalBaseName)
        {
            EntityType = entityType;
            HotTableName = hotTableName;
            LogicalBaseName = logicalBaseName;
        }

        /// <summary>闭包实体类型。</summary>
        public Type EntityType { get; }

        /// <summary>热表物理名。</summary>
        public string HotTableName { get; }

        /// <summary>冷表命名用的逻辑基名。</summary>
        public string LogicalBaseName { get; }
    }
}
