using System.Collections.Generic;

namespace sailflow.data.HotShard
{
    /// <summary>
    /// 轨迹 / 变量热表白名单分表路由。默认实现恒返回默认表名；白名单实现由 sailflow.data 挂载。
    /// </summary>
    public interface ISailHotShardRouter
    {
        /// <summary>轨迹默认物理表名。</summary>
        string DefaultTransitionTable { get; }

        /// <summary>变量默认物理表名。</summary>
        string DefaultVariableTable { get; }

        /// <summary>该流程是否走白名单分表。</summary>
        bool IsSharded(string processId);

        /// <summary>解析轨迹写入表；未分表时返回默认表。</summary>
        string ResolveTransitionTable(string processId);

        /// <summary>解析变量写入表；未分表时返回默认表。</summary>
        string ResolveVariableTable(string processId);

        /// <summary>GetById 探测顺序：默认表 + 各白名单分表。</summary>
        IReadOnlyList<string> TransitionLookupTables { get; }

        /// <summary>GetById 探测顺序：默认表 + 各白名单分表。</summary>
        IReadOnlyList<string> VariableLookupTables { get; }

        /// <summary>裂变明细默认物理表名。</summary>
        string DefaultFissionItemTable { get; }

        /// <summary>裂变决策默认物理表名。</summary>
        string DefaultFissionDecisionTable { get; }

        /// <summary>解析裂变明细写入表。</summary>
        string ResolveFissionItemTable(string processId);
        IReadOnlyList<string> FissionItemLookupTables => new[] { DefaultFissionItemTable };

        /// <summary>解析裂变决策写入表。</summary>
        string ResolveFissionDecisionTable(string processId);
    }

    /// <summary>无分表：始终使用默认物理表。</summary>
    public sealed class NullSailHotShardRouter : ISailHotShardRouter
    {
        /// <summary>无分表单例，始终使用默认表。</summary>
        public static readonly NullSailHotShardRouter Instance = new NullSailHotShardRouter();

        /// <summary>轨迹默认表，恒为 <c>sf_track</c>。</summary>
        public string DefaultTransitionTable => "sf_track";

        /// <summary>变量默认表，恒为 <c>sf_proc_variable</c>。</summary>
        public string DefaultVariableTable => "sf_proc_variable";

        /// <summary>恒为不分表。</summary>
        public bool IsSharded(string processId) => false;

        /// <summary>恒返回轨迹默认表。</summary>
        public string ResolveTransitionTable(string processId) => DefaultTransitionTable;

        /// <summary>恒返回变量默认表。</summary>
        public string ResolveVariableTable(string processId) => DefaultVariableTable;

        /// <summary>探测顺序仅含轨迹默认表。</summary>
        public IReadOnlyList<string> TransitionLookupTables { get; } = new[] { "sf_track" };

        /// <summary>探测顺序仅含变量默认表。</summary>
        public IReadOnlyList<string> VariableLookupTables { get; } = new[] { "sf_proc_variable" };

        /// <summary>裂变明细默认表。</summary>
        public string DefaultFissionItemTable => "sf_fission_item";

        /// <summary>裂变决策默认表。</summary>
        public string DefaultFissionDecisionTable => "sf_fission_decision";

        /// <summary>P0 恒返回明细默认表。</summary>
        public string ResolveFissionItemTable(string processId) => DefaultFissionItemTable;

        /// <summary>P0 恒返回决策默认表。</summary>
        public string ResolveFissionDecisionTable(string processId) => DefaultFissionDecisionTable;
    }
}
