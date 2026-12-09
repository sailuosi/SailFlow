using sailflow.AI.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using sailflow.data;

namespace sailflow.AI.Service
{
    /// <summary>
    /// AI 模型与活动配置数据服务：维护 sf_model_provider / 活动 AI 配置。
    /// </summary>
    public interface IAiModelDataService
    {
        /// <summary>按 Id 取模型提供方。</summary>
        AiModelProviderEntity GetModelById(string id);
        /// <summary>列出全部模型。</summary>
        List<AiModelProviderEntity> GetModelListAll();
        /// <summary>按模型类型列出。</summary>
        List<AiModelProviderEntity> GetModelListByType(string modelType);
        /// <summary>创建模型，返回主键。</summary>
        string CreateModel(AiModelProviderEntity modelEntity);
        /// <summary>更新模型。</summary>
        Boolean UpdateModel(AiModelProviderEntity modelEntity);
        /// <summary>删除模型。</summary>
        void DeleteModel(string modelId);
        /// <summary>按流程/版本/活动取 AI 活动配置。</summary>
        AiActivityConfigEntity GetAiActivityConfigByProcessVersionActivity(string processId, string version, string activityId);
        /// <summary>保存 AI 活动配置。</summary>
        void SaveAiActivityConfigInfo(AiActivityConfigEntity axConfigEntity);
        /// <summary>删除 AI 活动配置。</summary>
        void DeleteAiActivityConfig(string processId, string version, string activityId);
    }
}
