/**
 * Demo stub for form-create helpers (product uses @form-create/element-ui).
 */
import {
  fieldNameOf,
  normalizeFieldMode,
  resolvePermissionMode,
  type FieldPermissionLike,
  type SailFieldMode
} from './fieldModes';

export function resolveDesignerApi(_designerRef: unknown) {
  return null;
}

export const encodeConf = () => '{}';
export const decodeConf = (conf: string) => {
  if (!conf) return {};
  try {
    return JSON.parse(conf);
  } catch {
    return {};
  }
};

export const encodeFields = () => '[]';
export const decodeFields = (fields: string) => {
  if (!fields) return [];
  try {
    const v = JSON.parse(fields);
    return Array.isArray(v) ? v : [];
  } catch {
    return [];
  }
};

export function applyFieldPermissions(
  rules: any[],
  permissions: FieldPermissionLike[] | undefined
) {
  if (!permissions?.length) return rules;
  const map = new Map(
    permissions.map(p => [fieldNameOf(p), normalizeFieldMode(resolvePermissionMode(p))])
  );
  return (rules || []).map(rule => {
    const name = String(rule?.field || rule?.name || '');
    const mode = map.get(name) as SailFieldMode | undefined;
    if (!mode) return rule;
    if (mode === 'hidden') return { ...rule, hidden: true };
    if (mode === 'readonly' || mode === 'masked') return { ...rule, props: { ...(rule.props || {}), disabled: true } };
    return rule;
  });
}
