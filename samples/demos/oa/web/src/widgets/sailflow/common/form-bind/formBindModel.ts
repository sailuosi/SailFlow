/** 流程编辑用的表单绑定模型（pack → FormBindJson） */

export type FormBindViewType = 'component' | 'route' | 'url' | 'native';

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
  nodes: FormBindNodeRow[];
};

export function createEmptyFormBindEditor(): FormBindEditorModel {
  return {
    viewType: 'component',
    view: '',
    mode: '',
    nodes: []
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

  const vt = String(obj.viewType ?? obj.ViewType ?? '').trim().toLowerCase();
  if (vt === 'component' || vt === 'route' || vt === 'url' || vt === 'native') {
    model.viewType = vt;
  }
  model.view = String(obj.view ?? obj.View ?? '').trim();

  const params = (obj.params ?? obj.Params) as Record<string, unknown> | undefined;
  if (params && typeof params === 'object') {
    const mode = String(params.mode ?? '').trim();
    if (mode === 'edit' || mode === 'view' || mode === 'summary') model.mode = mode;
  }

  const nodesRaw = obj.nodes ?? obj.Nodes;
  if (nodesRaw && typeof nodesRaw === 'object' && !Array.isArray(nodesRaw)) {
    for (const [key, val] of Object.entries(nodesRaw as Record<string, unknown>)) {
      if (!key.trim()) continue;
      const n = (val && typeof val === 'object' ? val : {}) as Record<string, unknown>;
      const nVt = String(n.viewType ?? n.ViewType ?? '').trim().toLowerCase();
      const nParams = (n.params ?? n.Params) as Record<string, unknown> | undefined;
      const nMode = String(nParams?.mode ?? '').trim();
      model.nodes.push({
        activityKey: key.trim(),
        viewType:
          nVt === 'component' || nVt === 'route' || nVt === 'url' || nVt === 'native' ? nVt : '',
        view: String(n.view ?? n.View ?? '').trim(),
        mode: nMode === 'edit' || nMode === 'view' || nMode === 'summary' ? nMode : ''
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

export function packFormBindJson(model: FormBindEditorModel): string {
  const root: Record<string, unknown> = {
    viewType: model.viewType || 'component',
    view: (model.view || '').trim()
  };
  if (model.mode) {
    root.params = { mode: model.mode };
  }
  const nodes: Record<string, unknown> = {};
  for (const row of model.nodes || []) {
    const key = String(row.activityKey || '').trim();
    if (!key) continue;
    const node: Record<string, unknown> = {};
    if (row.viewType) node.viewType = row.viewType;
    if (row.view?.trim()) node.view = row.view.trim();
    if (row.mode) node.params = { mode: row.mode };
    if (Object.keys(node).length) nodes[key] = node;
  }
  if (Object.keys(nodes).length) root.nodes = nodes;
  return JSON.stringify(root);
}
