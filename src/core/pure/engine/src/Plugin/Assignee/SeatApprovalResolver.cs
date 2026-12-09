#nullable enable
using System;
using System.Collections.Generic;
using sailflow.run;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.assignee
{
    /// <summary>
    /// 办结前席位意图：Vote 三态 / Custom seatEffect / 缺省 Agreed。
    /// Leave 只认写出的 ApprovalStatus；态度仍可并行进墙。
    /// </summary>
    public static class SeatApprovalResolver
    {
        /// <summary>
        /// AttitudeModelVote。
        /// </summary>
        public const string AttitudeModelVote = "Vote";
        /// <summary>
        /// VoteYes。
        /// </summary>
        public const string VoteYes = "Yes";
        /// <summary>
        /// VoteNo。
        /// </summary>
        public const string VoteNo = "No";
        /// <summary>
        /// VoteNone。
        /// </summary>
        public const string VoteNone = "None";

        /// <summary>
        /// 解析本次办结应写入的席位状态。
        /// Vote：必须 Yes|No|None（兼容 Agree/Disagree/Abstain）；缺省/未知抛 <see cref="AssigneeReasonCodes.VoteAttitudeRequired"/>。
        /// Custom：仅认匹配态度的显式 seatEffect；否则 Agreed（不按态度码兜底 MapVote）。
        /// </summary>
        public static ApprovalStatusEnum Resolve(
            ActivityResource? resource,
            Activity? activity)
        {
            var code = ReadAttitudeCode(resource);
            var policy = activity?.OpinionPolicy;
            var model = policy?.AttitudeModel?.Trim();

            if (string.Equals(model, AttitudeModelVote, StringComparison.OrdinalIgnoreCase))
                return MapVoteRequired(code);

            if (!string.IsNullOrWhiteSpace(code) && policy?.Attitudes != null)
            {
                foreach (var att in policy.Attitudes)
                {
                    if (att == null || string.IsNullOrWhiteSpace(att.Code))
                        continue;
                    if (!string.Equals(att.Code.Trim(), code, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (TryMapSeatEffect(att.SeatEffect, out var fromEffect))
                        return fromEffect;
                    break;
                }
            }

            return ApprovalStatusEnum.Agreed;
        }

        /// <summary>
        /// ReadAttitudeCode。
        /// </summary>
        public static string? ReadAttitudeCode(ActivityResource? resource)
        {
            if (resource == null)
                return null;

            string? Pick(IDictionary<string, string>? bag, string key)
            {
                if (bag == null)
                    return null;
                if (!bag.TryGetValue(key, out var v) || string.IsNullOrWhiteSpace(v))
                    return null;
                return v.Trim();
            }

            var fromConditions = Pick(resource.ConditionKeyValuePair, TrackContextKeys.OpinionAttitude)
                ?? Pick(resource.ConditionKeyValuePair, TrackContextKeys.Attitude)
                ?? Pick(resource.Context?.Conditions, TrackContextKeys.OpinionAttitude)
                ?? Pick(resource.Context?.Conditions, TrackContextKeys.Attitude)
                ?? Pick(resource.Context?.DynamicVariables, TrackContextKeys.Attitude)
                ?? Pick(resource.Context?.DynamicVariables, TrackContextKeys.OpinionAttitude);

            return fromConditions;
        }

        static ApprovalStatusEnum MapVoteRequired(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.VoteAttitudeRequired,
                    "attitudeModel=Vote requires attitude Yes|No|None. ReasonCode="
                    + AssigneeReasonCodes.VoteAttitudeRequired);
            }

            if (TryMapVote(code, out var status))
                return status;

            throw new WfAssigneeException(
                AssigneeReasonCodes.VoteAttitudeRequired,
                $"attitudeModel=Vote unknown attitude '{code}'. Use Yes|No|None. ReasonCode="
                + AssigneeReasonCodes.VoteAttitudeRequired);
        }

        static bool TryMapVote(string code, out ApprovalStatusEnum status)
        {
            status = ApprovalStatusEnum.Agreed;
            if (string.Equals(code, VoteYes, StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "Agree", StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "Agreed", StringComparison.OrdinalIgnoreCase))
            {
                status = ApprovalStatusEnum.Agreed;
                return true;
            }

            if (string.Equals(code, VoteNo, StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "Disagree", StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "Refuse", StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "Refused", StringComparison.OrdinalIgnoreCase))
            {
                status = ApprovalStatusEnum.Refused;
                return true;
            }

            if (string.Equals(code, VoteNone, StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "Abstain", StringComparison.OrdinalIgnoreCase))
            {
                status = ApprovalStatusEnum.Abstain;
                return true;
            }

            return false;
        }

        static bool TryMapSeatEffect(string? raw, out ApprovalStatusEnum status)
        {
            status = ApprovalStatusEnum.Agreed;
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            var t = raw.Trim();
            if (string.Equals(t, "Agreed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "Agree", StringComparison.OrdinalIgnoreCase))
            {
                status = ApprovalStatusEnum.Agreed;
                return true;
            }
            if (string.Equals(t, "Refused", StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "Refuse", StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "Disagree", StringComparison.OrdinalIgnoreCase))
            {
                status = ApprovalStatusEnum.Refused;
                return true;
            }
            if (string.Equals(t, "Abstain", StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "None", StringComparison.OrdinalIgnoreCase))
            {
                status = ApprovalStatusEnum.Abstain;
                return true;
            }
            return false;
        }
    }
}
