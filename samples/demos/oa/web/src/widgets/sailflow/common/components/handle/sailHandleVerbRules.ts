/**
 * 办理条可见动词与按钮约束。单笔办理条与批量面板共用。
 */
import {
  buttonDisplayName,
  buttonFlexOrder,
  buttonMatchesPlat,
  buttonMatchesRole,
  buttonSettingOf,
  isButtonEnabled,
  isMorePriority,
  mergeButtonsSetting,
  resolveButtonElType,
  resolveButtonPriority,
  type SailButtonElType,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import { normalizePickerScopeType } from '@sail/utils/nextNodeScope';
import { pickField } from '@sail/utils/sailResult';
import { decodeFields } from '@sail/utils/formCreate';
import { normalizeFieldMode } from '@sail/utils/fieldModes';

export type SailAttitudeOpt = {
  code: string;
  label: string;
  bindVerb?: string;
  varKey?: string;
  defaultComment?: string;
};

export type SailHandleVerbContext = {
  canHandle: boolean;
  showApprove: boolean;
  showWithdraw: boolean;
  showResend: boolean;
  showClose: boolean;
  showJump: boolean;
  assigneeRole?: number | null;
  consultPending: boolean;
  buttonsSetting?: SailButtonSetting[] | null;
  opinionPolicy?: Record<string, unknown> | null;
  removableAssigneeCount: number;
  previousNodeCount: number;
};

export const SAIL_CONFIRM_VERBS = [
  'TakeOn',
  'RecallConsult',
  'Resend',
  'Revise',
  'Withdraw',
  'Close',
  'Terminate',
  'Discard',
  'Reverse'
] as const;

export const SAIL_BATCH_VERB_ORDER = [
  'Approve',
  'VoteSubmit',
  'Reject',
  'SendBack',
  'Transfer',
  'Delegate',
  'SignForward',
  'AddAssignee',
  'AddAssist',
  'AddInform',
  'RemoveAssignee',
  'ChangeAssignee',
  'Consult',
  'Acknowledge',
  'RecallConsult',
  'Copyto',
  'Urge',
  'TakeOn',
  'Resend',
  'Jump',
  'Revise',
  'Withdraw',
  'Close',
  'Terminate',
  'Discard',
  'Reverse'
];

export function assigneeRoleNum(role: number | null | undefined) {
  const n = Number(role ?? 0);
  return Number.isFinite(n) ? n : 0;
}

export function pcHandleButtons(
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined
) {
  const n = assigneeRoleNum(role);
  return mergeButtonsSetting(settings).filter(
    b => buttonMatchesPlat(b, 'pc') && buttonMatchesRole(b, n)
  );
}

export function isVoteAttitudeModel(policy: Record<string, unknown> | null | undefined) {
  const m = String(pickField(policy || {}, 'AttitudeModel', 'attitudeModel') || '').trim();
  return /^vote$/i.test(m);
}

export function attitudeOptionsOf(
  policy: Record<string, unknown> | null | undefined
): SailAttitudeOpt[] {
  if (isVoteAttitudeModel(policy)) {
    return [
      { code: 'Yes', label: '同意', varKey: 'opinionAttitude' },
      { code: 'No', label: '不同意', varKey: 'opinionAttitude' },
      { code: 'None', label: '弃权', varKey: 'opinionAttitude' }
    ];
  }
  const raw = pickField(policy || {}, 'Attitudes', 'attitudes');
  if (!Array.isArray(raw)) return [];
  return (raw as Record<string, unknown>[])
    .map(a => ({
      code: String(pickField(a, 'Code', 'code') || ''),
      label: String(pickField(a, 'Label', 'label') || pickField(a, 'Code', 'code') || ''),
      bindVerb: String(pickField(a, 'BindVerb', 'bindVerb') || '') || undefined,
      varKey: String(pickField(a, 'VarKey', 'varKey') || 'opinionAttitude'),
      defaultComment:
        String(pickField(a, 'DefaultComment', 'defaultComment') || '').trim() || undefined
    }))
    .filter(a => !!a.code);
}

export function showAttitudePickerOf(policy: Record<string, unknown> | null | undefined) {
  if (isVoteAttitudeModel(policy)) return true;
  const show = pickField(policy || {}, 'ShowAttitude', 'showAttitude');
  const enabled = show === undefined || show === null || show === true || show === 'true';
  return enabled && attitudeOptionsOf(policy).length > 0;
}

export function buttonFlagOf(
  settings: SailButtonSetting[] | null | undefined,
  id: string,
  key: 'commentRequire' | 'attitudeRequire'
): boolean | undefined {
  const hit = mergeButtonsSetting(settings).find(
    b => String(b.id || '').toLowerCase() === String(id || '').toLowerCase()
  );
  if (!hit) return undefined;
  return key === 'commentRequire' ? hit.commentRequire : hit.attitudeRequire;
}

export function resolveBindVerbId(
  clickedId: string,
  attitudeCode: string,
  policy: Record<string, unknown> | null | undefined,
  settings: SailButtonSetting[] | null | undefined
) {
  const hit = attitudeOptionsOf(policy).find(a => a.code === attitudeCode);
  const bv = String(hit?.bindVerb || '').trim();
  if (!bv) return clickedId;
  const list = mergeButtonsSetting(settings);
  const exact = list.find(b => String(b.id || '').toLowerCase() === bv.toLowerCase());
  if (exact?.id) return String(exact.id);
  if (/reject/i.test(bv)) return 'Reject';
  if (/sendback/i.test(bv)) return 'SendBack';
  return clickedId;
}

export function approveCommentRequired(ctx: {
  attitude: string;
  opinionPolicy?: Record<string, unknown> | null;
  buttonsSetting?: SailButtonSetting[] | null;
  reasonRequire?: boolean;
}) {
  const verb = resolveBindVerbId('Approve', ctx.attitude, ctx.opinionPolicy, ctx.buttonsSetting);
  const flagged = buttonFlagOf(ctx.buttonsSetting, verb, 'commentRequire');
  if (flagged != null) return flagged;
  if (verb === 'Approve') {
    if (showAttitudePickerOf(ctx.opinionPolicy) || pickField(ctx.opinionPolicy || {}, 'GroupKey', 'groupKey'))
      return false;
    return !!ctx.reasonRequire;
  }
  if (/^Reject$/i.test(verb)) return true;
  return false;
}

export function approveAttitudeRequired(ctx: {
  attitude: string;
  opinionPolicy?: Record<string, unknown> | null;
  buttonsSetting?: SailButtonSetting[] | null;
}) {
  if (!showAttitudePickerOf(ctx.opinionPolicy)) return false;
  if (isVoteAttitudeModel(ctx.opinionPolicy)) return true;
  const verb = resolveBindVerbId('Approve', ctx.attitude, ctx.opinionPolicy, ctx.buttonsSetting);
  return (
    buttonFlagOf(ctx.buttonsSetting, verb, 'attitudeRequire') ??
    buttonFlagOf(ctx.buttonsSetting, 'Approve', 'attitudeRequire') ??
    buttonFlagOf(ctx.buttonsSetting, 'VoteSubmit', 'attitudeRequire') ??
    false
  );
}

export function isHandleVerbVisible(id: string, ctx: SailHandleVerbContext): boolean {
  const buttons = pcHandleButtons(ctx.buttonsSetting, ctx.assigneeRole);
  const btnOn = (verb: string) => isButtonEnabled(buttons, verb);
  const role = assigneeRoleNum(ctx.assigneeRole);
  const host = role === 0;
  const assistOrInform = role === 1 || role === 2;
  const vote = isVoteAttitudeModel(ctx.opinionPolicy);

  if (id === 'Acknowledge') return !!(ctx.canHandle && assistOrInform && btnOn(id));
  if (id === 'Approve' || id === 'VoteSubmit')
    return !!(
      ctx.canHandle &&
      host &&
      ctx.showApprove &&
      btnOn(id) &&
      !ctx.consultPending &&
      (id !== 'VoteSubmit' || vote)
    );
  if (id === 'Reject')
    return !!(ctx.canHandle && host && btnOn(id) && !ctx.consultPending && !vote);
  if (id === 'SendBack')
    return !!(ctx.canHandle && host && btnOn(id) && !ctx.consultPending);
  if (
    id === 'SignForward' ||
    id === 'ChangeAssignee' ||
    id === 'AddAssignee' ||
    id === 'AddAssist' ||
    id === 'AddInform' ||
    id === 'Urge' ||
    id === 'TakeOn' ||
    id === 'Transfer' ||
    id === 'Delegate' ||
    id === 'Revise'
  )
    return !!(ctx.canHandle && host && btnOn(id) && !ctx.consultPending);
  if (id === 'RemoveAssignee')
    return !!(
      ctx.canHandle &&
      host &&
      btnOn(id) &&
      !ctx.consultPending &&
      ctx.removableAssigneeCount > 0
    );
  if (id === 'Consult' || id === 'Copyto') return !!(ctx.canHandle && host && btnOn(id));
  if (id === 'RecallConsult')
    return !!(ctx.canHandle && host && btnOn(id) && ctx.consultPending);
  if (id === 'Jump') return !!(ctx.showJump && btnOn(id));
  if (id === 'Withdraw') return !!(ctx.showWithdraw && btnOn(id));
  if (id === 'Resend') return !!(ctx.showResend && btnOn(id));
  if (id === 'Close' || id === 'Terminate' || id === 'Discard' || id === 'Reverse')
    return !!(ctx.showClose && btnOn(id));
  return btnOn(id);
}

export function listVisibleHandleVerbs(ctx: SailHandleVerbContext) {
  const buttons = pcHandleButtons(ctx.buttonsSetting, ctx.assigneeRole);
  return SAIL_BATCH_VERB_ORDER.filter(id => {
    if (!isHandleVerbVisible(id, ctx)) return false;
    if (id === 'SendBack' && ctx.previousNodeCount <= 0) return false;
    if (id === 'VoteSubmit' && isHandleVerbVisible('Approve', ctx) && !isVoteAttitudeModel(ctx.opinionPolicy))
      return false;
    return buttons.some(b => b.id === id) || id === 'Approve';
  })
    .map(id => ({
      id,
      label:
        id === 'Approve' && ctx.showApprove
          ? buttonDisplayName(buttons, 'Approve') || '通过'
          : buttonDisplayName(buttons, id) || id
    }))
    .sort((a, b) => buttonFlexOrder(buttons, a.id) - buttonFlexOrder(buttons, b.id));
}

export type SailHandleToolbarVerb = {
  id: string;
  label: string;
  order: number;
  type: SailButtonElType;
  plain: boolean;
  link: boolean;
  more: boolean;
};

function handleVerbFallbackType(id: string): SailButtonElType {
  if (id === 'Approve' || id === 'VoteSubmit') return 'success';
  if (id === 'Acknowledge' || id === 'TakeOn') return 'primary';
  if (id === 'SendBack' || id === 'Terminate' || id === 'Discard') return 'danger';
  if (id === 'Close' || id === 'Reverse' || id === 'RecallConsult') return 'warning';
  return '';
}

/** 与单笔办理条同一套：priority*1000+sort、实心/浅底/文字、priority>10 进更多。 */
export function layoutHandleToolbarVerbs(
  verbs: { id: string; label: string }[],
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined
) {
  const buttons = pcHandleButtons(settings, role);
  const laid: SailHandleToolbarVerb[] = verbs.map(v => {
    const hit = buttonSettingOf(buttons, v.id) || ({ id: v.id } as SailButtonSetting);
    const priority = resolveButtonPriority(hit);
    const text = priority >= 3 && !isMorePriority(priority);
    const prominent = priority <= 1;
    return {
      id: v.id,
      label: v.label,
      order: buttonFlexOrder(buttons, v.id),
      type: resolveButtonElType(buttons, v.id, handleVerbFallbackType(v.id)),
      plain: text ? false : !prominent,
      link: text,
      more: isMorePriority(priority)
    };
  });
  laid.sort((a, b) => a.order - b.order);
  const more = laid.filter(v => v.more);
  const moreOrder = more.length ? Math.min(...more.map(v => v.order)) : 9999;
  return {
    outer: laid.filter(v => !v.more),
    more,
    moreOrder
  };
}

export function buttonSelectModelOf(
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined,
  id: string
) {
  const hit = buttonSettingOf(pcHandleButtons(settings, role), id);
  const m = String(hit?.selectModel || 'Pick')
    .trim()
    .toLowerCase();
  return m || 'pick';
}

export function pickerScopeUnconstrained(scopeType: string | null | undefined) {
  const t = normalizePickerScopeType(scopeType);
  return !t || /^anyman$/i.test(t);
}

export function verbLabelOf(
  id: string,
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined
) {
  return buttonDisplayName(pcHandleButtons(settings, role), id) || id;
}

export function buttonNeedsPick(
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined,
  id: string
) {
  return buttonSelectModelOf(settings, role, id) !== 'fixed';
}

export function buttonSelectLimit(
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined,
  id: string
) {
  const hit = buttonSettingOf(pcHandleButtons(settings, role), id);
  const min = hit?.minSelect != null && Number.isFinite(Number(hit.minSelect)) ? Number(hit.minSelect) : 1;
  const max = hit?.maxSelect != null && Number(hit.maxSelect) > 0 ? Number(hit.maxSelect) : 0;
  return { min: Math.max(0, min), max };
}

export function buttonScopeOf(
  settings: SailButtonSetting[] | null | undefined,
  role: number | null | undefined,
  id: string
) {
  const hit = buttonSettingOf(pcHandleButtons(settings, role), id);
  return {
    scopeType: String(hit?.scopeType || '').trim(),
    params: String(hit?.params || '').trim()
  };
}

export function nodeIdOf(n: Record<string, unknown> | null | undefined) {
  return String(pickField(n || {}, 'ActivityId', 'activityId') || '');
}

export function nodeNameOf(n: Record<string, unknown> | null | undefined) {
  return String(pickField(n || {}, 'ActivityName', 'activityName') || nodeIdOf(n));
}

export function nodeNeedsPerformer(n: Record<string, unknown> | null | undefined) {
  const t = Number(pickField(n || {}, 'ActivityType', 'activityType') || 0);
  return t === 4 || t === 5 || t === 6;
}

export function nodeUsersOf(n: Record<string, unknown> | null | undefined) {
  const users = (pickField<unknown[]>(n || {}, 'Users', 'users') || []) as Record<string, unknown>[];
  if (!Array.isArray(users)) return [] as { UserId: string; UserName: string }[];
  return users
    .map(u => {
      const id = String(
        pickField(u, 'Account', 'account', 'UserCode', 'userCode', 'UserId', 'userId', 'Id', 'id') || ''
      ).trim();
      if (!id) return null;
      const name = String(
        pickField(u, 'UserName', 'userName', 'RealName', 'realName', 'Name', 'name') || id
      ).trim();
      return { UserId: id, UserName: name || id };
    })
    .filter((x): x is { UserId: string; UserName: string } => x != null);
}

export function nextHopNeedsManualPick(
  node: Record<string, unknown> | null | undefined,
  isLastTask: boolean
) {
  if (isLastTask === false) return false;
  if (!node || !nodeNeedsPerformer(node)) return false;
  const mode = String(pickField(node, 'CandidateMode', 'candidateMode') || '').toLowerCase();
  if (mode === 'anyselect' || mode === 'search') return true;
  if (!mode) return nodeUsersOf(node).length === 0;
  return false;
}

function walkRequiredFields(rule: unknown, out: { field: string; required: boolean }[]) {
  if (!rule || typeof rule !== 'object') return;
  const row = rule as Record<string, unknown>;
  const field = String(row.field || '').trim();
  const required =
    row.$required === true ||
    row.required === true ||
    (Array.isArray(row.validate) &&
      (row.validate as Record<string, unknown>[]).some(v => v?.required === true));
  if (field) out.push({ field, required });
  const children = row.children;
  if (Array.isArray(children)) children.forEach(c => walkRequiredFields(c, out));
}

export function missingRequiredEditableFields(input: {
  fieldsJson?: string | null;
  fieldModes?: Record<string, string> | null;
  formValues?: Record<string, unknown> | null;
}) {
  const fields = String(input.fieldsJson || '').trim();
  if (!fields) return [] as string[];
  const rules = decodeFields(fields);
  const found: { field: string; required: boolean }[] = [];
  rules.forEach(r => walkRequiredFields(r, found));
  const modes = input.fieldModes || {};
  const hasModes = Object.keys(modes).length > 0;
  const values = input.formValues || {};
  return found
    .filter(f => f.required)
    .filter(f => !hasModes || normalizeFieldMode(modes[f.field]) === 'editable')
    .filter(f => {
      const v = values[f.field];
      if (v == null) return true;
      if (typeof v === 'string') return !v.trim();
      if (Array.isArray(v)) return v.length === 0;
      return false;
    })
    .map(f => f.field);
}

export function opinionRequireAuthOf(policy: Record<string, unknown> | null | undefined) {
  const v = pickField(policy || {}, 'RequireAuth', 'requireAuth');
  return v === true || v === 'true';
}
