import { formatTimeMinute } from './formatTime';

export type SailWorkbenchTreeProcess = {
  processId: string;
  processName: string;
  count: number;
};

export type SailWorkbenchTreeCategory = {
  code: string;
  name: string;
  count: number;
  processes: SailWorkbenchTreeProcess[];
};

function pickNum(obj: Record<string, unknown> | null | undefined, ...keys: string[]) {
  for (const k of keys) {
    if (obj?.[k] != null && obj[k] !== '') return Number(obj[k]) || 0;
  }
  return 0;
}

function pickStr(obj: Record<string, unknown> | null | undefined, ...keys: string[]) {
  for (const k of keys) {
    if (obj?.[k] != null && String(obj[k]).trim()) return String(obj[k]).trim();
  }
  return '';
}

export function normalizeWorkbenchTree(res: Record<string, unknown> | null | undefined) {
  const raw = (res?.categories || res?.Categories || (res as any)?.entity?.categories || (res as any)?.Entity?.Categories || []) as unknown[];
  const cats = (Array.isArray(raw) ? raw : []).map(item => {
    const row = (item || {}) as Record<string, unknown>;
    const processes = (row.processes || row.Processes || []) as unknown[];
    return {
      code: pickStr(row, 'code', 'Code'),
      name: pickStr(row, 'name', 'Name') || '未分类',
      count: pickNum(row, 'count', 'Count'),
      processes: (Array.isArray(processes) ? processes : []).map(p => {
        const proc = (p || {}) as Record<string, unknown>;
        return {
          processId: pickStr(proc, 'processId', 'ProcessId'),
          processName: pickStr(proc, 'processName', 'ProcessName') || pickStr(proc, 'processId', 'ProcessId') || '-',
          count: pickNum(proc, 'count', 'Count')
        };
      })
    };
  });
  return {
    total: pickNum(res, 'total', 'Total'),
    cats
  };
}

export function filterWorkbenchTree(cats: SailWorkbenchTreeCategory[], keyword: string) {
  const kw = keyword.trim().toLowerCase();
  if (!kw) return cats;
  return cats
    .map(cat => {
      const processes = cat.processes.filter(p => p.processName.toLowerCase().includes(kw));
      if (cat.name.toLowerCase().includes(kw) || processes.length) {
        return { ...cat, processes: cat.name.toLowerCase().includes(kw) ? cat.processes : processes };
      }
      return null;
    })
    .filter(Boolean) as SailWorkbenchTreeCategory[];
}

export function workbenchField(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '';
}

export function workbenchTime(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  const raw = workbenchField(row, ...keys);
  if (!raw) return '-';
  return formatTimeMinute(raw);
}
