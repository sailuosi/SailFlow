import { watch } from 'vue';
import { localStg } from '@/utils/storage';
import { useThemeStore } from '@/store/modules/theme';

export const OA_SKIN_IDS = ['navy', 'mist', 'sand', 'celadon', 'dusk'] as const;

export type OaSkinId = (typeof OA_SKIN_IDS)[number];

export interface OaSkinMeta {
  id: OaSkinId;
  name: string;
  desc: string;
  light: string;
  dark: string;
}

export const OA_SKINS: Record<OaSkinId, OaSkinMeta> = {
  navy: {
    id: 'navy',
    name: '海军雾',
    desc: '贴近现工作台海军蓝。标题栏浅海军洗色，底纹是细波线。',
    light: '#16325c',
    dark: '#8fb0e8'
  },
  mist: {
    id: 'mist',
    name: '晨雾蓝',
    desc: '更亮的雾蓝氛围。标题栏点阵底纹，整体更轻。',
    light: '#2f5f9a',
    dark: '#8eb6ea'
  },
  sand: {
    id: 'sand',
    name: '暖沙金',
    desc: '暖纸氛围，呼应玻璃卡的暖棕投影。标题栏细横纹。',
    light: '#8a5a32',
    dark: '#e0b57a'
  },
  celadon: {
    id: 'celadon',
    name: '青瓷',
    desc: 'OA 青绿。标题栏水波纹，办理页会更柔。',
    light: '#0f7a6c',
    dark: '#5dccb8'
  },
  dusk: {
    id: 'dusk',
    name: '暮紫',
    desc: '紫蓝氛围，呼应现页淡紫光斑。标题栏斜线底纹。',
    light: '#5b4b8a',
    dark: '#c2b0ff'
  }
};

export const OA_SKIN_LIST = OA_SKIN_IDS.map(id => OA_SKINS[id]);

export function isOaSkinId(value: unknown): value is OaSkinId {
  return typeof value === 'string' && (OA_SKIN_IDS as readonly string[]).includes(value);
}

export function readOaSkin(): OaSkinId {
  const saved = localStg.get('oaSkin');
  return isOaSkinId(saved) ? saved : 'navy';
}

export function currentOaSkin(): OaSkinId {
  const attr = document.documentElement.dataset.oaSkin;
  return isOaSkinId(attr) ? attr : readOaSkin();
}

function paintOaSkin(id: OaSkinId) {
  const themeStore = useThemeStore();
  const skin = OA_SKINS[id];
  document.documentElement.dataset.oaSkin = id;
  themeStore.updateThemeColors('primary', themeStore.darkMode ? skin.dark : skin.light);
}

/** 套用皮肤；persist 为 true 时写入 localStorage */
export function applyOaSkin(id: OaSkinId, persist = true) {
  paintOaSkin(id);
  if (persist) localStg.set('oaSkin', id);
}

let watchingDark = false;

/** 启动时恢复皮肤，并在浅色/深色切换时同步主色 */
export function setupOaSkin() {
  paintOaSkin(readOaSkin());
  if (watchingDark) return;
  watchingDark = true;
  const themeStore = useThemeStore();
  watch(
    () => themeStore.darkMode,
    () => {
      paintOaSkin(currentOaSkin());
    }
  );
}
