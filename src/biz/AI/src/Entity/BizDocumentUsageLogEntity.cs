using System;
using Newtonsoft.Json;

namespace sailflow.AI.Entity
{
    /// <summary>
    /// Supabase 表 <c>biz_document_usage_log</c> 实体，记录 RAG 相似度检索命中的文档。
    /// </summary>
    public class BizDocumentUsageLogEntity
    {
        /// <summary>主键。</summary>
        [JsonProperty("id")]
        public long? Id { get; set; }

        /// <summary>文档 Id。</summary>
        [JsonProperty("document_id")]
        public long? DocumentId { get; set; }

        /// <summary>行业 Id。</summary>
        [JsonProperty("industry_id")]
        public long? IndustryId { get; set; }

        /// <summary>消息 Id。</summary>
        [JsonProperty("message_id")]
        public string MessageId { get; set; }

        /// <summary>客户 Id。</summary>
        [JsonProperty("customer_id")]
        public string CustomerId { get; set; }

        /// <summary>会话 Id。</summary>
        [JsonProperty("session_id")]
        public string SessionId { get; set; }

        /// <summary>相似度。</summary>
        [JsonProperty("similarity")]
        public double? Similarity { get; set; }

        /// <summary>查询文本。</summary>
        [JsonProperty("query_text")]
        public string QueryText { get; set; }

        /// <summary>使用上下文。</summary>
        [JsonProperty("usage_context")]
        public object UsageContext { get; set; }

        /// <summary>创建时间。</summary>
        [JsonProperty("created_at")]
        public DateTime? CreatedAt { get; set; }
    }
}
