export type DemoUser = { userId: string; userName: string };

export type DemoFixture = {
  key: string;
  group: string;
  title: string;
  relativePath: string;
  processId: string;
  dependsOnKey?: string | null;
  available: boolean;
};

export type DemoTaskRow = {
  taskId: string;
  processId: string;
  version: string;
  processInstanceId: string;
  activityId: string;
  activityInstanceId?: string;
  activityName: string;
  title?: string;
  processName?: string;
  bizChannel?: string;
  bizPK?: string;
  bizCode?: string;
  signId?: string;
  signName?: string;
  hurry?: number;
  tips?: string;
  msg?: string;
  taskState?: number;
  activityState?: number;
  processState?: number;
  activeAt?: string;
  completedAt?: string;
  createdDateTime?: string;
  endedUserId?: string;
  endedUserName?: string;
};

async function api<T>(url: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers || {});
  if (!headers.has('Content-Type') && init?.body != null) {
    headers.set('Content-Type', 'application/json');
  }
  const res = await fetch(url, { ...init, headers });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || `${res.status} ${res.statusText}`);
  }
  return (await res.json()) as T;
}

function withUserHeaders(userId?: string, userName?: string): HeadersInit {
  const h: Record<string, string> = {};
  if (userId) h['X-Demo-User'] = userId;
  if (userName) h['X-Demo-User-Name'] = userName;
  return h;
}

export function listUsers() {
  return api<{ ok: boolean; items: DemoUser[] }>('/api/demo/users');
}

export function ensureSchema() {
  return api<{ ok: boolean; progress: string; seeded: number }>('/api/demo/schema/ensure', {
    method: 'POST',
  });
}

export function listFixtures() {
  return api<{ ok: boolean; root?: string; items: DemoFixture[] }>('/api/demo/fixtures');
}

export function importFixture(key = 'demo-linear') {
  const q = encodeURIComponent(key);
  return api<{
    ok: boolean;
    key: string;
    group: string;
    title: string;
    processId: string;
    processName: string;
    processCode: string;
    version: string;
  }>(`/api/demo/process/import-fixture?key=${q}`, { method: 'POST' });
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

export function listTasks(userId: string, pageIndex = 1, pageSize = 20) {
  return api<{ ok: boolean; total: number; items: DemoTaskRow[] }>(
    `/api/demo/runtime/tasks?userId=${encodeURIComponent(userId)}&pageIndex=${pageIndex}&pageSize=${pageSize}`,
    { headers: withUserHeaders(userId) },
  );
}

export function listDoneTasks(userId: string, pageIndex = 1, pageSize = 20) {
  return api<{ ok: boolean; total: number; items: DemoTaskRow[] }>(
    `/api/demo/runtime/tasks/done?userId=${encodeURIComponent(userId)}&pageIndex=${pageIndex}&pageSize=${pageSize}`,
    { headers: withUserHeaders(userId) },
  );
}

export type DemoButtonSetting = {
  id: string;
  type?: string | null;
  enable: boolean;
  displayName: string;
  selectModel?: string | null;
  scopeType?: string | null;
  params?: string | null;
  minSelect?: number | null;
  maxSelect?: number | null;
  sort?: number | null;
  priority?: number | null;
  icon?: string | null;
  theme?: string | null;
  plat?: string | null;
  roles?: string | null;
  commentRequire?: boolean | null;
  attitudeRequire?: boolean | null;
};

export type DemoNextNode = {
  activityId: string;
  activityName: string;
  activityCode?: string;
  activityType: number;
  needsPerformer: boolean;
};

export function getTaskDetail(taskId: string, userId?: string) {
  return api<{
    ok: boolean;
    canHandle: boolean;
    assigneeRole?: number;
    buttonsSetting: DemoButtonSetting[];
    nextNodes: DemoNextNode[];
    task: DemoTaskRow;
    processInstance: Record<string, any> | null;
    activityInstances: Array<Record<string, any>>;
    form: {
      bound: boolean;
      formId?: string | null;
      formName?: string | null;
      conf?: string | null;
      fieldsJson?: string | null;
      values?: Record<string, any> | null;
      hint?: string;
    };
  }>(`/api/demo/runtime/task/${encodeURIComponent(taskId)}`, {
    headers: withUserHeaders(userId),
  });
}

export function runTask(body: {
  taskId: string;
  userId?: string;
  userName?: string;
  comment?: string;
}) {
  return execCommand({ ...body, verb: 'Approve' });
}

export function rejectTask(body: {
  taskId: string;
  userId?: string;
  userName?: string;
  comment?: string;
}) {
  return execCommand({ ...body, verb: 'Reject' });
}

export function execCommand(body: {
  taskId: string;
  verb: string;
  userId?: string;
  userName?: string;
  comment?: string;
  activityId?: string;
  signForwardType?: string;
  performers?: Array<{ userId: string; userName?: string }>;
  hurry?: number;
  tips?: string;
  remindWays?: string[];
  attitude?: string;
}) {
  return api<{ ok: boolean; status: string; message?: string }>('/api/demo/runtime/command', {
    method: 'POST',
    headers: withUserHeaders(body.userId, body.userName),
    body: JSON.stringify(body),
  });
}
