/**
 * sf:leaveJudge：closed-set 键为 XML 属性；表单中间态仍用 leaveJudgeParams JSON。
 * 导入：属性优先，缺失键从旧 @params 补齐。
 * 写盘：JSON 拆成属性，清空 @params。
 */

export const LEAVE_JUDGE_ATTR_KEYS = [
  'completeCount',
  'completeRate',
  'vetoPolicy',
  'groupJoin',
  'groupCompleteCount',
  'groupCompleteRate',
  'gateRoles',
  'tenantRequireAll'
] as const;

export type LeaveJudgeAttrKey = (typeof LEAVE_JUDGE_ATTR_KEYS)[number];

/** 默认写盘属性（全员协办） */
export const DEFAULT_LEAVE_JUDGE_ATTRS: Record<string, string> = {
  completeRate: '1'
};

function parseParamsObject(raw: unknown): Record<string, unknown> {
  if (raw == null || raw === '') return {};
  if (typeof raw === 'object' && !Array.isArray(raw)) return { ...(raw as Record<string, unknown>) };
  const s = String(raw).trim();
  if (!s) return {};
  try {
    const o = JSON.parse(s);
    return o && typeof o === 'object' && !Array.isArray(o) ? o : {};
  } catch {
    return {};
  }
}

function attrString(leave: Record<string, unknown> | null | undefined, key: string): string {
  if (!leave) return '';
  const v = leave[key];
  if (v == null || v === '') return '';
  return String(v).trim();
}

/**
 * 从 moddle LeaveJudge 对象合并属性 + 旧 params → JSON 字符串（供表单 leaveJudgeParams）。
 */
export function mergeLeaveJudgeParamsFromExt(leave: Record<string, unknown> | null | undefined): string {
  if (!leave) return '';
  const dict = parseParamsObject(leave.params);

  for (const key of LEAVE_JUDGE_ATTR_KEYS) {
    const raw = attrString(leave, key);
    if (!raw) continue;
    dict[key] = coerceAttrToJsonValue(key, raw);
  }

  if (Object.keys(dict).length === 0) return '';
  return JSON.stringify(dict);
}

/**
 * 将 leaveJudgeParams JSON 拆到 LeaveJudge 扩展对象属性上，并清空 params。
 */
export function applyLeaveJudgeAttrsToExt(
  leave: Record<string, unknown>,
  paramsJson: string | null | undefined
): void {
  const dict = parseParamsObject(paramsJson);

  for (const key of LEAVE_JUDGE_ATTR_KEYS) {
    delete leave[key];
  }

  for (const key of LEAVE_JUDGE_ATTR_KEYS) {
    if (!(key in dict) || dict[key] == null || dict[key] === '') continue;
    leave[key] = jsonValueToAttrString(key, dict[key]);
  }

  leave.params = '';
}

/** 默认属性 → 表单 JSON（与旧 DEFAULT_LEAVE_JUDGE_PARAMS 等价） */
export function defaultLeaveJudgeParamsJson(): string {
  return JSON.stringify({ completeRate: 1 });
}

/** repair DOM：把 leaveParams JSON 写成属性，不写 params */
export function leaveParamsJsonToDomAttrs(paramsJson: string | null | undefined): Record<string, string> {
  const dict = parseParamsObject(paramsJson);
  const out: Record<string, string> = {};
  for (const key of LEAVE_JUDGE_ATTR_KEYS) {
    if (!(key in dict) || dict[key] == null || dict[key] === '') continue;
    out[key] = jsonValueToAttrString(key, dict[key]);
  }
  if (Object.keys(out).length === 0) {
    return { ...DEFAULT_LEAVE_JUDGE_ATTRS };
  }
  return out;
}

function coerceAttrToJsonValue(key: string, raw: string): unknown {
  if (key === 'gateRoles') {
    return raw
      .split(/[,;]/)
      .map(s => s.trim())
      .filter(Boolean);
  }
  if (key === 'tenantRequireAll') {
    if (/^(true|1)$/i.test(raw)) return true;
    if (/^(false|0)$/i.test(raw)) return false;
    return raw;
  }
  if (
    key === 'completeCount' ||
    key === 'completeRate' ||
    key === 'groupCompleteCount' ||
    key === 'groupCompleteRate'
  ) {
    const n = Number(raw);
    if (!Number.isNaN(n)) return n;
  }
  return raw;
}

function jsonValueToAttrString(key: string, value: unknown): string {
  if (key === 'gateRoles') {
    if (Array.isArray(value)) return value.map(v => String(v).trim()).filter(Boolean).join(',');
    return String(value ?? '').trim();
  }
  if (typeof value === 'boolean') return value ? 'true' : 'false';
  if (typeof value === 'number') return String(value);
  return String(value ?? '').trim();
}
