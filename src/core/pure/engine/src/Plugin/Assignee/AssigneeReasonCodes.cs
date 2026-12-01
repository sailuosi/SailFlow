namespace sailflow.assignee
{
    /// <summary>R4：办理人管道可识别拒绝码（写入 <c>WfExecutedResult.ReasonCode</c>）。</summary>
    public static class AssigneeReasonCodes
    {
        /// <summary>节点无显式 Resolve ConfigPair（且无可用 Legacy 推断结果）。</summary>
        public const string AssigneeConfigMissing = "AssigneeConfigMissing";

        /// <summary>缺少或非法 selectModel（须 Fixed|Pick|Preselect；不做历史推断）。</summary>
        public const string AssigneeSelectModelInvalid = "AssigneeSelectModelInvalid";

        /// <summary>Mode=Fixed 但未配置 Scope Type。</summary>
        public const string AssigneeScopeTypeMissing = "AssigneeScopeTypeMissing";

        /// <summary>Mode=Preselect 但未挂 IPreselectAssigneeStore（硬失败）。</summary>
        public const string PreselectStoreMissing = "PreselectStoreMissing";

        /// <summary>Mode=Preselect Load 为空且未开 preselectFallback=Input（默认 Reject）。</summary>
        public const string PreselectEmpty = "PreselectEmpty";

        /// <summary>选人人数低于 minSelect。</summary>
        public const string SelectCountBelowMin = "SelectCountBelowMin";

        /// <summary>选人人数高于 maxSelect。</summary>
        public const string SelectCountAboveMax = "SelectCountAboveMax";

        /// <summary>预选写入方不在目标节点 allowPreselectFrom 内。</summary>
        public const string PreselectWriterNotAllowed = "PreselectWriterNotAllowed";

        /// <summary>Resolve Type 已配置但算人为空（且无显式 Fallback / NodePolicy 换人失败）。</summary>
        public const string AssigneeEmpty = "AssigneeEmpty";

        /// <summary>Resolve ConfigPair.Type 已配置但未注册对应 IAssigneeResolver。</summary>
        public const string AssigneeTypeUnregistered = "AssigneeTypeUnregistered";

        /// <summary>NodePolicy 空人=转管理员，但宿主未配置 ProcessAdminUserIds。</summary>
        public const string ProcessAdminNotConfigured = "ProcessAdminNotConfigured";

        /// <summary>NodePolicy 空人=指定人员，但 assignEmptyUserIds 为空。</summary>
        public const string AssignEmptyUsersMissing = "AssignEmptyUsersMissing";

        /// <summary>同人策略=换人，但未配置 assignStartResolveType。</summary>
        public const string SameAsStarterResolveTypeMissing = "SameAsStarterResolveTypeMissing";

        /// <summary>同人策略=换人，指定 Resolve Type 算人为空。</summary>
        public const string SameAsStarterResolveEmpty = "SameAsStarterResolveEmpty";

        /// <summary>同人策略=换部门负责人（deptBoss）未命中；兼容旧码，等同 SameAsStarterResolveEmpty。</summary>
        public const string SameAsStarterLeaderMissing = "SameAsStarterLeaderMissing";

        /// <summary>打了自动审批锚点但未挂 AnchorStore（禁止静默丢锚点）。</summary>
        public const string AutoApproveAnchorStoreMissing = "AutoApproveAnchorStoreMissing";

        /// <summary>会签/多实例子节点流出时无 LeaveJudge 配置且管道未处理。</summary>
        public const string LeaveConfigMissing = "LeaveConfigMissing";

        /// <summary>Leave Params 非法（如 vetoPolicy）；禁止当业务 NotPassed 走 RejectLane。</summary>
        public const string LeaveConfigInvalid = "LeaveConfigInvalid";

        /// <summary>attitudeModel=Vote 办结须态度 Yes|No|None。</summary>
        public const string VoteAttitudeRequired = "VoteAttitudeRequired";

        /// <summary>LeaveJudge Type 未注册。</summary>
        public const string LeaveTypeUnregistered = "LeaveTypeUnregistered";

        /// <summary>R10：自动审批锚点复核未过（不代办，回落手动）。</summary>
        public const string AutoApproveSkipped = "AutoApproveSkipped";

        /// <summary>R10：自动审批已尝试 Run 失败（回落手动）。</summary>
        public const string AutoApproveFailed = "AutoApproveFailed";

        /// <summary>R10：会签 SignTogether 不支持零 Performer 自动过（须有真人子实例）。</summary>
        public const string AssigneeAutoApproveNotForMultiSign = "AssigneeAutoApproveNotForMultiSign";

        /// <summary>会签 Collaborate/GroupCollaborate 任一否决，节点按驳回收口。</summary>
        public const string LeaveAnyVeto = "LeaveAnyVeto";

        /// <summary>队长模式：关卡身份全部拒绝。</summary>
        public const string CaptainGateRefused = "CaptainGateRefused";

        /// <summary>OrgRelative：source=Form 但 sourceField 缺值（禁止回落 Starter）。</summary>
        public const string OrgRelativeAnchorMissing = "OrgRelativeAnchorMissing";

        /// <summary>OrgRelative：未注入 IOrgDutyGraph。</summary>
        public const string OrgRelativeGraphMissing = "OrgRelativeGraphMissing";

        /// <summary>OrgRelative：Params.rule 非法或废弃笼统码。</summary>
        public const string OrgRelativeRuleInvalid = "OrgRelativeRuleInvalid";

        /// <summary>OrgRelative：*Job 规则缺 jobId/jobCode。</summary>
        public const string OrgRelativeJobIdMissing = "OrgRelativeJobIdMissing";
    }
}
