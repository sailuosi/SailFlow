using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.events
{
    /// <summary>
    /// 节点内事件/委托执行上下文：向脚本、ServiceTask、外部服务暴露当前实例、事务 kit、变量与条件袋。
    /// 由 Mediator 工厂按请求创建（B 级）；业务扩展应经本接口读写，勿私自开连接。
    /// </summary>
    public interface IEventService
    {
        /// <summary>当前 <see cref="SailClient"/>。</summary>
        SailClient Sail { get; }
        /// <summary>当前流程实例 Id。</summary>
        string GetProcessInstanceId();
        /// <summary>本请求事务 kit（与主路径同事务）。</summary>
        SQLBuilder GetKit();
        /// <summary>按作用域读取流程变量。</summary>
        string GetVariable(ProcessVariableScopeEnum variableType, string name);
        /// <summary>按作用域优先级解析变量名。</summary>
        string GetVariableByScopePriority(string name);
        /// <summary>按作用域写入流程变量。</summary>
        void SaveVariable(ProcessVariableScopeEnum variableType, string name, string value);
        /// <summary>读取条件袋键。</summary>
        string GetCondition(string name);
        /// <summary>写入条件袋键（与 NextStep Prepare / IfCondition 同一袋）。</summary>
        void SetCondition(string name, string value);
        /// <summary>按 Id 取运行实体（活动实例、任务等）。</summary>
        T GetInstance<T>(string id) where T : class;
    }
}
