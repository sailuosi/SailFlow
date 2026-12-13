/** 按今天 / 昨天 / 上周 / 更早 对邮件列表前端分组 */

export type MailTimeBucket = 'today' | 'yesterday' | 'week' | 'earlier';

export type MailTimeGroup<T> = {
  key: MailTimeBucket;
  label: string;
  items: T[];
};

function startOfDay(d: Date) {
  return new Date(d.getFullYear(), d.getMonth(), d.getDate());
}

function parseMailTime(raw: unknown): Date | null {
  if (!raw) return null;
  const d = raw instanceof Date ? raw : new Date(String(raw));
  return Number.isNaN(d.getTime()) ? null : d;
}

export function mailTimeOf(row: Record<string, unknown>): Date | null {
  return parseMailTime(row.sendTime ?? row.SendTime ?? row.createTime ?? row.CreateTime);
}

export function formatMailTime(row: Record<string, unknown>): string {
  const d = mailTimeOf(row);
  if (!d) return '';
  const now = new Date();
  const today = startOfDay(now);
  const day = startOfDay(d);
  const pad = (n: number) => String(n).padStart(2, '0');
  const hm = `${pad(d.getHours())}:${pad(d.getMinutes())}`;
  if (day.getTime() === today.getTime()) return hm;
  const yday = new Date(today);
  yday.setDate(yday.getDate() - 1);
  if (day.getTime() === yday.getTime()) return `昨天 ${hm}`;
  return `${d.getMonth() + 1}/${d.getDate()} ${hm}`;
}

export function groupMailsByTime<T extends Record<string, unknown>>(rows: T[]): MailTimeGroup<T>[] {
  const today = startOfDay(new Date());
  const yday = new Date(today);
  yday.setDate(yday.getDate() - 1);
  const weekStart = new Date(today);
  weekStart.setDate(weekStart.getDate() - 6);

  const buckets: Record<MailTimeBucket, T[]> = {
    today: [],
    yesterday: [],
    week: [],
    earlier: []
  };

  for (const row of rows) {
    const d = mailTimeOf(row);
    if (!d) {
      buckets.earlier.push(row);
      continue;
    }
    const day = startOfDay(d);
    if (day.getTime() === today.getTime()) buckets.today.push(row);
    else if (day.getTime() === yday.getTime()) buckets.yesterday.push(row);
    else if (day.getTime() >= weekStart.getTime()) buckets.week.push(row);
    else buckets.earlier.push(row);
  }

  const labels: Record<MailTimeBucket, string> = {
    today: '今天',
    yesterday: '昨天',
    week: '上周',
    earlier: '更早'
  };

  return (['today', 'yesterday', 'week', 'earlier'] as MailTimeBucket[])
    .filter(k => buckets[k].length > 0)
    .map(k => ({
      key: k,
      label: `${labels[k]}（${buckets[k].length}）`,
      items: buckets[k]
    }));
}

export function isMailUnread(row: Record<string, unknown>): boolean {
  const v = row.isRead ?? row.IsRead;
  return v === 0 || v === '0' || v === false;
}

export function mailIdOf(row: Record<string, unknown>): string {
  return String(row.id ?? row.Id ?? '');
}

export function mailSenderOf(row: Record<string, unknown>): string {
  return String(
    row.senderName ?? row.SenderName ?? row.sender ?? row.Sender ?? row.receiver ?? row.Receiver ?? ''
  );
}

export function mailTitleOf(row: Record<string, unknown>): string {
  return String(row.title ?? row.Title ?? row.subject ?? row.Subject ?? '');
}
