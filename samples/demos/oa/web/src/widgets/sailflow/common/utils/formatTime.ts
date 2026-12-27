const HAS_ZONE = /(?:Z|[+-]\d{2}:?\d{2})$/i;

function pad(n: number) {
  return String(n).padStart(2, '0');
}

/** 解析接口时间：带 Z/偏移按绝对时刻；无时区按本地墙钟。 */
export function parseApiTime(raw: unknown): Date | null {
  if (raw == null || raw === '') return null;
  if (raw instanceof Date) return Number.isNaN(raw.getTime()) ? null : raw;
  const s = String(raw).trim();
  if (!s) return null;
  const normalized = s.includes('T') ? s : s.replace(' ', 'T');
  const d = new Date(normalized);
  return Number.isNaN(d.getTime()) ? null : d;
}

function formatLocal(d: Date, withSeconds: boolean) {
  const base = `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
  return withSeconds ? `${base}:${pad(d.getSeconds())}` : base;
}

/** Format API datetime to `YYYY-MM-DD HH:mm:ss` in local time. */
export function formatTime(raw: unknown): string {
  const s = String(raw || '').trim();
  if (!s) return '-';
  if (HAS_ZONE.test(s)) {
    const d = parseApiTime(s);
    return d ? formatLocal(d, true) : '-';
  }
  return s.replace('T', ' ').replace(/\.\d+/, '').slice(0, 19);
}

/** 办理台卡片用：到分钟。 */
export function formatTimeMinute(raw: unknown): string {
  const full = formatTime(raw);
  if (full === '-') return full;
  return full.slice(0, 16);
}
