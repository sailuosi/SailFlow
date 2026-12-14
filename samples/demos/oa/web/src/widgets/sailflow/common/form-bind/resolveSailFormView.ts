import type { Component } from 'vue';
import { views as elegantViews } from '@/router/elegant/imports';

/**
 * 办理槽位组件解析：优先 elegant views（菜单同形 Biz_/Page），
 * 再落 Biz_/VC_/vc* glob（门户兼容），不限 sailflow/handle。
 */
const pageModules = import.meta.glob<{ default: Component }>('@/widgets/**/Page/Biz_*.vue');
const vcModules = import.meta.glob<{ default: Component }>('@/widgets/**/VC/**/*.vue');
const vcLowerModules = import.meta.glob<{ default: Component }>('@/widgets/**/vc*.vue');

type Loader = () => Promise<{ default: Component }>;

function stripCopiedSrcPathPrefix(raw: string): string {
  let p = String(raw || '')
    .trim()
    .replaceAll('\\', '/');
  if (p.startsWith('./')) p = p.slice(2);
  if (p.startsWith('src/')) p = p.slice(4);
  if (p.startsWith('/src/')) p = p.slice(5);
  if (p.startsWith('@/')) p = p.slice(2);
  return p;
}

/** 菜单同形：widgets/.../Biz_Xxx.vue → _widgets_..._Biz_Xxx */
function toElegantKey(raw: string): string {
  let component = stripCopiedSrcPathPrefix(raw);
  component = component.replaceAll('\\', '_').replaceAll('/', '_');
  if (component.startsWith('src_')) component = component.substring(4);
  if (component.startsWith('widgets_')) {
    component = `_widgets_${component.substring(8)}`;
  }
  if (component.endsWith('.vue')) {
    component = component.substring(0, component.length - 4);
  }
  return component;
}

function normalizeGlobPath(raw: string): string {
  let p = stripCopiedSrcPathPrefix(raw);
  if (p.startsWith('widgets/')) p = `/src/${p}`;
  if (!p.startsWith('/') && p.includes('widgets/')) {
    const i = p.indexOf('widgets/');
    p = `/src/${p.slice(i)}`;
  }
  if (!p.endsWith('.vue')) p = `${p}.vue`;
  return p.replaceAll('\\', '/');
}

function buildGlobLookup(
  modules: Record<string, () => Promise<unknown>>
): Map<string, Loader> {
  const map = new Map<string, Loader>();
  for (const [key, loader] of Object.entries(modules)) {
    const n = key.replaceAll('\\', '/');
    const fn = loader as Loader;
    map.set(n, fn);
    map.set(n.toLowerCase(), fn);
    const base = n.split('/').pop() || '';
    if (base) map.set(base.toLowerCase(), fn);
  }
  return map;
}

const globLookup = (() => {
  const map = new Map<string, Loader>();
  for (const part of [pageModules, vcModules, vcLowerModules]) {
    for (const [k, v] of buildGlobLookup(part)) {
      if (!map.has(k)) map.set(k, v);
    }
  }
  return map;
})();

export async function resolveSailFormView(viewPath?: string | null): Promise<Component | null> {
  const raw = String(viewPath || '').trim();
  if (!raw) return null;

  // 1) elegant views（与动态菜单同源）
  const elegantKey = toElegantKey(raw);
  const elegantLoader = (elegantViews as Record<string, Loader | undefined>)[elegantKey];
  if (elegantLoader) {
    try {
      const mod = await elegantLoader();
      return mod?.default ?? null;
    } catch (e) {
      console.warn('[form-bind] elegant load failed', viewPath, elegantKey, e);
    }
  }

  // 2) Biz_ / VC_ / vc* glob
  const normalized = normalizeGlobPath(raw);
  const loader =
    globLookup.get(normalized) ||
    globLookup.get(normalized.toLowerCase()) ||
    globLookup.get((normalized.split('/').pop() || '').toLowerCase());

  if (!loader) {
    console.warn('[form-bind] component not found', {
      viewPath,
      elegantKey,
      normalized,
      sampleKeys: [...globLookup.keys()].filter(k => /Handle|Biz_/i.test(k)).slice(0, 12)
    });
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
