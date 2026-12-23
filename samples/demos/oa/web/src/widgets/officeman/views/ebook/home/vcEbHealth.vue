<template>
  <div class="eb-card" :style="{ minHeight: height ? height + 'px' : undefined }">
    <div class="eb-card__head">
      <div class="eb-card__title">创作健康</div>
      <el-link type="primary" :underline="false" @click="goTopic">全部 ›</el-link>
    </div>
    <div class="eb-health__list">
      <div v-for="item in items" :key="item.key" class="eb-health__item" @click="go(item.path)">
        <svg class="eb-health__gauge" viewBox="0 0 72 72" :aria-label="`${item.label} ${item.value}%`">
          <circle cx="36" cy="36" r="26" fill="none" stroke="#e8eef6" stroke-width="7" />
          <circle
            cx="36"
            cy="36"
            r="26"
            fill="none"
            :stroke="item.color"
            stroke-width="7"
            stroke-linecap="round"
            :stroke-dasharray="item.dash"
            transform="rotate(-90 36 36)"
          />
          <text x="36" y="40" text-anchor="middle" font-size="12" font-weight="700" fill="#12203a">{{ item.value }}%</text>
        </svg>
        <div class="eb-health__meta">
          <div class="eb-health__label">{{ item.label }}</div>
          <div class="eb-health__status" :class="item.level">{{ item.status }}</div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue';
import { useRouter } from 'vue-router';
import { useEbHomeDashboard } from './useEbHomeDashboard.js';

defineOptions({ name: 'vcEbHealth' });

defineProps({
  vc: Object,
  cell: Object,
  para: Object,
  height: { default: null },
  width: { default: null }
});

const router = useRouter();
const { data, refresh } = useEbHomeDashboard();
const RING = 2 * Math.PI * 26;

const items = computed(() => {
  const h = data.value?.health || {};
  return [
    {
      key: 'mat',
      label: '素材消化率',
      value: Number(h.matDigestRate) || 0,
      path: '/officeman/material',
      ...levelOf(Number(h.matDigestRate) || 0)
    },
    {
      key: 'topic',
      label: '选题完结率',
      value: Number(h.topicFinishRate) || 0,
      path: '/officeman/topic',
      ...levelOf(Number(h.topicFinishRate) || 0)
    },
    {
      key: 'note',
      label: '笔记报告完整度',
      value: Number(h.noteReportRate) || 0,
      path: '/officeman/note',
      ...levelOf(Number(h.noteReportRate) || 0)
    }
  ].map((item) => {
    const pct = Math.max(0, Math.min(100, item.value));
    const filled = (pct / 100) * RING;
    return {
      ...item,
      value: pct,
      color: pct >= 90 ? '#1a8f62' : pct >= 70 ? '#2b63d6' : '#c47a12',
      dash: `${filled.toFixed(1)} ${RING.toFixed(1)}`
    };
  });
});

function levelOf(v) {
  if (v >= 90) return { status: '优秀', level: 'excellent' };
  if (v >= 70) return { status: '良好', level: 'good' };
  return { status: '待提升', level: 'warn' };
}

function go(path) {
  router.push(path);
}

function goTopic() {
  router.push('/officeman/topic');
}

defineExpose({ refresh });
</script>

<style scoped>
.eb-card {
  height: 100%;
  box-sizing: border-box;
  margin: 0;
  padding: 16px 16px 14px;
  border-radius: 18px;
  background: #fff;
  border: 1px solid #d5deeb;
  box-shadow: 0 10px 28px rgba(18, 32, 58, 0.08);
  display: flex;
  flex-direction: column;
}

.eb-card__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.eb-card__title {
  font-size: 16px;
  font-weight: 720;
  color: #12203a;
}

.eb-health__list {
  margin-top: 8px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  flex: 1;
}

.eb-health__item {
  display: grid;
  grid-template-columns: 72px 1fr;
  gap: 10px;
  align-items: center;
  padding: 6px 4px;
  cursor: pointer;
  border-radius: 10px;
}

.eb-health__item:hover {
  background: #f3f6fb;
}

.eb-health__gauge {
  width: 72px;
  height: 72px;
  display: block;
}

.eb-health__label {
  font-size: 14px;
  font-weight: 650;
  color: #12203a;
}

.eb-health__status {
  display: inline-block;
  margin-top: 6px;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 650;
}

.eb-health__status.excellent {
  background: #e3f5ec;
  color: #146b49;
}

.eb-health__status.good {
  background: #e7eefc;
  color: #1d4ea8;
}

.eb-health__status.warn {
  background: #f8eedc;
  color: #8a5608;
}
</style>
