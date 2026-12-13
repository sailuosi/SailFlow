import type { Component } from 'vue';

/**
 * 办理槽位组件解析（对齐菜单路径 normalize，但用 handle glob，不进 elegant views）。
 */
const handleModules = import.meta.glob<{ default: Component }>(
  '@/widgets/sailflow/common/components/handle/**/*.vue'
);

const SAIL_HANDLE_ALIAS: Record<string, string> = {
  // 旧路径占位；当前 Panel 均在 common/components/handle
};

function normalizePath(raw: string): string {
  let p = String(raw || '')
    .trim()
    .replaceAll('\\', '/');
  if (!p) return '';

  const aliased = SAIL_HANDLE_ALIAS[p];
  if (aliased) p = aliased;

  if (p.startsWith('src/')) p = p.slice(4);
  if (p.startsWith('/src/')) p = p.slice(5);
  if (p.startsWith('@/')) p = p.slice(2);

  // widgets/... → /src/widgets/... 以匹配 glob key
  if (p.startsWith('widgets/')) p = `/src/${p}`;
  if (!p.startsWith('/') && p.includes('widgets/')) {
    const i = p.indexOf('widgets/');
    p = `/src/${p.slice(i)}`;
  }

  if (!p.endsWith('.vue')) p = `${p}.vue`;
  return p;
}

/** glob keys 形如 /src/widgets/sailflow/common/components/handle/TimeOffBizPanel.vue */
function buildLookup(): Map<string, () => Promise<{ default: Component }>> {
  const map = new Map<string, () => Promise<{ default: Component }>>();
  for (const [key, loader] of Object.entries(handleModules)) {
    const n = key.replaceAll('\\', '/');
    map.set(n, loader as () => Promise<{ default: Component }>);
    // 短键：文件名
    const base = n.split('/').pop() || '';
    if (base) map.set(base.toLowerCase(), loader as () => Promise<{ default: Component }>);
  }
  return map;
}

const lookup = buildLookup();

export async function resolveSailFormView(viewPath?: string | null): Promise<Component | null> {
  const normalized = normalizePath(viewPath || '');
  if (!normalized) return null;

  const loader =
    lookup.get(normalized) ||
    lookup.get(normalized.toLowerCase()) ||
    lookup.get((normalized.split('/').pop() || '').toLowerCase());

  if (!loader) {
    console.warn('[form-bind] component not found', { viewPath, normalized, keys: [...lookup.keys()].slice(0, 8) });
    return null;
  }

  try {
    const mod = await loader();
    return mod?.default ?? null;
  } catch (e) {
    console.warn('[form-bind] load failed', viewPath, e);
    return null;
  }
}
