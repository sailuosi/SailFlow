/** Demo shim replacing bpmn-js ModelUtil for vue-bpmn wrappers. */

export function getBusinessObject(element: unknown): any {
  const el = element as { businessObject?: unknown; __sailVue?: boolean } | null;
  if (el?.businessObject) return el.businessObject;
  return element;
}

export function is(element: unknown, type: string): boolean {
  const el = element as { type?: string; businessObject?: { $type?: string; $instanceOf?: (t: string) => boolean } } | null;
  if (!el) return false;
  if (el.businessObject?.$instanceOf?.(type)) return true;
  const t = el.type || el.businessObject?.$type || '';
  if (!t) return false;
  if (t === type) return true;
  // allow bpmn:UserTask to match bpmn:Task loosely only when checking Task? keep strict
  return t.endsWith(':' + type.split(':').pop());
}
