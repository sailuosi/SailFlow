<template>
  <div class="eb-statbar" :style="{ minHeight: height ? height + 'px' : undefined }">
    <div
      v-for="card in cards"
      :key="card.key"
      class="eb-statbar__card"
      @click="go(card.path)"
    >
      <div class="eb-statbar__icon" :style="{ background: card.iconBg, color: card.color }">
        <SvgIcon :name="card.icon" />
      </div>
      <div class="eb-statbar__main">
        <div class="eb-statbar__label">{{ card.label }}</div>
        <div class="eb-statbar__value">{{ card.value }}</div>
        <div class="eb-statbar__sub" :style="{ color: card.color }">
          +{{ card.weekNew }} 本周新增
        </div>
      </div>
      <EbMiniSpark :values="card.spark" :color="card.color" />
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue';
import { useRouter } from 'vue-router';
import { useEbHomeDashboard } from './useEbHomeDashboard.js';
import EbMiniSpark from './EbMiniSpark.vue';

defineOptions({ name: 'vcEbStatBar' });

defineProps({
  vc: Object,
  cell: Object,
  para: Object,
  height: { default: null },
  width: { default: null }
});

const router = useRouter();
const { data, refresh } = useEbHomeDashboard();

const cards = computed(() => {
  const s = data.value?.stats || {};
  const sparks = s.sparklines || {};
  return [
    {
      key: 'topic',
      label: '选题总数',
      value: s.topicTotal ?? 0,
      weekNew: s.topicWeekNew ?? 0,
      spark: sparks.topic || [],
      path: '/officeman/topic',
      icon: 'fa fa-lightbulb-o',
      color: '#2b63d6',
      iconBg: '#e7eefc'
    },
    {
      key: 'mat',
      label: '素材收藏',
      value: s.matTotal ?? 0,
      weekNew: s.matWeekNew ?? 0,
      spark: sparks.mat || [],
      path: '/officeman/material',
      icon: 'fa fa-folder-o',
      color: '#c47a12',
      iconBg: '#f8eedc'
    },
    {
      key: 'note',
      label: '笔记份数',
      value: s.noteTotal ?? 0,
      weekNew: s.noteWeekNew ?? 0,
      spark: sparks.note || [],
      path: '/officeman/note',
      icon: 'fa fa-file-text-o',
      color: '#2b63d6',
      iconBg: '#e7eefc'
    },
    {
      key: 'published',
      label: '已发布',
      value: s.published ?? 0,
      weekNew: s.publishedWeek ?? 0,
      spark: sparks.published || [],
      path: '/officeman/topic',
      icon: 'fa fa-check-circle',
      color: '#1a8f62',
      iconBg: '#e3f5ec'
    }
  ];
});

function go(path) {
  router.push(path);
}

defineExpose({ refresh });
</script>

<style scoped>
.eb-statbar {
  height: 100%;
  box-sizing: border-box;
  padding: 0;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
  container-type: inline-size;
}

.eb-statbar__card {
  border-radius: 18px;
  background: #fff;
  border: 1px solid #d5deeb;
  box-shadow: 0 10px 28px rgba(18, 32, 58, 0.08);
  padding: 16px;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  gap: 12px;
  align-items: center;
  cursor: pointer;
  min-width: 0;
  transition: border-color 0.15s ease;
}

.eb-statbar__card:hover {
  border-color: #b7c8e2;
}

.eb-statbar__icon {
  width: 42px;
  height: 42px;
  border-radius: 13px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
}

.eb-statbar__main {
  min-width: 0;
}

.eb-statbar__label {
  font-size: 12px;
  color: #5d6d86;
  white-space: nowrap;
}

.eb-statbar__value {
  margin-top: 2px;
  font-size: 26px;
  font-weight: 750;
  letter-spacing: -0.03em;
  color: #12203a;
  line-height: 1.1;
}

.eb-statbar__sub {
  margin-top: 5px;
  font-size: 12px;
  font-weight: 650;
  white-space: nowrap;
}

@container (max-width: 860px) {
  .eb-statbar__card {
    grid-template-columns: auto minmax(0, 1fr);
  }

  .eb-statbar :deep(.eb-spark) {
    display: none;
  }
}

@media (max-width: 1100px) {
  .eb-statbar {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
