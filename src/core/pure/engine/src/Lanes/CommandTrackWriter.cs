using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.lanes
{
    /// <summary>Lane 成功后写无连线办理痕迹。</summary>
    internal static class CommandTrackWriter
    {
        public static void Write(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            ActivityInstanceEntity activityInstance,
            string trackKind,
            string verbId = null)
        {
            if (sail == null || kit == null || string.IsNullOrWhiteSpace(processInstanceId))
                return;

            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            if (pi == null)
                return;

            var ai = activityInstance ?? ResolveHangActivity(sail, kit, processInstanceId, context);
            if (ai == null)
                return;

            sail.ManagerFactory.Transitions.InsertCommandTrack(
                kit,
                pi,
                ai,
                context,
                trackKind,
                verbId,
                TrackTargets.FromContext(context));
        }

        public static HashSet<string> SnapshotGraphTrackIds(
            SailClient sail,
            SQLBuilder kit,
            ProcessInstanceEntity processInstance)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (sail == null || processInstance == null)
                return set;
            var tracks = kit != null
                ? sail.ManagerFactory.Transitions.GetTransitionInstanceListByProcessInstance(
                    kit, processInstance.BizPK, processInstance.ProcessId, processInstance.ProcessInstanceId)
                : sail.ManagerFactory.Transitions.GetTransitionInstanceListByProcessInstance(
                    processInstance.BizPK, processInstance.ProcessId, processInstance.ProcessInstanceId);
            if (tracks == null)
                return set;
            foreach (var t in tracks)
            {
                if (TrackKinds.IsGraphTrack(t) && !string.IsNullOrWhiteSpace(t.TrackId))
                    set.Add(t.TrackId);
            }
            return set;
        }

        public static bool HasNewGraphTrack(
            SailClient sail,
            SQLBuilder kit,
            ProcessInstanceEntity processInstance,
            HashSet<string> beforeIds)
        {
            if (sail == null || processInstance == null)
                return false;
            var tracks = sail.ManagerFactory.Transitions.GetTransitionInstanceListByProcessInstance(
                kit, processInstance.BizPK, processInstance.ProcessId, processInstance.ProcessInstanceId);
            if (tracks == null)
                return false;
            foreach (var t in tracks)
            {
                if (!TrackKinds.IsGraphTrack(t) || string.IsNullOrWhiteSpace(t.TrackId))
                    continue;
                if (beforeIds == null || !beforeIds.Contains(t.TrackId))
                    return true;
            }
            return false;
        }

        public static ActivityInstanceEntity ResolveHangActivity(
            SailClient sail,
            SQLBuilder kit,
            string processInstanceId,
            FlowCommandContext context)
        {
            if (sail == null || kit == null)
                return null;

            var taskId = context?.TaskId;
            if (!string.IsNullOrWhiteSpace(taskId))
            {
                var view = sail.ManagerFactory.Tasks.GetTaskView(kit, taskId);
                if (view != null && !string.IsNullOrWhiteSpace(view.ActivityInstanceId))
                {
                    var fromTask = sail.ManagerFactory.Activities.GetById(kit, view.ActivityInstanceId);
                    if (fromTask != null)
                        return fromTask;
                }
            }

            if (string.IsNullOrWhiteSpace(processInstanceId))
                return null;

            var list = sail.ManagerFactory.Activities.GetActivityInstanceList(kit, processInstanceId);
            if (list == null || list.Count == 0)
                return null;

            var open = list
                .Where(a => a != null
                    && (a.ActivityState == (short)ActivityStateEnum.Ready
                        || a.ActivityState == (short)ActivityStateEnum.Running))
                .OrderByDescending(a => a.CreatedDateTime)
                .FirstOrDefault();
            if (open != null)
                return open;

            return list
                .Where(a => a != null)
                .OrderByDescending(a => a.CreatedDateTime)
                .FirstOrDefault();
        }
    }
}
