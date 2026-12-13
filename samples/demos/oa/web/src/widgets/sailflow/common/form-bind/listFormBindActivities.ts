/** 从 BPMN XmlContent 列出办理表单绑定可选节点（UserTask/Task） */

export type FormBindActivityOption = {
  /** nodes 键：优先 sf:code，否则 BPMN id */
  key: string;
  /** 展示名（name，空则回落 key） */
  label: string;
  /** BPMN 定义 id */
  id: string;
};

function localName(el: Element): string {
  return (el.localName || el.tagName?.split(':').pop() || '').toLowerCase();
}

function attr(el: Element, ...names: string[]): string {
  for (const n of names) {
    const v = el.getAttribute(n);
    if (v != null && String(v).trim()) return String(v).trim();
  }
  // 命名空间属性：sf:code
  for (let i = 0; i < el.attributes.length; i++) {
    const a = el.attributes.item(i);
    if (!a) continue;
    const ln = (a.localName || a.name.split(':').pop() || '').toLowerCase();
    if (names.some((n) => n.toLowerCase() === ln || n.toLowerCase().endsWith(':' + ln))) {
      const v = String(a.value || '').trim();
      if (v) return v;
    }
  }
  return '';
}

/**
 * 扫 userTask / task；key = sf:code（或 code）非空则用之，否则 id。
 */
export function listFormBindActivitiesFromXml(xml: string | null | undefined): FormBindActivityOption[] {
  if (!xml || !String(xml).trim()) return [];
  try {
    const doc = new DOMParser().parseFromString(String(xml), 'text/xml');
    if (doc.querySelector('parsererror')) return [];

    const all = Array.from(doc.getElementsByTagName('*')) as Element[];
    const tasks = all.filter((el) => {
      const ln = localName(el);
      return ln === 'usertask' || ln === 'task';
    });

    const out: FormBindActivityOption[] = [];
    const seen = new Set<string>();
    for (const el of tasks) {
      const id = attr(el, 'id');
      if (!id) continue;
      const code = attr(el, 'sf:code', 'code');
      const key = code || id;
      if (seen.has(key.toLowerCase())) continue;
      seen.add(key.toLowerCase());
      const name = attr(el, 'name');
      out.push({
        key,
        id,
        label: name || key
      });
    }
    return out;
  } catch {
    return [];
  }
}

export function formatFormBindActivityLabel(opt: FormBindActivityOption): string {
  if (opt.label && opt.label !== opt.key) return `${opt.label}（${opt.key}）`;
  return opt.key;
}
