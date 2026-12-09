using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 规则集表 <c>sf_rule_set</c> 纯库交互（kit 首参、无状态）：CRUD 与按编码查询。
    /// </summary>
    public interface IRuleSetStorage
    {
        /// <summary>列出全部规则集。</summary>
        IList<RuleSetEntity> GetAll(SQLBuilder kit);

        /// <summary>按编码取规则集。</summary>
        RuleSetEntity GetByCode(SQLBuilder kit, string ruleSetCode);

        /// <summary>插入规则集，返回主键。</summary>
        string Insert(SQLBuilder kit, RuleSetEntity entity);

        /// <summary>更新规则集。</summary>
        void Update(SQLBuilder kit, RuleSetEntity entity);

        /// <summary>按编码删除。</summary>
        void DeleteByCode(SQLBuilder kit, string ruleSetCode);
    }
}
