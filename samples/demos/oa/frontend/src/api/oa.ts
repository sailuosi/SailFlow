import { useSession } from '../composables/useSession';

async function req<T>(url: string, init?: RequestInit): Promise<T> {
  const { headers } = useSession();
  const res = await fetch(url, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...headers(),
      ...(init?.headers || {}),
    },
  });
  const data = await res.json().catch(() => ({}));
  if (!res.ok || data?.ok === false) {
    throw new Error(data?.message || res.statusText || 'request failed');
  }
  return data as T;
}

export type MenuGroup = {
  key: string;
  title: string;
  children: { path: string; title: string; ready: boolean }[];
};

export function fetchUsers() {
  return req<{ ok: boolean; items: { userId: string; userName: string; orgName: string }[] }>(
    '/api/oa/auth/users',
  );
}

export function login(userId: string) {
  return req<{
    ok: boolean;
    token: string;
    userId: string;
    userName: string;
    orgName: string;
  }>('/api/oa/auth/login', { method: 'POST', body: JSON.stringify({ userId }) });
}

export function fetchMenu() {
  return req<{ ok: boolean; groups: MenuGroup[] }>('/api/oa/auth/menu');
}

export type TimeOffRow = {
  toffId?: string;
  applicantId?: string;
  applicantName?: string;
  leaveKind?: number;
  excuse?: string;
  beginAt?: string;
  finishAt?: string;
  spanDays?: number;
  docStatus?: number;
  procInstId?: string;
  appliedAt?: string;
};

export function listTimeOff(userId?: string) {
  const q = userId ? `?userId=${encodeURIComponent(userId)}` : '';
  return req<{ ok: boolean; items: TimeOffRow[] }>(`/api/oa/timeoff/list${q}`);
}

export function getTimeOff(id: string) {
  return req<{ ok: boolean; item: TimeOffRow }>(`/api/oa/timeoff/${encodeURIComponent(id)}`);
}

export function createTimeOff(body: Record<string, unknown>) {
  return req<{
    ok: boolean;
    message?: string;
    bizPK?: string;
    processInstanceId?: string;
    item?: TimeOffRow;
  }>('/api/oa/timeoff/create', { method: 'POST', body: JSON.stringify(body) });
}

export type TaskRow = {
  taskId: string;
  processInstanceId?: string;
  activityName?: string;
  title?: string;
  processName?: string;
  bizChannel?: string;
  bizPK?: string;
  signName?: string;
  createdDateTime?: string;
};

export function listTodo(userId: string) {
  return req<{ ok: boolean; total: number; items: TaskRow[] }>(
    `/api/oa/wf/tasks?userId=${encodeURIComponent(userId)}`,
  );
}

export function listDone(userId: string) {
  return req<{ ok: boolean; total: number; items: TaskRow[] }>(
    `/api/oa/wf/tasks/done?userId=${encodeURIComponent(userId)}`,
  );
}

export function getTask(taskId: string) {
  return req<{
    ok: boolean;
    canHandle: boolean;
    task: TaskRow;
    processInstance?: Record<string, unknown>;
    activityInstances?: Record<string, unknown>[];
    biz?: TimeOffRow;
  }>(`/api/oa/wf/task/${encodeURIComponent(taskId)}`);
}

export function approveTask(taskId: string, comment?: string) {
  return req<{ ok: boolean; message?: string }>('/api/oa/wf/run', {
    method: 'POST',
    body: JSON.stringify({ taskId, comment }),
  });
}

export function rejectTask(taskId: string, comment?: string) {
  return req<{ ok: boolean; message?: string }>('/api/oa/wf/reject', {
    method: 'POST',
    body: JSON.stringify({ taskId, comment }),
  });
}

export function listLaunchers() {
  return req<{ ok: boolean; items: { key: string; title: string; path: string; mode: string }[] }>(
    '/api/oa/wf/launchers',
  );
}

export function listMyInstances(userId?: string) {
  const q = userId ? `?userId=${encodeURIComponent(userId)}` : '';
  return req<{
    ok: boolean;
    total: number;
    items: {
      processInstanceId: string;
      processName?: string;
      title?: string;
      bizChannel?: string;
      bizPK?: string;
      processState?: number;
      createdDateTime?: string;
    }[];
  }>(`/api/oa/wf/instances${q}`);
}

export function listCopyto(userId?: string) {
  const q = userId ? `?userId=${encodeURIComponent(userId)}` : '';
  return req<{
    ok: boolean;
    total: number;
    items: {
      processCopytoId: string;
      processName?: string;
      taskName?: string;
      bizPK?: string;
      taskId?: string;
      creatorName?: string;
      reason?: string;
      createTime?: string;
    }[];
  }>(`/api/oa/wf/copyto${q}`);
}

export function createCopyto(body: {
  taskId: string;
  reason?: string;
  targets: { userId: string; userName?: string }[];
}) {
  return req<{ ok: boolean; count: number }>('/api/oa/wf/copyto', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function bootstrapProcesses() {
  return req<{
    ok: boolean;
    timeOff?: string;
    crmDeal?: string;
    crmReceipt?: string;
    erpBill?: string;
  }>('/api/oa/wf/bootstrap', { method: 'POST' });
}

export type ProcessDefinition = {
  key: string;
  title: string;
  processId: string;
  processCode: string;
};

export function listDefinitions() {
  return req<{ ok: boolean; items: ProcessDefinition[] }>('/api/oa/wf/definitions');
}

export function newProcessXml() {
  return req<{
    processId: string;
    processName: string;
    processCode: string;
    version: string;
    xmlContent: string;
  }>('/api/oa/wf/process/new-xml');
}

export function queryProcessFile(processId: string, version = '1') {
  return req<{ ok: boolean; entity: any }>('/api/oa/wf/process/file/query', {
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
  return req<{ ok: boolean; processId: string; version: string }>('/api/oa/wf/process/file/save', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}
