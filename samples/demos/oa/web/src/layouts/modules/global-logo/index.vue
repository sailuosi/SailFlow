<script setup lang="ts">
import { computed } from 'vue';
import { $t } from '@/locales';
import { useThemeStore } from '@/store/modules/theme';

defineOptions({
  name: 'GlobalLogo'
});

interface Props {
  /** Whether to show the title */
  showTitle?: boolean;
}

withDefaults(defineProps<Props>(), {
  showTitle: true
});

const themeStore = useThemeStore();
const isCardSider = computed(() => themeStore.layout.mode === 'vertical-card');
</script>

<template>
  <RouterLink to="/" class="w-full flex-center nowrap-hidden" :class="{ 'is-card-brand': isCardSider }">
    <span v-if="isCardSider" class="brand-mark">S</span>
    <SystemLogo v-else />
    <h2
      v-show="showTitle"
      class="pl-8px text-16px font-bold transition duration-300 ease-in-out sys-name"
      :class="isCardSider ? 'brand-name' : 'text-primary'"
    >
      {{ $t('system.title') }}
    </h2>
  </RouterLink>
</template>

<style scoped>
.is-card-brand {
  justify-content: flex-start;
  gap: 8px;
}

.brand-mark {
  width: 28px;
  height: 28px;
  border-radius: 8px;
  background: var(--oa-accent, #1b3f78);
  color: #fff;
  display: grid;
  place-items: center;
  font-size: 13px;
  font-weight: 700;
  flex: 0 0 28px;
}

.brand-name {
  padding-left: 0;
  color: var(--oa-accent, #1b3f78);
}
</style>
