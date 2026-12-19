using System;
using System.Collections.Generic;
using System.Text;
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
    /// 消息队列中的消息委托函数
    /// </summary>
    public class MessageDelegateService
    {
        /// <summary>
        /// 初始化 MessageDelegateService 的新实例。
        /// </summary>
        public MessageDelegateService(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        protected SailClient Sail { get; }

        #region Message Publish
        /// <summary>
        /// 构建要发布的消息
        /// </summary>
        /// <param name="processInstance"></param>
        /// <param name="throwActivity"></param>
        /// <param name="throwActivityInstance"></param>
        public void PublishMessage(ProcessInstanceEntity processInstance,
            Activity throwActivity,
            ActivityInstanceEntity throwActivityInstance)
        {
            var topic = throwActivity.TriggerDetail.Expression;
            ProcessEntity catchProcess = null;
            var catchActivity = XPDLHelper.GetMessageCatchActivity(Sail, processInstance, throwActivity, throwActivityInstance, out catchProcess);

            var context = new FlowCommandContext();
            context.MessageTopic = topic;
            context.BizChannel = throwActivityInstance.BizChannel;
            context.BizPK = throwActivityInstance.BizPK;
            context.BizCode = throwActivityInstance.BizCode;
            context.UserId = throwActivityInstance.CreatedUserId;
            context.UserName = throwActivityInstance.CreatedUserName;

            var msgRunnerView = new MessageRunnerView();
            msgRunnerView.ProcessEntity = catchProcess;
            msgRunnerView.ActivityEntity = catchActivity;
            msgRunnerView.CommandContext = context;

            var jsonRunner = Sail.JsonSerializer.Serialize(msgRunnerView);

            Sail.GetMessageQueueRequired().Publish(topic, jsonRunner);
        }
        #endregion

        #region Message Consume
        /// <summary>
        /// 消息消费函数
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public MessageConsumedResult ConsumeMessage(MessageEntity entity)
        {
            var msgResult = MessageConsumedResult.Default();
            var topic = entity.Topic;
            var msgRunnerView = Sail.JsonSerializer.Deserialize<MessageRunnerView>(entity.Line);

            if (!string.IsNullOrEmpty(topic))
            {
                try
                {
                    IWorkflowService wfService = new WorkflowService(Sail);
                    WfExecutedResult wfResult = WfExecutedResult.Default();
                    var catchActivity = msgRunnerView.ActivityEntity;
                    if (catchActivity.ActivityType == ActivityTypeEnum.StartNode)
                    {
                        if (catchActivity.TriggerDetail.TriggerType == TriggerTypeEnum.Message
                            && catchActivity.TriggerDetail.MessageDirection == MessageDirectionEnum.Catch)
                        {
                            var startContext = GetContextFromMessageExchange(msgRunnerView);
                            wfResult = wfService.StartProcess(startContext);
                            if (wfResult.Status == WfExecutedStatus.Success)
                            {
                                msgResult.Status = MessageConsumedStatus.Success;
                            }
                            else
                            {
                                msgResult.Status = MessageConsumedStatus.Exception;
                                msgResult.Message = wfResult.Message;
                            }
                        }
                        else
                        {
                            msgResult.Status = MessageConsumedStatus.Exception;
                            msgResult.Message = string.Format("Unknown activity type detail:{0}, message direction:{1}",
                                catchActivity.TriggerDetail.TriggerType.ToString(),
                                catchActivity.TriggerDetail.MessageDirection.ToString());
                        }
                    }
                    else
                    {
                        if (catchActivity.TriggerDetail.TriggerType == TriggerTypeEnum.Message
                            && catchActivity.TriggerDetail.MessageDirection == MessageDirectionEnum.Catch)
                        {
                            var context = GetContextFromMessageExchange(msgRunnerView);
                            wfResult = wfService.RunProcessAuto(context);
                            if (wfResult.Status == WfExecutedStatus.Success)
                            {
                                msgResult.Status = MessageConsumedStatus.Success;
                            }
                            else
                            {
                                msgResult.Status = MessageConsumedStatus.Exception;
                                msgResult.Message = wfResult.Message;
                            }
                        }
                        else
                        {
                            msgResult.Status = MessageConsumedStatus.Exception;
                            msgResult.Message = string.Format("Unknown activity type detail:{0}, message direction:{1}",
                                catchActivity.TriggerDetail.TriggerType.ToString(),
                                catchActivity.TriggerDetail.MessageDirection.ToString());
                        }
                    }
                }
                catch (Exception ex)
                {
                    msgResult.Status = MessageConsumedStatus.Failed;
                    msgResult.Message = ex.Message;
                    throw;
                }
            }

            if (msgResult.Status == MessageConsumedStatus.Exception
                || msgResult.Status == MessageConsumedStatus.Failed)
            {
                throw new WfMessageDelegationException(msgResult.Message);
            }
            return msgResult;
        }

        /// <summary>
        /// 从消息视图中封装运行者对象
        /// </summary>
        /// <param name="msgRunnerView"></param>
        /// <returns></returns>
        private FlowCommandContext GetContextFromMessageExchange(MessageRunnerView msgRunnerView)
        {
            var context = new FlowCommandContext();
            context.ProcessId = msgRunnerView.ProcessEntity.ProcessId;
            context.Version = msgRunnerView.ProcessEntity.Version;
            context.ProcessCode = msgRunnerView.ProcessEntity.ProcessCode;
            context.BizChannel = msgRunnerView.CommandContext.BizChannel;
            context.BizPK = msgRunnerView.CommandContext.BizPK;
            context.BizCode = msgRunnerView.CommandContext.BizCode;
            context.UserId = msgRunnerView.CommandContext.UserId;
            context.UserName = msgRunnerView.CommandContext.UserName;

            //封装下一步的步骤信息
            //Encapsulate the next step information
            var aim = Sail.ManagerFactory.Activities;
            var runningActivityInstance = aim.GetActivityInstanceLatest(context.BizPK, context.ProcessId, msgRunnerView.ActivityEntity.ActivityId);
            if (runningActivityInstance != null)
            {
                context.ActivityInstanceId = runningActivityInstance.ActivityInstanceId;
                context.ProcessInstanceId = runningActivityInstance.ProcessInstanceId;
                if (!string.IsNullOrEmpty(runningActivityInstance.NextStepPerformers))
                {
                    context.NextActivityPerformers = NextStepUtility.DeserializeNextStepPerformers(
                        runningActivityInstance.NextStepPerformers, Sail.JsonSerializer);
                }
            }

            return context;
        }
        #endregion
    }
}
