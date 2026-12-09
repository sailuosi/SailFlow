using sailflow.hosting;

namespace sailflow.hub.Form
{
    /// <summary>
    /// 表单服务工厂：按 <see cref="SailClient"/> 创建默认 <see cref="FormService"/>。
    /// </summary>
    public class FormServiceFactory
    {
        /// <summary>创建绑定到指定 Client 的表单服务。</summary>
        public static IFormService Create(SailClient client)
        {
            return new FormService(client);
        }
    }
}