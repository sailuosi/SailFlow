export type SailBatchGroup<T> = {
  gid: string;
  key: string;
  rows: T[];
};

export function liveBatchGroups<T extends { id: string }>(
  rows: T[],
  keyOf: (row: T) => string,
  detached: Record<string, boolean>
): { groups: SailBatchGroup<T>[]; singles: T[] } {
  const buckets = new Map<string, T[]>();
  const singles: T[] = [];
  for (const row of rows) {
    if (detached[row.id]) {
      singles.push(row);
      continue;
    }
    const key = keyOf(row);
    const list = buckets.get(key) || [];
    list.push(row);
    buckets.set(key, list);
  }
  const groups: SailBatchGroup<T>[] = [];
  let i = 0;
  for (const [key, list] of buckets) {
    if (list.length >= 2) {
      groups.push({ gid: `g${i++}`, key, rows: list });
    } else {
      singles.push(...list);
    }
  }
  return { groups, singles };
}

export function intersectUsers(
  lists: Array<Array<{ UserId: string; UserName: string }>>
): Array<{ UserId: string; UserName: string }> {
  if (!lists.length) return [];
  const [first, ...rest] = lists;
  return first.filter(u => rest.every(list => list.some(x => x.UserId === u.UserId)));
}
