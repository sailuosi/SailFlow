namespace sailflow.utils
{
    /// <summary>
    /// 轨迹种类短码（写入 <see cref="sailflow.data.TrackEntity.TrackKind"/> / <c>ti_kind</c>）。
    /// 与 <see cref="TransitionTypeEnum"/> 正交：后者是连线语义，本码区分流转轨与纯批示。
    /// </summary>
    public static class TrackKinds
    {
        /// <summary>办理/流转轨（发送、退回等）；缺省。</summary>
        public const string Transition = "Transition";

        /// <summary>直写纯批示（不推进流程；无真实连线语义）。</summary>
        public const string Opinion = "Opinion";
    }
}
