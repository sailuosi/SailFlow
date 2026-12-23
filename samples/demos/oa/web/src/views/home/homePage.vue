<template>
  <div class="home-page">
    <BorderlessDiv
      :margin-top="14"
      :margin-right="14"
      :margin-bottom="14"
      :margin-left="homeLeft"
    >
      <paotal v-if="portalKey || portalOid" :name="portalKey" :oid="portalOid" :disabled="true" />
    </BorderlessDiv>
  </div>
</template>

<script setup lang="ts">
import { computed, onActivated, onMounted, onUnmounted, ref } from 'vue';
import paotal from '@/ui/portal/paotal.vue';
import { getHomePortal } from '@/api/system/portalCommon.js';
import mittBus from '@/utils/mitt';
import { useAppStore } from '@/store/modules/app';
import { useThemeStore } from '@/store/modules/theme';

defineOptions({ name: 'HomePage' });

const portalKey = ref('');
const portalOid = ref('');
const currentPageCode = ref('home');
const appStore = useAppStore();
const themeStore = useThemeStore();
const homeLeft = computed(() => {
  if (appStore.isMobile) return 14;
  const sider = appStore.siderCollapse ? themeStore.sider.collapsedWidth : themeStore.sider.width;
  return 14 + sider + 14;
});

/** 从 getHomePortal 响应中解析门户行 */
function parseHomePortalRow(res: any) {
  if (!res || res.status === 'error') return null;
  if (res.status === 'success' && res.data && (res.data.portalKey || res.data.oid)) {
    return res.data;
  }
  if (res.status === 'success' && (res.portalKey || res.oid)) {
    return res;
  }
  if (res.data?.portalKey || res.data?.oid) return res.data;
  if (res.portalKey || res.oid) return res;
  return null;
}

function applyPortalRow(row: { portalKey?: string; oid?: string }) {
  portalKey.value = row.portalKey ? String(row.portalKey) : '';
  portalOid.value = row.oid ? String(row.oid) : '';
}

const loadHomePortalKey = async (pageCode?: string) => {
  if (pageCode) {
    currentPageCode.value = pageCode;
  }
  try {
    const res: any = await getHomePortal(currentPageCode.value);
    const row = parseHomePortalRow(res);
    if (row) {
      applyPortalRow(row);
      return;
    }
    portalKey.value = '';
    portalOid.value = '';
  } catch {
    portalKey.value = '';
    portalOid.value = '';
  }
};

const onHomePageChanged = (pageCode?: string) => {
  if (!pageCode) return;
  loadHomePortalKey(pageCode);
};

onMounted(() => {
  mittBus.on('onHomePageChanged', onHomePageChanged);
  loadHomePortalKey('home');
});

onUnmounted(() => {
  mittBus.off('onHomePageChanged', onHomePageChanged);
});

onActivated(() => {
  loadHomePortalKey(currentPageCode.value || 'home');
});
</script>

<style scoped>
.home-page {
  box-sizing: border-box;
  width: 100%;
  height: 100%;
  min-height: 0;
  background:
    radial-gradient(900px 420px at 78% -8%, rgba(74, 122, 196, 0.38), transparent 58%),
    linear-gradient(165deg, #b7cbe6 0%, #d5e1f1 46%, #e7eef6 100%);
}
</style>
