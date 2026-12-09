using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 归档冷表 / 候选查询纯库（kit 首参；物理表名由调用方按年解析）。
    /// 热表删读写优先复用 PI/Task/AI/Transition/Variable Storage。
    /// </summary>
    public interface IProcessArchiveStorage
    {
        /// <summary>热表中已结束且结束时间早于截止时间的实例，按结束时间升序，最多 <paramref name="limit"/> 条。</summary>
        IList<ProcessInstanceEntity> ListArchivableCandidates(
            SQLBuilder kit,
            DateTime cutoffUtc,
            int limit);

        /// <summary>从指定冷表按主键读取流程实例。</summary>
        ProcessInstanceEntity GetProcessInstance(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>从指定冷表按流程实例列出任务。</summary>
        IList<TaskEntity> ListTasks(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>从指定冷表按流程实例列出活动实例。</summary>
        IList<ActivityInstanceEntity> ListActivities(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>从指定冷表按流程实例列出转移轨迹。</summary>
        IList<TrackEntity> ListTransitions(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>从指定冷表按流程实例列出流程变量。</summary>
        IList<ProcessVariableEntity> ListVariables(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>指定冷表中是否已有该流程实例主键。</summary>
        bool ExistsProcessInstance(SQLBuilder kit, string physicalTable, string id);

        /// <summary>指定冷表中是否已有该任务主键。</summary>
        bool ExistsTask(SQLBuilder kit, string physicalTable, string id);

        /// <summary>指定冷表中是否已有该活动实例主键。</summary>
        bool ExistsActivityInstance(SQLBuilder kit, string physicalTable, string id);

        /// <summary>指定冷表中是否已有该轨迹主键。</summary>
        bool ExistsTransition(SQLBuilder kit, string physicalTable, string id);

        /// <summary>指定冷表中是否已有该变量主键。</summary>
        bool ExistsProcessVariable(SQLBuilder kit, string physicalTable, string id);

        /// <summary>写入流程实例冷表并保留原主键。</summary>
        void InsertPreservingKeyProcessInstance(SQLBuilder kit, string physicalTable, ProcessInstanceEntity entity);

        /// <summary>写入任务冷表并保留原主键。</summary>
        void InsertPreservingKeyTask(SQLBuilder kit, string physicalTable, TaskEntity entity);

        /// <summary>写入活动实例冷表并保留原主键。</summary>
        void InsertPreservingKeyActivityInstance(SQLBuilder kit, string physicalTable, ActivityInstanceEntity entity);

        /// <summary>写入轨迹冷表并保留原主键。</summary>
        void InsertPreservingKeyTransition(SQLBuilder kit, string physicalTable, TrackEntity entity);

        /// <summary>写入变量冷表并保留原主键。</summary>
        void InsertPreservingKeyProcessVariable(SQLBuilder kit, string physicalTable, ProcessVariableEntity entity);
    }
}
