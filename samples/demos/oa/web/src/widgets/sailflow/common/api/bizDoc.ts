/** 单据状态：0 草稿 · 10 审批中 · 20 通过 · 30 驳回 · 40 撤销 */
export const DOC_DRAFT = 0;
export const DOC_RUNNING = 10;
export const DOC_APPROVED = 20;
export const DOC_REJECTED = 30;
export const DOC_ABORTED = 40;

export type BizRow = Record<string, any>;

export function docStatusLabel(status?: number) {
  switch (Number(status)) {
    case DOC_DRAFT:
      return '草稿';
    case DOC_RUNNING:
      return '审批中';
    case DOC_APPROVED:
      return '已通过';
    case DOC_REJECTED:
      return '已驳回';
    case DOC_ABORTED:
      return '已撤销';
    default:
      return String(status ?? '');
  }
}

export function docStatusType(status?: number) {
  switch (Number(status)) {
    case DOC_APPROVED:
      return 'success';
    case DOC_REJECTED:
      return 'danger';
    case DOC_ABORTED:
      return 'info';
    case DOC_DRAFT:
      return '';
    default:
      return 'warning';
  }
}

/** 草稿或驳回可再编辑、可提交 */
export function canDraftEdit(status?: number) {
  const n = Number(status);
  return n === DOC_DRAFT || n === DOC_REJECTED;
}

/** 请假：草稿、审批中或驳回可改单 */
export function canTimeOffEdit(status?: number) {
  const n = Number(status);
  return n === DOC_DRAFT || n === DOC_RUNNING || n === DOC_REJECTED;
}

export function sailFail(data: any) {
  const status = data?.Status ?? data?.status;
  return status === -1 || status === '-1';
}

/** 首字母大写，兼容 camelCase / PascalCase 响应 */
export function pascalEntity<T>(value: T): T {
  if (Array.isArray(value)) return value.map((item) => pascalEntity(item)) as T;
  if (value && typeof value === 'object') {
    const out: Record<string, unknown> = {};
    for (const [key, child] of Object.entries(value as Record<string, unknown>)) {
      const name = key ? key.charAt(0).toUpperCase() + key.slice(1) : key;
      out[name] = child && typeof child === 'object' ? pascalEntity(child) : child;
    }
    return out as T;
  }
  return value;
}

export function asRows<T = BizRow>(entity: unknown): T[] {
  const list = Array.isArray(entity) ? entity : entity ? [entity] : [];
  return list.map((row) => pascalEntity(row) as T);
}

export function asOne<T = BizRow>(entity: unknown): T | null {
  if (entity == null) return null;
  if (Array.isArray(entity)) return entity.length ? (pascalEntity(entity[0]) as T) : null;
  return pascalEntity(entity) as T;
}

export function fmtTime(value?: string | null) {
  if (!value) return '';
  return String(value).replace('T', ' ').slice(0, 19);
}

export function guidText(value?: string | null) {
  const text = String(value || '').trim();
  if (!text || text === '00000000-0000-0000-0000-000000000000') return '';
  return text;
}
