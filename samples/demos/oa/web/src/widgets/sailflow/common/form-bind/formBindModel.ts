/** 流程编辑用的表单绑定模型（pack → FormBindJson；含 W-F4 clients） */

export type FormBindViewType = 'component' | 'route' | 'url' | 'native';

export type FormBindClientKey = 'default' | 'pc' | 'app' | 'pad';

export type FormBindClientRow = {
  client: FormBindClientKey | string;
  viewType: FormBindViewType | '';
  view: string;
  mode: '' | 'edit' | 'view' | 'summary';
};

export type FormBindNodeRow = {
  activityKey: string;
  viewType: FormBindViewType | '';
  view: string;
  mode: '' | 'edit' | 'view' | 'summary';
};

export type FormBindEditorModel = {
  viewType: FormBindViewType;
  view: string;
  mode: '' | 'edit' | 'view' | 'summary';
  clients: FormBindClientRow[];
  nodes: FormBindNodeRow[];
};

export function createEmptyFormBindEditor(): FormBindEditorModel {
  return {
    viewType: 'component',
    view: '',
    mode: '',
    clients: [],
    nodes: []
  };
}

function parseMode(raw: unknown): '' | 'edit' | 'view' | 'summary' {
  const mode = String(raw ?? '').trim();
  if (mode === 'edit' || mode === 'view' || mode === 'summary') return mode;
  return '';
}

function parseViewType(raw: unknown): FormBindViewType | '' {
  const vt = String(raw ?? '')
    .trim()
    .toLowerCase();
  if (vt === 'component' || vt === 'route' || vt === 'url' || vt === 'native') return vt;
  return '';
}

function parseSliceRow(
  key: string,
  val: unknown
): { viewType: FormBindViewType | ''; view: string; mode: '' | 'edit' | 'view' | 'summary' } {
  const n = (val && typeof val === 'object' ? val : {}) as Record<string, unknown>;
  const nParams = (n.params ?? n.Params) as Record<string, unknown> | undefined;
  return {
    viewType: parseViewType(n.viewType ?? n.ViewType),
    view: String(n.view ?? n.View ?? '').trim(),
    mode: parseMode(nParams?.mode)
  };
}

export function applyFormBindJson(raw: unknown, fallbackViewPath?: string): FormBindEditorModel {
  const model = createEmptyFormBindEditor();
  let obj: Record<string, unknown> = {};
  if (typeof raw === 'string' && raw.trim()) {
    try {
      obj = JSON.parse(raw) as Record<string, unknown>;
    } catch {
      obj = {};
    }
  } else if (raw && typeof raw === 'object') {
    obj = raw as Record<string, unknown>;
  }

  const vt = parseViewType(obj.viewType ?? obj.ViewType);
  if (vt) model.viewType = vt;
  model.view = String(obj.view ?? obj.View ?? '').trim();

  const params = (obj.params ?? obj.Params) as Record<string, unknown> | undefined;
  if (params && typeof params === 'object') {
    model.mode = parseMode(params.mode);
  }

  const clientsRaw = obj.clients ?? obj.Clients;
  if (clientsRaw && typeof clientsRaw === 'object' && !Array.isArray(clientsRaw)) {
    for (const [key, val] of Object.entries(clientsRaw as Record<string, unknown>)) {
      if (!key.trim()) continue;
      const slice = parseSliceRow(key, val);
      model.clients.push({
        client: key.trim().toLowerCase(),
        viewType: slice.viewType,
        view: slice.view,
        mode: slice.mode
      });
    }
  }

  const nodesRaw = obj.nodes ?? obj.Nodes;
  if (nodesRaw && typeof nodesRaw === 'object' && !Array.isArray(nodesRaw)) {
    for (const [key, val] of Object.entries(nodesRaw as Record<string, unknown>)) {
      if (!key.trim()) continue;
      const slice = parseSliceRow(key, val);
      model.nodes.push({
        activityKey: key.trim(),
        viewType: slice.viewType,
        view: slice.view,
        mode: slice.mode
      });
    }
  }

  // 兼容旧 FormCustomViewPath
  if (!model.view && fallbackViewPath?.trim()) {
    model.viewType = 'route';
    model.view = fallbackViewPath.trim();
  }

  return model;
}

function packSlice(row: {
  viewType?: FormBindViewType | '';
  view?: string;
  mode?: '' | 'edit' | 'view' | 'summary';
}): Record<string, unknown> | null {
  const node: Record<string, unknown> = {};
  if (row.viewType) node.viewType = row.viewType;
  if (row.view?.trim()) node.view = row.view.trim();
  if (row.mode) node.params = { mode: row.mode };
  return Object.keys(node).length ? node : null;
}

export function packFormBindJson(model: FormBindEditorModel): string {
  const root: Record<string, unknown> = {
    viewType: model.viewType || 'component',
    view: (model.view || '').trim()
  };
  if (model.mode) {
    root.params = { mode: model.mode };
  }

  const clients: Record<string, unknown> = {};
  for (const row of model.clients || []) {
    const key = String(row.client || '')
      .trim()
      .toLowerCase();
    if (!key) continue;
    const packed = packSlice(row);
    if (packed) clients[key] = packed;
  }
  if (Object.keys(clients).length) root.clients = clients;

  const nodes: Record<string, unknown> = {};
  for (const row of model.nodes || []) {
    const key = String(row.activityKey || '').trim();
    if (!key) continue;
    const packed = packSlice(row);
    if (packed) nodes[key] = packed;
  }
  if (Object.keys(nodes).length) root.nodes = nodes;
  return JSON.stringify(root);
}

/** 发布前：至少 default 或 pc（或流程根 view）可解析 */
export function assertFormBindPcResolvable(model: FormBindEditorModel | null | undefined): void {
  if (!model) return;
  const rootView = String(model.view || '').trim();
  if (rootView) return;
  const hasPcOrDefault = (model.clients || []).some((c) => {
    const k = String(c.client || '')
      .trim()
      .toLowerCase();
    return (k === 'pc' || k === 'default') && String(c.view || '').trim();
  });
  if (hasPcOrDefault) return;
  const hasOtherClient = (model.clients || []).some((c) => String(c.view || '').trim());
  if (hasOtherClient) {
    throw new Error('已配置 APP/Pad 端覆盖时，请同时配置流程默认或 PC/default 展示地址');
  }
}
