using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.utils;
using sailflow.hooks;
using sailflow.hosting;
using sailflow.data.HotShard;
using sailflow.log;
using sailflow.run;
using sailflow.storage;

namespace sailflow.data
{
    /// <summary>
    /// 节点转移轨迹（<see cref="TrackEntity"/> / <c>sf_track</c> / 白名单热分表）。
    /// 终态：无事务从 Client 取 kit；有事务只用传入的同一个 kit。
    /// </summary>
    public class TransitionInstanceManager : ITransitionInstanceManager
    {
        public TransitionInstanceManager(SailClient client)
        {
            Sail = client ?? throw new System.ArgumentNullException(nameof(client));
        }

        protected SailClient Sail { get; }

        protected ITransitionInstanceStorage Storage =>
            Sail.Storages.GetRequired<ITransitionInstanceStorage>();

        Exception FailThrow(Exception ex, string op, string detail = null)
        {
            SailFailLog.Exception(Sail, SailLogCategories.Engine, "Transition." + op, ex, detail);
            return ex;
        }

        ISailHotShardRouter Router => Sail.HotShard;

        #region Create
        public TrackEntity CreateTransitionInstanceObject(
            ProcessInstanceEntity processInstance,
            string transitionId,
            ActivityInstanceEntity fromActivityInstance,
            ActivityInstanceEntity toActivityInstance,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            FlowCommandContext context,
            byte conditionParseResult)
        {
            var entity = new TrackEntity
            {
                BizChannel = processInstance.BizChannel,
                BizPK = processInstance.BizPK,
                ProcessId = processInstance.ProcessId,
                ProcessInstanceId = processInstance.ProcessInstanceId,
                TransitionId = transitionId,
                TransitionType = (byte)transitionType,
                FlyingType = (byte)flyingType,
                FromActId = fromActivityInstance.ActivityId,
                FromActInstanceId = fromActivityInstance.ActivityInstanceId,
                FromActType = fromActivityInstance.ActivityType,
                FromActName = fromActivityInstance.ActivityName,
                ToActId = toActivityInstance.ActivityId,
                ToActInstanceId = toActivityInstance.ActivityInstanceId,
                ToActType = toActivityInstance.ActivityType,
                ToActName = toActivityInstance.ActivityName,
                ConditionParsedResult = conditionParseResult,
                CreatedUserId = context?.UserId,
                CreatedUserName = context?.UserName,
                CreatedDateTime = Sail.Clock.Now,
                TrackKind = TrackKinds.Transition,
                TaskId = context?.TaskId
            };
            ApplyTraceFromContext(entity, context);
            // 节点配了 groupKey（且墙有效开启）时，一切办理动词落轨均带分组；墙上显隐由前端 wallVerbs 判定
            ApplyOpinionFromProcessModel(entity, processInstance, fromActivityInstance);
            StripRelayHopTrace(entity, fromActivityInstance);
            return entity;
        }

        internal static void StripRelayHopTrace(TrackEntity entity, ActivityInstanceEntity fromActivityInstance)
        {
            if (entity == null || fromActivityInstance?.ActivityType == null)
                return;
            var t = fromActivityInstance.ActivityType.Value;
            if (t != (short)ActivityTypeEnum.GatewayNode
                && t != (short)ActivityTypeEnum.ServiceNode
                && t != (short)ActivityTypeEnum.AIServiceNode
                && t != (short)ActivityTypeEnum.ScriptNode)
                return;
            entity.Msg = null;
            entity.Attitude = null;
            entity.GroupKey = null;
            entity.GroupTitleSnapshot = null;
            entity.VerbId = null;
            entity.TaskId = null;
        }

        /// <summary>
        /// 从命令上下文填充意见/单位/批示等痕迹字段（发送始终落轨；有批示则同条带 GroupKey）。
        /// </summary>
        public static void ApplyTraceFromContext(TrackEntity entity, FlowCommandContext context)
        {
            if (entity == null || context == null)
                return;

            if (string.IsNullOrWhiteSpace(entity.Msg))
                entity.Msg = PickComment(context);

            if (string.IsNullOrWhiteSpace(entity.TaskId) && !string.IsNullOrWhiteSpace(context.TaskId))
                entity.TaskId = context.TaskId;

            if (string.IsNullOrWhiteSpace(entity.UnitId))
            {
                entity.UnitId = FirstNonEmpty(
                    context.StartUnitId,
                    context.CompanyId,
                    Pick(context, TrackContextKeys.UnitId));
            }
            if (string.IsNullOrWhiteSpace(entity.UnitCode))
                entity.UnitCode = FirstNonEmpty(context.StartUnitCode, Pick(context, TrackContextKeys.UnitCode));
            if (string.IsNullOrWhiteSpace(entity.UnitName))
                entity.UnitName = FirstNonEmpty(context.StartUnitName, Pick(context, TrackContextKeys.UnitName));

            // GroupKey / 组标题优先由流程定义解析（ApplyOpinionFromProcessModel）；此处仅作 Conditions 回落
            if (string.IsNullOrWhiteSpace(entity.GroupKey))
                entity.GroupKey = Pick(context, TrackContextKeys.GroupKey);
            if (string.IsNullOrWhiteSpace(entity.GroupTitleSnapshot))
                entity.GroupTitleSnapshot = Pick(context, TrackContextKeys.GroupTitle);

            if (string.IsNullOrWhiteSpace(entity.Attitude))
            {
                entity.Attitude = FirstNonEmpty(
                    Pick(context, TrackContextKeys.Attitude),
                    Pick(context, TrackContextKeys.OpinionAttitude));
            }

            // P1-R3-4：sail.trackSource / sail.authVerified 仅 AdminOps（Job/Host Elevate）可信；客户端伪造忽略
            if (string.IsNullOrWhiteSpace(entity.Source) && context.AdminOps == true)
                entity.Source = Pick(context, TrackContextKeys.TrackSource);
            if (string.IsNullOrWhiteSpace(entity.Source))
                entity.Source = TrackSources.User;

            if (string.IsNullOrWhiteSpace(entity.VerbId))
                entity.VerbId = Pick(context, TrackContextKeys.VerbId);
            if (string.IsNullOrWhiteSpace(entity.VerbId) && context.CommandOperation is FlowOperation op)
                entity.VerbId = op.ToString();

            if (string.IsNullOrWhiteSpace(entity.SignPicUrl))
            {
                entity.SignPicUrl = FirstNonEmpty(
                    Pick(context, TrackContextKeys.SailSignPicUrl),
                    Pick(context, TrackContextKeys.SignPicUrl));
            }

            if (string.IsNullOrWhiteSpace(entity.ReplyToTrackId))
                entity.ReplyToTrackId = Pick(context, TrackContextKeys.ReplyToTrackId);

            if (entity.AuthVerified == null && context.AdminOps == true)
            {
                var auth = Pick(context, TrackContextKeys.AuthVerified);
                if (!string.IsNullOrWhiteSpace(auth)
                    && (auth == "1"
                        || string.Equals(auth, "true", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(auth, "yes", StringComparison.OrdinalIgnoreCase)))
                    entity.AuthVerified = 1;
            }

            if (string.IsNullOrWhiteSpace(entity.MentionsJson))
            {
                var mentions = Pick(context, TrackContextKeys.Mentions);
                if (!string.IsNullOrWhiteSpace(mentions))
                    entity.MentionsJson = mentions.Trim();
            }

            if (string.IsNullOrWhiteSpace(entity.TrackKind))
                entity.TrackKind = TrackKinds.Transition;

            // 系统代办：落款固定「系统」（Source 角标另存）
            if (!string.IsNullOrWhiteSpace(entity.Source)
                && !string.Equals(entity.Source, TrackSources.User, StringComparison.OrdinalIgnoreCase))
                entity.CreatedUserName = TrackSources.SystemDisplayName;
        }

        /// <summary>
        /// 从已发布流程模型读批示区：墙有效开启且源节点配了 groupKey → 写入本条轨（全 TransitionType）。
        /// 定义优先于 Conditions，避免客户端伪造分组。墙上动词显隐由前端 wallVerbs 判定。
        /// </summary>
        void ApplyOpinionFromProcessModel(
            TrackEntity entity,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance)
        {
            if (entity == null || processInstance == null || fromActivityInstance == null)
                return;
            if (string.IsNullOrWhiteSpace(processInstance.ProcessId)
                || string.IsNullOrWhiteSpace(fromActivityInstance.ActivityId))
                return;

            try
            {
                var version = string.IsNullOrWhiteSpace(processInstance.Version)
                    ? "1"
                    : processInstance.Version;
                var model = Sail.ProcessModelFactory?.CreateByProcess(processInstance.ProcessId, version);
                var wall = model?.Process?.OpinionWall;
                if (wall == null || !wall.IsEffectivelyEnabled)
                    return;

                var fromAct = model.GetActivity(fromActivityInstance.ActivityId);
                var policy = fromAct?.OpinionPolicy;
                if (policy == null || string.IsNullOrWhiteSpace(policy.GroupKey))
                    return;

                entity.GroupKey = policy.GroupKey.Trim();
                var title = wall.Groups?
                    .FirstOrDefault(g =>
                        string.Equals(g.Key, entity.GroupKey, StringComparison.OrdinalIgnoreCase))
                    ?.Title;
                if (!string.IsNullOrWhiteSpace(title))
                    entity.GroupTitleSnapshot = title;
            }
            catch (Exception ex)
            {
                SailFailLog.Interrupt(Sail, SailLogCategories.Engine, "OpinionGroupKey",
                    "resolve opinion GroupKey failed: {0}", ex.Message);
            }
        }

        static string PickComment(FlowCommandContext context)
            => TrackComment.Pick(context);

        static string Pick(FlowCommandContext context, string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return null;
            if (context.DynamicVariables != null
                && context.DynamicVariables.TryGetValue(key, out var dyn)
                && !string.IsNullOrWhiteSpace(dyn))
                return dyn;
            if (context.Conditions != null
                && context.Conditions.TryGetValue(key, out var cond)
                && !string.IsNullOrWhiteSpace(cond))
                return cond;
            return null;
        }

        static string FirstNonEmpty(params string[] values)
        {
            if (values == null)
                return null;
            foreach (var v in values)
            {
                if (!string.IsNullOrWhiteSpace(v))
                    return v;
            }
            return null;
        }
        #endregion

        #region Insert / Delete

        public string Insert(SQLBuilder kit, TrackEntity entity)
        {
            var table = Router.ResolveTransitionTable(entity?.ProcessId);
            var id = Storage.Insert(kit, entity, table);
            TrySupersedeForShowLatest(kit, entity, table);
            return id;
        }

        /// <summary>
        /// 节点 sameUserMode=ShowLatest 时，同实例同人同组旧批示轨写入 SupersededById。
        /// </summary>
        void TrySupersedeForShowLatest(SQLBuilder kit, TrackEntity entity, string physicalTable)
        {
            if (kit == null || entity == null)
                return;
            if (string.IsNullOrWhiteSpace(entity.GroupKey)
                || string.IsNullOrWhiteSpace(entity.TrackId)
                || string.IsNullOrWhiteSpace(entity.CreatedUserId)
                || string.IsNullOrWhiteSpace(entity.ProcessInstanceId)
                || string.IsNullOrWhiteSpace(entity.ProcessId)
                || string.IsNullOrWhiteSpace(entity.FromActId))
                return;

            try
            {
                var version = "1";
                try
                {
                    var pi = Sail.Storages.GetRequired<IProcessInstanceStorage>()
                        .GetById(kit, entity.ProcessInstanceId);
                    if (!string.IsNullOrWhiteSpace(pi?.Version))
                        version = pi.Version;
                }
                catch
                {
                    /* 版本回落 1 */
                }

                var model = Sail.ProcessModelFactory?.CreateByProcess(entity.ProcessId, version);
                var policy = model?.GetActivity(entity.FromActId)?.OpinionPolicy;
                if (policy == null
                    || !string.Equals(policy.SameUserMode, "ShowLatest", StringComparison.OrdinalIgnoreCase))
                    return;

                Storage.MarkSupersededByUserGroup(
                    kit,
                    physicalTable,
                    entity.ProcessInstanceId,
                    entity.GroupKey,
                    entity.CreatedUserId,
                    entity.TrackId);
            }
            catch (Exception ex)
            {
                SailFailLog.Interrupt(Sail, SailLogCategories.Engine, "OpinionShowLatest",
                    "supersede failed: {0}", ex.Message);
            }
        }

        #endregion

        #region Query


        public TrackEntity GetEndTransition(string bizChannel, string bizPK, string processId)
        {
            var nodeList = GetTransitonInstance(bizPK, processId, ActivityTypeEnum.EndNode).ToList();
            if (nodeList == null || nodeList.Count == 0)
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("transitioninstancemanager.entrust.error")), "GetEndTransition");
            return nodeList[0];
        }

        public TrackEntity GetLastTaskTransition(string bizChannel, string bizPK, string processId)
        {
            var kit = Sail.UseRunSQL();
            return GetLastTaskTransition(kit, bizChannel, bizPK, processId);
        }

        public TrackEntity GetLastTaskTransition(SQLBuilder kit, string bizChannel, string bizPK, string processId)
        {
            var nodeList = GetWorkItemTransitonInstance(kit, bizPK, processId).ToList();
            if (nodeList.Count == 0)
                throw FailThrow(new WorkflowException(
                    Sail.Messages.GetEngineMessage("transitioninstancemanager.getlasttasktransition.error")), "GetLastTaskTransition");
            return nodeList[0];
        }

        public IEnumerable<TrackEntity> GetWorkItemTransitonInstance(string bizPK, string processId)
        {
            var kit = Sail.UseRunSQL();
            return GetWorkItemTransitonInstance(kit, bizPK, processId);
        }

        public IEnumerable<TrackEntity> GetWorkItemTransitonInstance(
            SQLBuilder kit, string bizPK, string processId)
        {
            return TrackKinds.GraphTracks(QueryWithFallback(kit, processId,
                table => Storage.ListWorkItemByBiz(kit, table, bizPK, processId)?.ToList()
                         ?? new List<TrackEntity>())).ToList();
        }

        public IEnumerable<TrackEntity> GetTransitonInstance(
            string bizPK, string processId, ActivityTypeEnum toActivityType)
        {
            var kit = Sail.UseRunSQL();
            return GetTransitonInstance(kit, bizPK, processId, toActivityType);
        }

        public IEnumerable<TrackEntity> GetTransitonInstance(
            SQLBuilder kit, string bizPK, string processId, ActivityTypeEnum toActivityType)
        {
            return TrackKinds.GraphTracks(QueryWithFallback(kit, processId,
                table => Storage.ListByBizAndToActType(
                             kit, table, bizPK, processId, (short)toActivityType)?.ToList()
                         ?? new List<TrackEntity>())).ToList();
        }

        public IEnumerable<TrackEntity> GetTransitionInstanceList(
            string bizPK, string processId, string version)
        {
            IEnumerable<TrackEntity> list = new List<TrackEntity>();
            var pim = Sail.ProcessInstances;
            var pi = pim.GetProcessInstanceCurrent(bizPK, processId, version);
            if (pi != null)
                list = TrackKinds.GraphTracks(
                    GetTransitionInstanceListByProcessInstance(bizPK, processId, pi.ProcessInstanceId));
            return list;
        }

        public IEnumerable<TrackEntity> GetTransitionInstanceListByProcessInstance(
            string bizPK, string processId, string processInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetTransitionInstanceListByProcessInstance(kit, bizPK, processId, processInstanceId);
        }

        public IEnumerable<TrackEntity> GetTransitionInstanceListByProcessInstance(
            SQLBuilder kit, string bizPK, string processId, string processInstanceId)
        {
            return QueryWithFallback(kit, processId,
                table => Storage.ListByProcessInstance(
                             kit, table, bizPK, processId, processInstanceId)?.ToList()
                         ?? new List<TrackEntity>());
        }

        public IEnumerable<TrackEntity> GetOpinionWallTracks(
            string bizPK, string processId, string processInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetOpinionWallTracks(kit, bizPK, processId, processInstanceId);
        }

        /// <summary>
        /// 批示墙轨：有 GroupKey；ShowLatest 已盖替（SupersededById 非空）不上墙（时间线仍见全量）。
        /// </summary>
        public IEnumerable<TrackEntity> GetOpinionWallTracks(
            SQLBuilder kit, string bizPK, string processId, string processInstanceId)
        {
            return GetTransitionInstanceListByProcessInstance(kit, bizPK, processId, processInstanceId)
                .Where(t => t != null
                    && !string.IsNullOrWhiteSpace(t.GroupKey)
                    && string.IsNullOrWhiteSpace(t.SupersededById))
                .OrderBy(t => t.CreatedDateTime)
                .ToList();
        }

        public int InvalidateOpinionTracksByFromActivityInstance(
            SQLBuilder kit, string processId, string fromActivityInstanceId)
        {
            if (kit == null || string.IsNullOrWhiteSpace(fromActivityInstanceId))
                return 0;

            var n = 0;
            var primary = Router.ResolveTransitionTable(processId);
            try
            {
                n += Storage.InvalidateOpinionTracksByFromActivityInstance(
                    kit, primary, fromActivityInstanceId);
            }
            catch
            {
                /* 分表未建时忽略 */
            }

            if (Router.IsSharded(processId))
            {
                var def = Router.DefaultTransitionTable;
                if (!string.Equals(primary, def, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        n += Storage.InvalidateOpinionTracksByFromActivityInstance(
                            kit, def, fromActivityInstanceId);
                    }
                    catch
                    {
                        /* ignore */
                    }
                }
            }
            return n;
        }

        public string InsertOpinionTrack(
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            string groupKey,
            string groupTitle = null)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            if (processInstance == null)
                throw new ArgumentNullException(nameof(processInstance));
            if (activityInstance == null)
                throw new ArgumentNullException(nameof(activityInstance));
            if (string.IsNullOrWhiteSpace(groupKey))
                throw new ArgumentException("GroupKey required for Opinion track.", nameof(groupKey));

            var entity = new TrackEntity
            {
                BizChannel = processInstance.BizChannel,
                BizPK = processInstance.BizPK,
                ProcessId = processInstance.ProcessId,
                ProcessInstanceId = processInstance.ProcessInstanceId,
                TransitionId = null,
                TransitionType = null,
                FlyingType = (byte)TransitionFlyingTypeEnum.NotFlying,
                FromActId = activityInstance.ActivityId,
                FromActInstanceId = activityInstance.ActivityInstanceId,
                FromActType = activityInstance.ActivityType,
                FromActName = activityInstance.ActivityName,
                // 无真实连线：to 侧挂同一活动实例，避免空 FK 干扰查询
                ToActId = activityInstance.ActivityId,
                ToActInstanceId = activityInstance.ActivityInstanceId,
                ToActType = activityInstance.ActivityType,
                ToActName = activityInstance.ActivityName,
                ConditionParsedResult = null,
                CreatedUserId = context?.UserId,
                CreatedUserName = context?.UserName,
                CreatedDateTime = Sail.Clock.Now,
                TrackKind = TrackKinds.Opinion,
                TaskId = context?.TaskId,
                GroupKey = groupKey.Trim(),
                GroupTitleSnapshot = string.IsNullOrWhiteSpace(groupTitle) ? null : groupTitle.Trim(),
                RecordStatusInvalid = 0
            };
            ApplyTraceFromContext(entity, context);
            // 定义/调用方已给定 GroupKey，禁止 Conditions 覆盖为空
            entity.GroupKey = groupKey.Trim();
            if (!string.IsNullOrWhiteSpace(groupTitle))
                entity.GroupTitleSnapshot = groupTitle.Trim();
            entity.TrackKind = TrackKinds.Opinion;
            return Insert(kit, entity);
        }

        public string InsertCommandTrack(
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity activityInstance,
            FlowCommandContext context,
            string trackKind,
            string verbId = null,
            string targetsJson = null)
        {
            if (kit == null)
                throw new ArgumentNullException(nameof(kit));
            if (processInstance == null)
                throw new ArgumentNullException(nameof(processInstance));
            if (activityInstance == null)
                throw new ArgumentNullException(nameof(activityInstance));
            if (string.IsNullOrWhiteSpace(trackKind))
                throw new ArgumentException("TrackKind required for command track.", nameof(trackKind));

            var entity = new TrackEntity
            {
                BizChannel = processInstance.BizChannel,
                BizPK = processInstance.BizPK,
                ProcessId = processInstance.ProcessId,
                ProcessInstanceId = processInstance.ProcessInstanceId,
                TransitionId = null,
                TransitionType = null,
                FlyingType = (byte)TransitionFlyingTypeEnum.NotFlying,
                FromActId = activityInstance.ActivityId,
                FromActInstanceId = activityInstance.ActivityInstanceId,
                FromActType = activityInstance.ActivityType,
                FromActName = activityInstance.ActivityName,
                ToActId = activityInstance.ActivityId,
                ToActInstanceId = activityInstance.ActivityInstanceId,
                ToActType = activityInstance.ActivityType,
                ToActName = activityInstance.ActivityName,
                ConditionParsedResult = null,
                CreatedUserId = context?.UserId,
                CreatedUserName = context?.UserName,
                CreatedDateTime = Sail.Clock.Now,
                TrackKind = trackKind.Trim(),
                TaskId = context?.TaskId,
                RecordStatusInvalid = 0
            };
            ApplyTraceFromContext(entity, context);
            ApplyOpinionFromProcessModel(entity, processInstance, activityInstance);
            // 宿主 sail.verbId 已由 ApplyTraceFromContext 写入；此处只作空值回落
            if (string.IsNullOrWhiteSpace(entity.VerbId) && !string.IsNullOrWhiteSpace(verbId))
                entity.VerbId = verbId.Trim();
            if (!string.IsNullOrWhiteSpace(targetsJson))
                entity.TargetsJson = targetsJson.Trim();
            entity.TrackKind = trackKind.Trim();
            entity.TransitionType = null;
            entity.TransitionId = null;
            return Insert(kit, entity);
        }

        public IList<ActivityInstanceEntity> GetTargetActivityInstanceList(string fromActivityInstanceId)
        {
            var kit = Sail.UseRunSQL();
            return GetTargetActivityInstanceList(kit, fromActivityInstanceId);
        }

        public IList<ActivityInstanceEntity> GetTargetActivityInstanceList(SQLBuilder kit, string fromActivityInstanceId)
        {
            var targetIDs = GetTargetActivityInstanceIDs(kit, fromActivityInstanceId);
            var ids = new List<string>();
            if (targetIDs != null)
            {
                foreach (var x in targetIDs)
                {
                    var s = x?.ToString();
                    if (!string.IsNullOrWhiteSpace(s))
                        ids.Add(s);
                }
            }

            return Sail.Storages.GetRequired<IActivityInstanceStorage>().ListByIds(kit, ids);
        }

        /// <summary>同库同事务的新 kit，避免链式 select 状态互相污染。</summary>
        private IList<dynamic> GetTargetActivityInstanceIDs(SQLBuilder kit, string fromActivityInstanceId)
        {
            var processId = ResolveProcessIdFromActivity(kit, fromActivityInstanceId);
            var transitions = TrackKinds.GraphTracks(QueryWithFallback(kit, processId,
                table => Storage.ListByFromActivityInstance(kit, table, fromActivityInstanceId)?.ToList()
                         ?? new List<TrackEntity>()));

            var targetIDs = new List<dynamic>();
            foreach (var trans in transitions)
            {
                if (trans.ToActType == (int)ActivityTypeEnum.GatewayNode)
                    targetIDs.AddRange(GetTargetActivityInstanceIDs(kit, trans.ToActInstanceId));
                else
                    targetIDs.Add(trans.ToActInstanceId);
            }
            return targetIDs;
        }

        private string ResolveProcessIdFromActivity(SQLBuilder kit, string activityInstanceId)
        {
            return Sail.Storages.GetRequired<IActivityInstanceStorage>()
                .GetProcessId(kit, activityInstanceId);
        }

        /// <summary>
        /// 白名单分表优先；再合并默认表同条件行（启用瞬间旧数据仍在默认表）。
        /// </summary>
        private List<TrackEntity> QueryWithFallback(
            SQLBuilder kit,
            string processId,
            Func<string, List<TrackEntity>> query)
        {
            var primary = Router.ResolveTransitionTable(processId);
            List<TrackEntity> rows;
            try
            {
                rows = query(primary) ?? new List<TrackEntity>();
            }
            catch
            {
                rows = new List<TrackEntity>();
            }

            if (!Router.IsSharded(processId))
                return rows;

            var def = Router.DefaultTransitionTable;
            if (string.Equals(primary, def, StringComparison.OrdinalIgnoreCase))
                return rows;

            List<TrackEntity> legacy;
            try
            {
                legacy = query(def) ?? new List<TrackEntity>();
            }
            catch
            {
                return rows;
            }

            if (legacy.Count == 0)
                return rows;

            var seen = new HashSet<string>(rows.Where(x => !string.IsNullOrWhiteSpace(x.TrackId)).Select(x => x.TrackId));
            foreach (var row in legacy)
            {
                if (!string.IsNullOrWhiteSpace(row.TrackId) && seen.Contains(row.TrackId))
                    continue;
                rows.Add(row);
            }
            return rows;
        }

        #endregion
    }
}
