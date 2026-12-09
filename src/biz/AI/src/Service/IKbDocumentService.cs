using sailflow.AI.Entity;
using System.Collections.Generic;
using sailflow.data;

namespace sailflow.AI.Service
{
    /// <summary>
    /// 知识库文档服务：读写文档、表名探测与向量检索。
    /// </summary>
    public interface IKbDocumentService
    {
        /// <summary>列出全部文档。</summary>
        List<KbDocumentEntity> GetAllDocuments();
        /// <summary>探测可用业务表名。</summary>
        List<string> GetTableNames();
        /// <summary>试读业务文档（限条）。</summary>
        List<KbDocumentEntity> TestReadBizDocuments(int limit = 5);
        /// <summary>保存文档。</summary>
        KbDocumentEntity SaveDocument(KbDocumentEntity entity);
        /// <summary>按 Id 删除文档，返回影响行数。</summary>
        int DeleteDocumentById(long id);
        /// <summary>按查询文本检索文档（阈值与条数可配）。</summary>
        List<KbDocumentEntity> SearchDocuments(string query, float threshold = 0.7f, int count = 5);
    }
}
