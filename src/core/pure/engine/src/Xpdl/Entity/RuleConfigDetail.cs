using sailflow.data;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 规则任务配置：<see cref="RuleSetCode"/> 来自 BPMN；规则正文与模式来自 <see cref="MergeFrom"/> / <c>sf_rule_set</c>。
    /// 执行用的变量入参在运行时取自流程或活动范围，不来自 BPMN。
    /// </summary>
    public class RuleConfigDetail
    {
        /// <summary>BPMN <c>sf:ruleConfig/@ruleSetCode</c> 上绑定的规则集编码。</summary>
        public string RuleSetCode { get; set; }

        /// <summary>解析成功后的规则集主键（<c>sf_rule_set.id</c>）。</summary>
        public string RuleSetId { get; set; }

        /// <summary>规则集名称（<c>sf_rule_set.rule_set_name</c>）</summary>
        public string RuleSetName { get; set; }

        /// <summary>规则集说明（<c>sf_rule_set.description</c>）</summary>
        public string Description { get; set; }

        /// <summary>规则内容（<c>sf_rule_set.rule_content</c>）</summary>
        public string RuleContent { get; set; }

        /// <summary>规则模式（<c>sf_rule_set.mode</c>，见 <see cref="RuleSetModeEnum"/>）。</summary>
        public string Mode { get; set; }

        /// <summary>是否启用（<c>sf_rule_set.is_enabled</c>）</summary>
        public short? IsEnabled { get; set; }

        /// <summary><see cref="RuleSetCode"/> 在 <c>sf_rule_set</c> 中命中一行时为 true。</summary>
        public bool RuleSetResolved { get; set; }

        /// <summary>
        /// 从 <paramref name="entity"/> 复制字段，并将 <see cref="RuleSetCode"/> 设为库中的规范编码。
        /// </summary>
        public void MergeFrom(RuleSetEntity entity)
        {
            if (entity == null) return;
            RuleSetResolved = true;
            RuleSetId = entity.RuleSetId;
            RuleSetCode = entity.RuleSetCode;
            RuleSetName = entity.RuleSetName;
            Description = entity.Description;
            RuleContent = entity.RuleContent;
            Mode = entity.Mode;
            IsEnabled = entity.IsEnabled;
        }
    }
}

