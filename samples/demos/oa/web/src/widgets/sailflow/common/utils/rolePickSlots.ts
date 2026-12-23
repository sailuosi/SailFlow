import { pickField } from '@sail/utils/sailResult';
import type { SailPerformer } from '@sail/types/performer';
import {
  normalizePickerScopeType,
  resolveNextNodeScope,
  type NextNodeScopeResolved
} from '@sail/utils/nextNodeScope';

export type RolePickSlot = {
  assigneeRole: number;
  selectModel: string;
  scopeType: string;
  scopeParams: string;
  minSelect: number;
  maxSelect: number | null;
  required: boolean;
  allowMulti: boolean;
};

export function rolePickLabel(role: number): string {
  if (role === 1) return '协办';
  if (role === 2) return '知会';
  return '主办';
}

export function readRolePickSlots(
  node: Record<string, unknown> | null | undefined
): RolePickSlot[] {
  if (!node) return [];
  const raw = (pickField<unknown[]>(node, 'RolePickSlots', 'rolePickSlots') || []) as Record<
    string,
    unknown
  >[];
  if (!Array.isArray(raw) || !raw.length) return [];
  const out: RolePickSlot[] = [];
  for (const row of raw) {
    if (!row || typeof row !== 'object') continue;
    const role = Number(pickField(row, 'AssigneeRole', 'assigneeRole') ?? 0);
    if (role !== 0 && role !== 1 && role !== 2) continue;
    const minRaw = Number(pickField(row, 'MinSelect', 'minSelect'));
    const maxRaw = pickField(row, 'MaxSelect', 'maxSelect');
    const maxNum = maxRaw == null || maxRaw === '' ? null : Number(maxRaw);
    const minSelect = Number.isFinite(minRaw) && minRaw >= 0 ? minRaw : 1;
    out.push({
      assigneeRole: role,
      selectModel: String(pickField(row, 'SelectModel', 'selectModel') || 'Pick'),
      scopeType: normalizePickerScopeType(pickField(row, 'ScopeType', 'scopeType')),
      scopeParams: String(pickField(row, 'ScopeParams', 'scopeParams') || ''),
      minSelect,
      maxSelect: maxNum != null && Number.isFinite(maxNum) ? maxNum : null,
      required: Boolean(pickField(row, 'Required', 'required') ?? minSelect >= 1),
      allowMulti: Boolean(
        pickField(row, 'AllowMulti', 'allowMulti') ?? (maxNum == null || maxNum > 1)
      )
    });
  }
  return out;
}

export function findRolePickSlot(slots: RolePickSlot[], role: number): RolePickSlot | undefined {
  return slots.find(s => s.assigneeRole === role);
}

/** 槽位 Scope 优先；主办空 Scope 时回落节点 CandidateMode 映射。 */
export function resolveSlotScope(
  node: Record<string, unknown> | null | undefined,
  slot: RolePickSlot | undefined,
  fallbackHost: boolean
): NextNodeScopeResolved {
  if (slot && (slot.scopeType || slot.scopeParams)) {
    return {
      scopeType: normalizePickerScopeType(slot.scopeType),
      scopeParams: slot.scopeParams,
      seedUsers: []
    };
  }
  if (fallbackHost) return resolveNextNodeScope(node);
  return { scopeType: '', scopeParams: '', seedUsers: [] };
}

export function stampPerformers(list: SailPerformer[], role: number): SailPerformer[] {
  return (list || []).map(p => ({ ...p, AssigneeRole: role }));
}

export function mergeRolePerformers(
  host: SailPerformer[],
  assist: SailPerformer[],
  inform: SailPerformer[]
): SailPerformer[] {
  return [...stampPerformers(host, 0), ...stampPerformers(assist, 1), ...stampPerformers(inform, 2)];
}

/** 有槽位则分席打戳；无槽位的旧节点主办打 0。 */
export function collectRolePerformers(
  slots: RolePickSlot[],
  host: SailPerformer[],
  assist: SailPerformer[],
  inform: SailPerformer[]
): SailPerformer[] {
  if (slots.length) return mergeRolePerformers(host, assist, inform);
  return stampPerformers(host, 0);
}

export function validateRolePickCount(
  slot: RolePickSlot | undefined,
  list: SailPerformer[],
  label: string
): string | null {
  if (!slot) return null;
  const n = (list || []).length;
  if (slot.minSelect >= 1 && n < slot.minSelect) {
    return `请选择${label}（至少 ${slot.minSelect} 人）`;
  }
  if (slot.maxSelect != null && n > slot.maxSelect) {
    return `${label}最多选择 ${slot.maxSelect} 人`;
  }
  return null;
}

/** 校验当前槽位袋；无槽位且 requireHost 时要求主办至少一人。 */
export function validateRolePickBag(
  slots: RolePickSlot[],
  host: SailPerformer[],
  assist: SailPerformer[],
  inform: SailPerformer[],
  requireHost = false
): string | null {
  if (!slots.length) {
    if (requireHost && !(host || []).length) return '请选择下一办理人';
    return null;
  }
  return (
    validateRolePickCount(findRolePickSlot(slots, 0), host, '主办') ||
    validateRolePickCount(findRolePickSlot(slots, 1), assist, '协办') ||
    validateRolePickCount(findRolePickSlot(slots, 2), inform, '知会')
  );
}
