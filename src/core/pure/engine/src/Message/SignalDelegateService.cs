using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.result;
using sailflow.service;
using sailflow.data;
using sailflow.xml;
using sailflow.signal;

using sailflow.hosting;
namespace sailflow.signal
{
    /// <summary>
    /// 消息队列中的信号委托函数
    /// </summary>
    public class SignalDelegateService
    {
        /// <summary>
        /// 初始化 SignalDelegateService 的新实例。
        /// </summary>
        public SignalDelegateService(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        protected SailClient Sail { get; }

        #region Signal Publish
        /// <summary>
        /// 构建要发布的消息
        /// </summary>
        /// <param name="processInstance"></param>
        /// <param name="throwActivity"></param>
        /// <param name="throwActivityInstance"></param>
        public void PublishSignal(ProcessInstanceEntity processInstance,
            Activity throwActivity,
            ActivityInstanceEntity throwActivityInstance)
        {
            var topic = throwActivity.TriggerDetail.Expression;

            var context = new FlowCommandContext();
            context.MessageTopic = topic;
            context.BizChannel = throwActivityInstance.BizChannel;
            context.BizPK = throwActivityInstance.BizPK;
            context.BizCode = throwActivityInstance.BizCode;
            context.UserId = throwActivityInstance.CreatedUserId;
            context.UserName = throwActivityInstance.CreatedUserName;

            var signalRunnerView = new SignalRunnerView();
            signalRunnerView.CommandContext = context;

            var jsonRunner = Sail.JsonSerializer.Serialize(signalRunnerView);

            Sail.GetMessageQueueRequired().Publish(topic, jsonRunner);
        }
        #endregion

        #region Singal Consume
        /// <summary>
        /// 消息消费函数
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public List<SignalConsumedResult> ConsumeSignal(SignalEntity entity)
        {
            var resultList = new List<SignalConsumedResult>();
            //get signal context info
            var signalRunnerView = Sail.JsonSerializer.Deserialize<SignalRunnerView>(entity.Line);
            var context = signalRunnerView.CommandContext;
            var topic = context.MessageTopic;

            var jim = Sail.ManagerFactory.JobInfos;
            var jobInfoList = jim.GetJobSubscribedByTopic(topic);
            foreach (var jobInfo in jobInfoList)
            {
                var signalResult = SignalConsumedResult.Default();
                IWorkflowService wfService = new WorkflowService(Sail);
                WfExecutedResult wfResult = WfExecutedResult.Default();

                var actvityType = EnumHelper.ParseEnum<ActivityTypeEnum>(jobInfo.ActivityType);
                if (actvityType == ActivityTypeEnum.StartNode)
                {
                    var triggerTpe = EnumHelper.ParseEnum<TriggerTypeEnum>(jobInfo.TriggerType);
                    if (triggerTpe == TriggerTypeEnum.Signal)
                    {
                        var direction = EnumHelper.ParseEnum<MessageDirectionEnum>(jobInfo.MessageDirection);
                        if (direction == MessageDirectionEnum.Catch)
                        {
                            var startContext = GetStartContextFromSignalExchange(signalRunnerView, jobInfo);
                            wfResult = wfService.StartProcess(startContext);
                            if (wfResult.Status == WfExecutedStatus.Success)
                            {
                                signalResult.Status = SignalConsumedStatus.Success;
                            }
                            else
                            {
                                signalResult.Status = SignalConsumedStatus.Exception;
                                signalResult.Message = wfResult.Message;
                            }
                        }
                    }
                    if (signalResult.Status == SignalConsumedStatus.Exception
                        || signalResult.Status == SignalConsumedStatus.Failed)
                    {
                        throw new WfSignalDelegationException(signalResult.Message);
                    }
                    resultList.Add(signalResult);
                }
                else if (actvityType == ActivityTypeEnum.IntermediateNode)
                {
                    var triggerType = EnumHelper.ParseEnum<TriggerTypeEnum>(jobInfo.TriggerType);
                    if (triggerType == TriggerTypeEnum.Signal)
                    {
                        var direction = EnumHelper.ParseEnum<MessageDirectionEnum>(jobInfo.MessageDirection);
                        if (direction == MessageDirectionEnum.Catch)
                        {
                            resultList = RunProcessSignalCatchEventOneByOne(signalRunnerView, jobInfo);
                        }
                    }
                }
            }
            return resultList;
        }

        /// <summary>
        /// 从信号交换获取启动信息
        /// </summary>
        /// <param name="msgRunnerView"></param>
        /// <param name="jobInfo"></param>
        /// <returns></returns>
        private FlowCommandContext GetStartContextFromSignalExchange(SignalRunnerView msgRunnerView, JobInfoEntity jobInfo)
        {
            var context = new FlowCommandContext();
            context.ProcessId = jobInfo.ProcessId;
            context.Version = jobInfo.Version;
            context.BizChannel = msgRunnerView.CommandContext.BizChannel;
            context.BizPK = msgRunnerView.CommandContext.BizPK;
            context.BizCode = msgRunnerView.CommandContext.BizCode;
            context.UserId = msgRunnerView.CommandContext.UserId;
            context.UserName = msgRunnerView.CommandContext.UserName;
            // Pick 首岗：消费端须带上 NextActivityPerformers（与 startByMessage 对齐）
            context.NextActivityPerformers = msgRunnerView.CommandContext.NextActivityPerformers;
            return context;
        }

        /// <summary>
        /// 运行属于SignalCatch节点的流程
        /// </summary>
        /// <param name="signalRunner"></param>
        /// <param name="jobInfo"></param>
        private List<SignalConsumedResult> RunProcessSignalCatchEventOneByOne(SignalRunnerView signalRunner, JobInfoEntity jobInfo)
        {
            var resultList = new List<SignalConsumedResult>();
            //封装下一步的步骤信息
            //Encapsulate the next step information
            var aim = Sail.ManagerFactory.Activities;
            var runningActivityInstanceList = aim.GetActivityInstanceList(jobInfo.ProcessId, jobInfo.Version, jobInfo.ActivityId);
            foreach (var activityInstance in runningActivityInstanceList)
            {
                var signalResult = SignalConsumedResult.Default();
                // 幂等：非 Ready/Running 跳过（重投时已推进节点不再 RunAuto）
                if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                    && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
                {
                    signalResult.Status = SignalConsumedStatus.Success;
                    signalResult.Message = "Skipped: activity not Ready/Running.";
                    resultList.Add(signalResult);
                    continue;
                }

                var context = GetContextFromActivityInstance(signalRunner, jobInfo, activityInstance);
                var wfService = new WorkflowService(Sail);
                var wfResult = wfService.RunProcessAuto(context);
                if (wfResult.Status == WfExecutedStatus.Success)
                {
                    signalResult.Status = SignalConsumedStatus.Success;
                }
                else if (wfResult.ExceptionType == WfExceptionType.RunApp_NotInRunning)
                {
                    // 竞态下已推进：视为本节点成功，不拖垮整批
                    signalResult.Status = SignalConsumedStatus.Success;
                    signalResult.Message = wfResult.Message;
                }
                else
                {
                    signalResult.Status = SignalConsumedStatus.Exception;
                    signalResult.Message = wfResult.Message;
                    resultList.Add(signalResult);
                    throw new WfSignalDelegationException(signalResult.Message);
                }
                resultList.Add(signalResult);
            }
            return resultList;
        }

        /// <summary>
        /// 从活动实例获取运行者信息
        /// </summary>
        /// <param name="signalRunner"></param>
        /// <param name="jobInfo"></param>
        /// <param name="activityInstance">活动实例，用于回填业务键与节点实例。</param>
        /// <returns></returns>
        private FlowCommandContext GetContextFromActivityInstance(SignalRunnerView signalRunner, 
            JobInfoEntity jobInfo, 
            ActivityInstanceEntity activityInstance)
        {
            var context = new FlowCommandContext();
            context.ProcessId = jobInfo.ProcessId;
            context.Version = jobInfo.Version;
            context.BizChannel = activityInstance.BizChannel;
            context.BizPK = activityInstance.BizPK;
            context.BizCode = activityInstance.BizCode;
            //using activityinstanceid to call RunProcessAuto() method
            context.ActivityInstanceId = activityInstance.ActivityInstanceId;
            context.UserId = signalRunner.CommandContext.UserId;
            context.UserName = signalRunner.CommandContext.UserName;

            if (!string.IsNullOrEmpty(activityInstance.NextStepPerformers))
            {
                context.NextActivityPerformers = NextStepUtility.DeserializeNextStepPerformers(
                    activityInstance.NextStepPerformers, Sail.JsonSerializer);
            }
            return context;
        }
        #endregion
    }
}
