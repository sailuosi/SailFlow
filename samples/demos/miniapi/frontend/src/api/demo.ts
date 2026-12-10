export type DemoUser = { userId: string; userName: string };

async function api<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, {
    headers: { 'Content-Type': 'application/json', ...(init?.headers || {}) },
    ...init,
  });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || `${res.status} ${res.statusText}`);
  }
  return (await res.json()) as T;
}

export function listUsers() {
  return api<{ ok: boolean; items: DemoUser[] }>('/api/demo/users');
}

export function ensureSchema() {
  return api<{ ok: boolean; progress: string; seeded: number }>('/api/demo/schema/ensure', {
    method: 'POST',
  });
}

export function importFixture() {
  return api<{
    ok: boolean;
    processId: string;
    processName: string;
    processCode: string;
    version: string;
  }>('/api/demo/process/import-fixture', { method: 'POST' });
}

export function newProcessXml() {
  return api<{
    processId: string;
    processName: string;
    processCode: string;
    version: string;
    xmlContent: string;
  }>('/api/demo/process/new-xml');
}

export function queryProcessFile(processId: string, version = '1') {
  return api<{ ok: boolean; entity: any }>('/api/demo/process/file/query', {
    method: 'POST',
    body: JSON.stringify({ processId, version }),
  });
}

export function saveProcessFile(body: {
  processId: string;
  processName: string;
  processCode?: string;
  version?: string;
  status?: number;
  xmlContent: string;
}) {
  return api<{ ok: boolean; processId: string; version: string }>('/api/demo/process/file/save', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function startProcess(body: {
  processId: string;
  version?: string;
  userId?: string;
  userName?: string;
  assigneeUserId?: string;
  assigneeUserName?: string;
}) {
  return api<{
    ok: boolean;
    status: string;
    message?: string;
    processInstanceId?: string;
  }>('/api/demo/runtime/start', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function listTasks(userId: string) {
  return api<{
    ok: boolean;
    total: number;
    items: Array<{
      taskId: string;
      processId: string;
      version: string;
      processInstanceId: string;
      activityId: string;
      activityName: string;
      signId: string;
      signName: string;
    }>;
  }>(`/api/demo/runtime/tasks?userId=${encodeURIComponent(userId)}`);
}

export function runTask(body: { taskId: string; userId?: string; userName?: string }) {
  return api<{ ok: boolean; status: string; message?: string }>('/api/demo/runtime/run', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}
