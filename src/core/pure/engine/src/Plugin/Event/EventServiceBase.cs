using System;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.hosting;

using sailflow.factory;

namespace sailflow.events
{
    /// <summary>
    /// 事件服务基类
    /// </summary>
    public abstract class EventServiceBase
    {
        #region Property, Abstract and Constructor
        /// <summary>
        /// 获取或设置 EventContext。
        /// </summary>
        public EventContext EventContext { get; set; }
        /// <summary>
        /// 获取或设置 Kit。
        /// </summary>
        public SQLBuilder Kit { get; set; }
        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        public SailClient Sail { get; }

        /// <summary>
        /// 表示 GetInstance&lt;T&gt;。
        /// </summary>
        public abstract T GetInstance<T>(string id) where T : class;

        /// <summary>
        /// 初始化 EventServiceBase 的新实例。
        /// </summary>
        public EventServiceBase(SQLBuilder kit,
            EventContext context,
            SailClient client)
        {
            Kit = kit;
            EventContext = context;
            Sail = client ?? throw new ArgumentNullException(nameof(client));
        }
        #endregion

        /// <summary>
        /// 读取实例主键Id
        /// </summary>
        /// <returns></returns>
        public string GetProcessInstanceId()
        {
            return this.EventContext.ProcessInstanceId;
        }

        /// <summary>
        /// 获取本请求事务 kit。
        /// </summary>
        /// <returns>事务 kit。</returns>
        public SQLBuilder GetKit()
        {
            return Kit;
        }

        /// <summary>
        /// 获取条件参数数值
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public string GetCondition(string name)
        {
            var value = this.EventContext.ActivityResource.ConditionKeyValuePair[name];
            return value;
        }
        /// <summary>
        /// 设置条件
        /// </summary>
        /// <param name="name"></param>
        /// <param name="value"></param>
        public void SetCondition(string name, string value)
        {
            this.EventContext.ActivityResource.ConditionKeyValuePair[name] = value;
        }

        /// <summary>
        /// 设置活动资源
        /// </summary>
        /// <param name="activityResource"></param>
        internal void SetActivityResource(ActivityResource activityResource)
        {
            this.EventContext.ActivityResource = activityResource;
        }

        /// <summary>
        /// 保存变量
        /// </summary>
        /// <param name="name"></param>
        /// <param name="value"></param>
        /// <param name="variableType"></param>
        public void SaveVariable(ProcessVariableScopeEnum variableType, string name, string value)
        {
            ProcessVariableEntity processVariable = null;

            if (variableType == ProcessVariableScopeEnum.Process)
            {
                processVariable = new ProcessVariableEntity
                {
                    VariableScope = ProcessVariableScopeEnum.Process.ToString(),
                    BizPK = this.EventContext.BizPK,
                    ProcessId = this.EventContext.ProcessId,
                    ProcessInstanceId = this.EventContext.ProcessInstanceId,
                    ActivityInstanceId = this.EventContext.ActivityInstanceId,
                    Name = name,
                    Value = value,
                    UpdatedDateTime = System.DateTime.UtcNow
                };
            }
            else if (variableType == ProcessVariableScopeEnum.Activity)
            {
                processVariable = new ProcessVariableEntity
                {
                    VariableScope = ProcessVariableScopeEnum.Activity.ToString(),
                    BizPK = this.EventContext.BizPK,
                    ProcessId = this.EventContext.ProcessId,
                    ProcessInstanceId = this.EventContext.ProcessInstanceId,
                    ActivityInstanceId = this.EventContext.ActivityInstanceId,
                    ActivityId = this.EventContext.ActivityId,
                    ActivityName = this.EventContext.ActivityName,
                    Name = name,
                    Value = value,
                    UpdatedDateTime = System.DateTime.UtcNow
                };
            }
            var kit = Kit.useSQL();
            var pvm = Sail.ManagerFactory.ProcessVariables;
            pvm.SaveVariable(kit, processVariable);
        }

        /// <summary>
        /// 获取变量
        /// </summary>
        /// <param name="name"></param>
        /// <param name="variableType"></param>
        /// <returns></returns>
        public string GetVariable(ProcessVariableScopeEnum variableType, string name)
        {
            var kit = Kit.useSQL();
            var pvm = Sail.ManagerFactory.ProcessVariables;
            var variable = pvm.GetVariable(kit, variableType, name, this.EventContext);
            return variable;
        }

        /// <summary>
        /// 获取变量内容
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public string GetVariableByScopePriority(string name)
        {
            var kit = Kit.useSQL();
            var pvm = Sail.ManagerFactory.ProcessVariables;
            var variable = pvm.GetVariableByScopePriority(kit, name, this.EventContext);
            return variable;
        }
    }
}
