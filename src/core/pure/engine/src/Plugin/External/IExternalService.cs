using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.plugin
{
    /// <summary>
    /// 外部服务执行体：在已具备上下文的前提下执行一次性业务（由 <see cref="IExecutable"/> 注入后调用）。
    /// </summary>
    public interface IExternalService
    {
        /// <summary>执行外部服务逻辑。</summary>
        void Execute();
    }
}
