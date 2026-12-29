using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using sailflow.utils;
using sailflow.result;
using sailflow.service;
using sailflow.data;
using sailflow.xml;
using sailflow.signal;
using sailflow.storage;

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
                            var deliveryId = ResolveDeliveryId(entity);
                            var claim = TryBeginStartClaim(jobInfo, deliveryId, entity.Topic, startContext);
                            if (claim.AlreadyDone)
                            {
                                signalResult.Status = SignalConsumedStatus.Success;
                                signalResult.Message = claim.Message;
                            }
                            else if (!claim.Acquired)
                            {
                                signalResult.Status = SignalConsumedStatus.Success;
                                signalResult.Message = claim.Message;
                            }
                            else
                            {
                                try
                                {
                                    wfResult = wfService.StartProcess(startContext);
                                    if (wfResult.Status == WfExecutedStatus.Success)
                                    {
                                        MarkStartClaimSucceeded(claim.RowId, wfResult.ProcessInstanceIdStarted);
                                        signalResult.Status = SignalConsumedStatus.Success;
                                    }
                                    else
                                    {
                                        ReleaseStartClaim(claim.RowId);
                                        signalResult.Status = SignalConsumedStatus.Exception;
                                        signalResult.Message = wfResult.Message;
                                    }
                                }
                                catch
                                {
                                    ReleaseStartClaim(claim.RowId);
                                    throw;
                                }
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

        static readonly TimeSpan StartClaimLease = TimeSpan.FromMinutes(2);

        static string ResolveDeliveryId(SignalEntity entity)
        {
            if (!string.IsNullOrWhiteSpace(entity?.DeliveryId))
                return entity.DeliveryId.Trim();

            var raw = (entity?.Topic ?? string.Empty) + "\n" + (entity?.Line ?? string.Empty);
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(hash);
        }

        StartClaim TryBeginStartClaim(
            JobInfoEntity jobInfo,
            string deliveryId,
            string topic,
            FlowCommandContext startContext)
        {
            var storage = Sail.Storages.GetRequired<ISignalConsumeStorage>();
            var now = Sail.Clock.Now;
            var leaseUntil = now.Add(StartClaimLease);
            var jobId = jobInfo.JobInfoId;

            using var kit = Sail.UseRunSQL();
            var existing = storage.GetByDeliveryJob(kit, deliveryId, jobId);
            if (existing != null)
                return ResumeExistingClaim(storage, kit, existing, startContext, jobInfo, now, leaseUntil);

            var row = new SignalConsumeEntity
            {
                DeliveryId = deliveryId,
                JobInfoId = jobId,
                Topic = topic,
                Status = SignalConsumeStatus.Claimed,
                LeasedUntil = leaseUntil,
                CreatedDateTime = now,
                UpdatedDateTime = now
            };
            if (storage.TryInsertClaimed(kit, row))
                return StartClaim.Own(row.SignalConsumeId);

            existing = storage.GetByDeliveryJob(kit, deliveryId, jobId);
            if (existing == null)
                throw new InvalidOperationException("signal consume claim lost");
            return ResumeExistingClaim(storage, kit, existing, startContext, jobInfo, now, leaseUntil);
        }

        StartClaim ResumeExistingClaim(
            ISignalConsumeStorage storage,
            mooSQL.data.SQLBuilder kit,
            SignalConsumeEntity existing,
            FlowCommandContext startContext,
            JobInfoEntity jobInfo,
            DateTime now,
            DateTime leaseUntil)
        {
            if (string.Equals(existing.Status, SignalConsumeStatus.Succeeded, StringComparison.OrdinalIgnoreCase))
                return StartClaim.Skip("Skipped: signal start already consumed.");

            var recovered = FindStartedInstance(startContext, jobInfo, existing.CreatedDateTime);
            if (recovered != null)
            {
                storage.CasMarkSucceeded(kit, existing.SignalConsumeId, recovered.ProcessInstanceId, now);
                return StartClaim.Skip("Skipped: signal start already created process instance.");
            }

            if (existing.LeasedUntil.HasValue && existing.LeasedUntil.Value >= now)
                return StartClaim.Skip("Skipped: signal start claim in flight.");

            if (storage.CasReclaimExpired(kit, existing.SignalConsumeId, now, leaseUntil) > 0)
                return StartClaim.Own(existing.SignalConsumeId);

            return StartClaim.Skip("Skipped: signal start claim in flight.");
        }

        ProcessInstanceEntity FindStartedInstance(
            FlowCommandContext startContext,
            JobInfoEntity jobInfo,
            DateTime? claimedAt)
        {
            if (string.IsNullOrWhiteSpace(startContext?.BizPK))
                return null;

            var list = Sail.ManagerFactory.ProcessInstances.GetProcessInstance(startContext.BizPK);
            if (list == null)
                return null;

            foreach (var pi in list)
            {
                if (pi == null)
                    continue;
                if (!string.Equals(pi.ProcessId, jobInfo.ProcessId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (claimedAt.HasValue && pi.CreatedDateTime.HasValue
                    && pi.CreatedDateTime.Value < claimedAt.Value.AddSeconds(-5))
                    continue;
                return pi;
            }

            return null;
        }

        void MarkStartClaimSucceeded(string rowId, string processInstanceId)
        {
            var storage = Sail.Storages.GetRequired<ISignalConsumeStorage>();
            using var kit = Sail.UseRunSQL();
            storage.CasMarkSucceeded(kit, rowId, processInstanceId, Sail.Clock.Now);
        }

        void ReleaseStartClaim(string rowId)
        {
            if (string.IsNullOrWhiteSpace(rowId))
                return;
            var storage = Sail.Storages.GetRequired<ISignalConsumeStorage>();
            using var kit = Sail.UseRunSQL();
            storage.DeleteClaimed(kit, rowId);
        }

        readonly struct StartClaim
        {
            StartClaim(bool acquired, bool alreadyDone, string rowId, string message)
            {
                Acquired = acquired;
                AlreadyDone = alreadyDone;
                RowId = rowId;
                Message = message;
            }

            public bool Acquired { get; }
            public bool AlreadyDone { get; }
            public string RowId { get; }
            public string Message { get; }

            public static StartClaim Own(string rowId) => new(true, false, rowId, null);
            public static StartClaim Skip(string message) => new(false, true, null, message);
        }
        #endregion
    }
}
