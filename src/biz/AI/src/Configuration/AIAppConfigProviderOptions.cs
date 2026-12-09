using Microsoft.Extensions.Configuration;

namespace sailflow.AI.Configuration
{
    /// <summary>
    /// AI 提供方本地配置加载器（appsettings AiModelProvider 段）。
    /// </summary>
    public class AiAppConfigProviderOptions
    {
        private const string SectionName = "AiModelProvider";
        public string MasterKeyDb { get; set; } = string.Empty;
        public string SupabaseProjectUrl {  get; set; } = string.Empty;
        public string SupabaseServiceRoleKey { get; set; }  = string.Empty;
        public string AiChatMessageWebHook { get; set;  } = string.Empty;
        /// <summary>BPMN 生成用活跃提供方：OpenAI / DeepSeek / QianWen（默认）。</summary>
        public string ActiveProvider { get; set; } = "QianWen";
        /// <summary>RAG 向量提供方：OpenAI（默认）或 QWen3。</summary>
        public string RagEmbeddingProvider { get; set; } = "OpenAI";
        /// <summary>RAG 向量查询输出维度，默认 1536。</summary>
        public int RagEmbeddingDimensions { get; set; } = 1536;
        /// <summary>Sailflow AI 服务选项。</summary>
        public SfAIOptions? SfAI { get; set; }
        /// <summary>通义千问选项。</summary>
        public QianWenOptions? QianWen { get; set; }
        /// <summary>OpenAI 选项。</summary>
        public OpenAIOptions? OpenAI { get; set; }
        /// <summary>DeepSeek 选项。</summary>
        public DeepSeekOptions? DeepSeek { get; set; }

        /// <summary>从 IConfiguration 加载 AiModelProvider 段。</summary>
        public static AiAppConfigProviderOptions Load(IConfiguration configuration)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));

            var section = configuration.GetSection(SectionName);
            if (!section.Exists())
            {
                return new AiAppConfigProviderOptions();
            }

            var options = new AiAppConfigProviderOptions();
            // Bind all matching properties (MasterKey, AIBpmnAppUrl)
            section.Bind(options);
            return options;
        }
    }

    /// <summary>Sailflow AI 服务地址配置。</summary>
    public class SfAIOptions
    {
        /// <summary>服务基址。</summary>
        public string SfAIBaseUrl { get; set; } = string.Empty;
        /// <summary>AI 生成 BPMN 端点。</summary>
        public string SfAIBpmnByAIEndpoint { get; set; } = string.Empty;
    }

    /// <summary>通义千问提供方配置。</summary>
    public class QianWenOptions
    {
        /// <summary>API 基址。</summary>
        public string BaseUrl { get; set; } = string.Empty;
        /// <summary>API Key。</summary>
        public string ApiKey { get; set; } = string.Empty;
        /// <summary>Key 请求头名。</summary>
        public string ApiKeyHeaderName { get; set; }
        /// <summary>Key 前缀（如 Bearer）。</summary>
        public string ApiKeyPrefix { get; set; }
        /// <summary>默认模型名。</summary>
        public string Model { get; set; } = "gpt-4o";
        /// <summary>聊天端点相对路径。</summary>
        public string Endpoint { get; set; }
        /// <summary>RAG embedding 模型名，默认 text-embedding-v3（QWen3-Embedding）。</summary>
        public string EmbeddingModel { get; set; } = "text-embedding-v3";

        /// <summary>拼装后的聊天 API 完整 URL。</summary>
        public string ChatApiUrl
        {
            get
            {
                var baseUri = new Uri(BaseUrl.TrimEnd('/'));
                var endpoint = Endpoint.TrimStart('/');
                var fullPath = $"{baseUri.AbsoluteUri.TrimEnd('/')}/{endpoint}";
                return fullPath;
            }
        }
    }

    /// <summary>OpenAI 兼容提供方配置。</summary>
    public class OpenAIOptions
    {
        /// <summary>API Key。</summary>
        public string ApiKey { get; set; }
        /// <summary>API 基址。</summary>
        public string BaseUrl { get; set; }
        /// <summary>Key 请求头名。</summary>
        public string ApiKeyHeaderName { get; set; }
        /// <summary>Key 前缀。</summary>
        public string ApiKeyPrefix { get; set; }
        /// <summary>默认模型名。</summary>
        public string Model { get; set; } = "gpt-4o";
        /// <summary>聊天端点相对路径。</summary>
        public string ApiUrl { get; set; }
        /// <summary>是否使用 DashScope 原生格式。</summary>
        public bool UseDashScopeNativeFormat { get; set; }

        /// <summary>拼装后的聊天 API 完整 URL。</summary>
        public string ChatApiUrl
        {
            get
            {
                var baseUri = new Uri(BaseUrl.TrimEnd('/'));
                var endpoint = ApiUrl.TrimStart('/');
                var fullPath = $"{baseUri.AbsoluteUri.TrimEnd('/')}/{endpoint}";
                return fullPath;
            }
        }
    }

    /// <summary>
    /// DeepSeek 大模型配置。API 与 OpenAI 完全兼容。
    /// </summary>
    public class DeepSeekOptions
    {
        public string BaseUrl { get; set; } = "https://api.deepseek.com";
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "deepseek-chat";
        public string Endpoint { get; set; } = "/v1/chat/completions";

        public string ChatApiUrl =>
            $"{BaseUrl.TrimEnd('/')}/{Endpoint.TrimStart('/')}";
    }
}
