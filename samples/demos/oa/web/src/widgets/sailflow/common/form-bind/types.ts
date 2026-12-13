import type { FormViewType } from './bizFormRegistry';

export type ResolvedFormBind = {
  client?: string;
  viewType?: FormViewType | string;
  view?: string;
  params?: Record<string, unknown>;
  bizPkProp?: string;
  editableProp?: string;
  source?: string;
};

export function pickResolvedFormBind(raw: unknown): ResolvedFormBind | null {
  if (!raw || typeof raw !== 'object') return null;
  const o = raw as Record<string, unknown>;
  const viewType = String(o.ViewType ?? o.viewType ?? '').trim();
  const view = String(o.View ?? o.view ?? '').trim();
  if (!viewType && !view) return null;
  return {
    client: String(o.Client ?? o.client ?? 'pc'),
    viewType: viewType || 'component',
    view,
    params: (o.Params ?? o.params) as Record<string, unknown> | undefined,
    bizPkProp: String(o.BizPkProp ?? o.bizPkProp ?? '') || undefined,
    editableProp: String(o.EditableProp ?? o.editableProp ?? '') || undefined,
    source: String(o.Source ?? o.source ?? '')
  };
}
