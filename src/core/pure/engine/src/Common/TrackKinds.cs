using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.data;

namespace sailflow.utils
{
    /// <summary>
    /// 轨迹种类短码（写入 <see cref="TrackEntity.TrackKind"/> / <c>ti_kind</c>）。
    /// 与 <see cref="TransitionTypeEnum"/> 正交：种类跟 Lane 族，转移类型只记连线方向。
    /// </summary>
    public static class TrackKinds
    {
        /// <summary>流转族（发送、退回、加签、未离岗通过等）；缺省。</summary>
        public const string Transition = "Transition";

        /// <summary>改人席位族（转办、委派、沟通、认领、催办等）。</summary>
        public const string Assignee = "Assignee";

        /// <summary>生命周期族（挂起、恢复、取消、作废、终止）。</summary>
        public const string Lifecycle = "Lifecycle";

        /// <summary>抄送（不进三族）。</summary>
        public const string Copyto = "Copyto";

        /// <summary>直写纯批示（不推进流程；无真实连线语义）。</summary>
        public const string Opinion = "Opinion";

        /// <summary>
        /// 图上的边：Kind 空或 Transition，且 TransitionType 有值。
        /// 无边行（加签、中间票、Assignee、Lifecycle、Copyto、Opinion）不当边。
        /// </summary>
        public static bool IsGraphTrack(TrackEntity track)
        {
            if (track == null || !track.TransitionType.HasValue)
                return false;
            if (string.IsNullOrWhiteSpace(track.TrackKind))
                return true;
            return string.Equals(track.TrackKind, Transition, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>从全量痕迹中筛出连线语义行。</summary>
        public static IEnumerable<TrackEntity> GraphTracks(IEnumerable<TrackEntity> tracks)
            => tracks == null
                ? Enumerable.Empty<TrackEntity>()
                : tracks.Where(IsGraphTrack);

        /// <summary>
        /// 撤回时该席被收回的办理：发送连线、墙上 Transition/Opinion、无边 Run。
        /// 转办、加签、生命周期、抄送不作废。
        /// </summary>
        public static bool ShouldInvalidateOnWithdraw(TrackEntity track)
        {
            if (track == null || string.IsNullOrWhiteSpace(track.TrackId))
                return false;
            if (track.RecordStatusInvalid == 1)
                return false;

            var kind = track.TrackKind;
            var transitionFamily = string.IsNullOrWhiteSpace(kind)
                || string.Equals(kind, Transition, StringComparison.OrdinalIgnoreCase);
            var opinion = string.Equals(kind, Opinion, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(track.GroupKey) && (transitionFamily || opinion))
                return true;

            if (transitionFamily && track.TransitionType is byte tt
                && (tt == (byte)TransitionTypeEnum.Forward || tt == (byte)TransitionTypeEnum.Loop))
                return true;

            return transitionFamily
                && !track.TransitionType.HasValue
                && string.Equals(track.VerbId, "Run", StringComparison.OrdinalIgnoreCase);
        }
    }
}
