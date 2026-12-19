/** 业务单据是否已启流（表单是否展示「流程进度」）。 */
export function hasBillFlow(row?: Record<string, unknown> | null): boolean {
  if (!row) return false;
  if (Number(row.FlowStarted ?? row.flowStarted ?? 0) === 1) return true;
  const pi = String(row.ProcInstId ?? row.procInstId ?? '').trim();
  if (pi && pi !== '00000000-0000-0000-0000-000000000000') return true;
  if (String(row.FlowProgress ?? row.flowProgress ?? '').trim()) return true;
  const status = Number(row.DocStatus ?? row.docStatus ?? 0);
  return status === 10 || status === 20 || status === 30 || status === 40;
}

/** GUID 业务主键在引擎侧可能大小写不一致，查询时一并尝试。 */
export function bizPkQueryKeys(bizPk?: string | null): string[] {
  const raw = String(bizPk || '').trim();
  if (!raw) return [];
  return [...new Set([raw, raw.toLowerCase(), raw.toUpperCase()])];
}
