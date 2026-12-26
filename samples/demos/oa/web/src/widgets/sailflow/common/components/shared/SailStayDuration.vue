<template>
  <span class="sail-stay" :title="titleText">{{ text }}</span>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { formatStayDuration, parseStayTime } from '@sail/utils/stayDuration';

defineOptions({ name: 'SailStayDuration' });

const props = defineProps<{
  time?: string | number | Date | null;
}>();

const now = ref(new Date());
let timer: ReturnType<typeof setInterval> | undefined;

const text = computed(() => formatStayDuration(props.time, now.value));
const titleText = computed(() => {
  const start = parseStayTime(props.time);
  if (!start) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${start.getFullYear()}-${pad(start.getMonth() + 1)}-${pad(start.getDate())} ${pad(start.getHours())}:${pad(start.getMinutes())}`;
});

function tick() {
  now.value = new Date();
}

onMounted(() => {
  timer = setInterval(tick, 60000);
});

onBeforeUnmount(() => {
  if (timer) clearInterval(timer);
});

watch(
  () => props.time,
  () => tick()
);
</script>

<style scoped>
.sail-stay {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 64px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #eef4ff;
  color: #1d4ed8;
  font-size: 13px;
  font-weight: 700;
  line-height: 1.2;
  white-space: nowrap;
}
</style>
