using System;
using System.Text.Json.Serialization;
using mooSQL.data;
using sailflow.utils;
using sailflow.data;

namespace sailflow.hooks
{
    /// <summary>
    /// 流程实例创建钩子：实例已 Insert，<see cref="ProcessInstanceEntity.ProcessInstanceId"/> 已有值。
    /// Sync、同创建事务；异常 → 启动失败回滚。Hook 可改 Title / Biz*，引擎随后 Update。
    /// </summary>
    /// <remarks>
    /// <para><b>【严重 · 同事务自锁】</b>本钩子始终在发起事务内同步调用，
    /// <see cref="ProcessInstanceCreateContext.Kit"/> 即为该事务连接。
    /// 若在 <see cref="OnCreating"/> 中再 <c>Sail.UseRunSQL()</c> 或无 kit 的 Service/Manager
    /// 访问引擎库，易与主事务互相等待，导致发起闷锅（SQLite Error 5/6 / 命令超时）。</para>
    /// <para><b>正确做法</b>：读定义元数据、写序号等一律用原 <c>ctx.Kit</c> 调 Manager；
    /// 业务链式拼 SQL 时自行 <c>clear</c>/<c>useSQL()</c>。详见 theme《专题-Bug治理-Sync钩子同事务自锁》。</para>
    /// </remarks>
    public interface IProcessInstanceCreateHook
    {
        /// <summary>注册名，日志用。</summary>
        string Name { get; }

        /// <summary>中文显示名（日志用）；默认可空。</summary>
        string Title => null;

        /// <summary>
        /// 实例落库后回调。必须使用 <see cref="ProcessInstanceCreateContext.Kit"/>，禁止另开引擎连接。
        /// </summary>
        void OnCreating(ProcessInstanceCreateContext ctx);
    }

    /// <summary>
    /// 表示 ProcessInstanceCreateContext。
    /// </summary>
    public sealed class ProcessInstanceCreateContext
    {
        /// <summary>发起命令上下文。</summary>
        public FlowCommandContext Context { get; set; }

        /// <summary>流程定义实体。</summary>
        public ProcessEntity Process { get; set; }

        /// <summary>已插入的实例；Hook 可就地修改 Title / Biz* 等，引擎随后 Update。</summary>
        public ProcessInstanceEntity Instance { get; set; }

        /// <summary>
        /// 同创建事务 kit。
        /// <para><b>【严重】</b>勿再 <c>Sail.UseRunSQL()</c>；另开连接读写引擎库会与发起事务自锁。
        /// 详见《专题-Bug治理-Sync钩子同事务自锁》。</para>
        /// </summary>
        [JsonIgnore]
        public SQLBuilder Kit { get; set; }

        /// <summary>
        /// 创建钩子取同事务 kit：无 kit 直接失败，禁止 <c>UseRunSQL</c> 回落。
        /// </summary>
        public SQLBuilder RequireKit(string? consumer = null)
        {
            if (Kit != null)
                return Kit;
            var who = string.IsNullOrWhiteSpace(consumer) ? "ProcessInstanceCreateHook" : consumer.Trim();
            throw new InvalidOperationException(
                $"{who} requires ProcessInstanceCreateContext.Kit (same transaction); do not fall back to UseRunSQL.");
        }
    }
}
