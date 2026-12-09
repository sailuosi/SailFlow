using System;

namespace sailflow.ids
{
    /// <summary>行键与设计键分流到两个 Source（仍对外一个 ISailIdSource）。</summary>
    public sealed class CompositeSailIdSource : ISailIdSource
    {
        private readonly ISailIdSource _entityRow;
        private readonly ISailIdSource _processDesign;

        /// <summary>
        /// 初始化 CompositeSailIdSource 的新实例。
        /// </summary>
        public CompositeSailIdSource(ISailIdSource entityRow, ISailIdSource processDesign)
        {
            _entityRow = entityRow ?? throw new ArgumentNullException(nameof(entityRow));
            _processDesign = processDesign ?? throw new ArgumentNullException(nameof(processDesign));
        }

        /// <summary>
        /// 获取或设置 IsGuidCompatible。
        /// </summary>
        public bool IsGuidCompatible =>
            _entityRow.IsGuidCompatible && _processDesign.IsGuidCompatible;

        /// <summary>
        /// 获取或设置 AutoKeyName。
        /// </summary>
        public string AutoKeyName => _entityRow.AutoKeyName;

        /// <summary>
        /// NextEntityRowId。
        /// </summary>
        public string NextEntityRowId() => _entityRow.NextEntityRowId();

        /// <summary>
        /// NextProcessDesignId。
        /// </summary>
        public string NextProcessDesignId() => _processDesign.NextProcessDesignId();
    }
}
