/** 停留时长友好文案：只升到当前量级，满月后不再带小时。 */

export function parseStayTime(value: unknown): Date | null {
  if (value == null || value === '') return null;
  const d = value instanceof Date ? value : new Date(String(value));
  return Number.isNaN(d.getTime()) ? null : d;
}

export function formatStayDuration(from: unknown, now: Date = new Date()): string {
  const start = parseStayTime(from);
  if (!start) return '-';
  const ms = Math.max(0, now.getTime() - start.getTime());
  const mins = Math.floor(ms / 60000);
  if (mins < 1) return '刚刚';
  if (mins < 60) return `${mins}分钟`;
  const hours = Math.floor(mins / 60);
  if (hours < 24) return `${hours}小时`;
  const days = Math.floor(hours / 24);
  if (days < 30) return `${days}天`;
  const months = Math.floor(days / 30);
  if (months < 12) return `${months}个月`;
  return `${Math.floor(months / 12)}年`;
}
