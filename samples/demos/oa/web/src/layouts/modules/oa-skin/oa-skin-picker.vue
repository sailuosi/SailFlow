<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import {
  applyOaSkin,
  currentOaSkin,
  isOaSkinId,
  OA_SKINS,
  type OaSkinId
} from '@/theme/oa-skins';
import { useThemeStore } from '@/store/modules/theme';
import { useOaSkinPickerState } from './oa-skin-picker-state';

defineOptions({
  name: 'OaSkinPicker'
});

const themeStore = useThemeStore();
const { visible, openSeq } = useOaSkinPickerState();
const draft = ref<OaSkinId>('navy');
const iframeKey = ref(0);

const previewSrc = computed(() => {
  const dark = themeStore.darkMode ? '1' : '0';
  return `/mockups/page-title-bar-a.html?embed=1&palette=${draft.value}&dark=${dark}`;
});

function resetDraft() {
  draft.value = currentOaSkin();
  iframeKey.value += 1;
}

function onMessage(ev: MessageEvent) {
  const data = ev.data;
  if (!data || data.type !== 'oa-skin-preview') return;
  if (isOaSkinId(data.palette)) draft.value = data.palette;
}

function applyDraft() {
  applyOaSkin(draft.value, true);
  visible.value = false;
}

watch(openSeq, () => {
  resetDraft();
});

onMounted(() => {
  window.addEventListener('message', onMessage);
});

onBeforeUnmount(() => {
  window.removeEventListener('message', onMessage);
});
</script>

<template>
  <ElDialog
    v-model="visible"
    class="oa-skin-dialog"
    title="皮肤"
    width="92vw"
    top="4vh"
    append-to-body
    destroy-on-close
  >
    <p class="oa-skin-dialog__hint">
      预览中切换配色不会改系统。确认后点「应用」，当前选择为「{{ OA_SKINS[draft].name }}」。
    </p>
    <iframe
      :key="iframeKey"
      class="oa-skin-dialog__frame"
      :src="previewSrc"
      title="皮肤预览"
    ></iframe>
    <template #footer>
      <ElButton @click="visible = false">取消</ElButton>
      <ElButton type="primary" @click="applyDraft">应用</ElButton>
    </template>
  </ElDialog>
</template>

<style scoped>
.oa-skin-dialog__hint {
  margin: 0 0 10px;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

.oa-skin-dialog__frame {
  display: block;
  width: 100%;
  height: min(72vh, 760px);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: transparent;
}
</style>

<style>
.oa-skin-dialog .el-dialog__body {
  padding-top: 8px;
}
</style>
