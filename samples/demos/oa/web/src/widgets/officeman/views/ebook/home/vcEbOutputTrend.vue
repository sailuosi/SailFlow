<template>
  <div class="eb-card" :style="{ minHeight: height ? height + 'px' : undefined }">
    <div class="eb-card__head">
      <div class="eb-card__title">创作产出</div>
      <div class="eb-card__seg" role="tablist" aria-label="产出区间">
        <button type="button" :class="{ 'is-on': range === 7 }" @click="onRangeChange(7)">近7日</button>
        <button type="button" :class="{ 'is-on': range === 14 }" @click="onRangeChange(14)">近14日</button>
      </div>
    </div>
    <div class="eb-card__hero">
      <div class="eb-card__value">{{ totalSum }}</div>
      <div class="eb-card__sub">近{{ range }}日新增合计 · {{ range === 7 ? '比上周' : '比上期' }} {{ weekCompareText }}</div>
    </div>
    <div class="eb-card__chart" ref="chartRef"></div>
  </div>
</template>

<script setup>
import { computed, ref, watch } from 'vue';
import { useEcharts } from '@/hooks/common/echarts';
import { useEbHomeDashboard } from './useEbHomeDashboard.js';

defineOptions({ name: 'vcEbOutputTrend' });

defineProps({
  vc: Object,
  cell: Object,
  para: Object,
  height: { default: null },
  width: { default: null }
});

const range = ref(7);
const { data, refresh } = useEbHomeDashboard();

const trend = computed(() => data.value?.trend || { labels: [], total: [], topic: [], mat: [], note: [] });

const totalSum = computed(() => (trend.value.total || []).reduce((a, b) => a + (Number(b) || 0), 0));

const weekCompareText = computed(() => {
  const arr = trend.value.total || [];
  if (arr.length < 2) return '+0%';
  const mid = Math.floor(arr.length / 2);
  const recent = arr.slice(mid).reduce((a, b) => a + (Number(b) || 0), 0);
  const prev = arr.slice(0, mid).reduce((a, b) => a + (Number(b) || 0), 0);
  if (prev <= 0) return recent > 0 ? '+100%' : '+0%';
  const pct = Math.round(((recent - prev) / prev) * 1000) / 10;
  return `${pct >= 0 ? '+' : ''}${pct}%`;
});

const { domRef: chartRef, updateOptions } = useEcharts(() => ({
  tooltip: { trigger: 'axis' },
  grid: { left: 32, right: 12, top: 18, bottom: 28 },
  xAxis: {
    type: 'category',
    boundaryGap: false,
    data: [],
    axisLine: { show: false },
    axisTick: { show: false },
    axisLabel: { color: '#5d6d86' }
  },
  yAxis: {
    type: 'value',
    minInterval: 1,
    splitLine: { lineStyle: { color: '#e4ebf4' } },
    axisLabel: { color: '#5d6d86' }
  },
  series: [
    {
      name: '产出',
      type: 'line',
      smooth: true,
      symbol: 'circle',
      symbolSize: 7,
      color: '#2b63d6',
      itemStyle: { color: '#fff', borderColor: '#2b63d6', borderWidth: 2 },
      areaStyle: {
        color: {
          type: 'linear',
          x: 0,
          y: 0,
          x2: 0,
          y2: 1,
          colorStops: [
            { offset: 0, color: 'rgba(43,99,214,0.28)' },
            { offset: 1, color: 'rgba(43,99,214,0.02)' }
          ]
        }
      },
      data: []
    }
  ]
}));

watch(
  () => [trend.value.labels, trend.value.total],
  async () => {
    await updateOptions((opts) => {
      opts.xAxis.data = trend.value.labels || [];
      opts.series[0].data = trend.value.total || [];
      return opts;
    });
  },
  { immediate: true, deep: true }
);

function onRangeChange(days) {
  if (range.value === days) return;
  range.value = days;
  refresh(days);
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
  gap: 8px;
}

.eb-card__title {
  font-size: 16px;
  font-weight: 720;
  color: #12203a;
}

.eb-card__seg {
  display: inline-flex;
  background: #eef3fb;
  border-radius: 999px;
  padding: 3px;
}

.eb-card__seg button {
  border: 0;
  background: transparent;
  color: #5d6d86;
  font: inherit;
  font-size: 12px;
  padding: 5px 10px;
  border-radius: 999px;
  cursor: pointer;
}

.eb-card__seg button.is-on {
  background: #fff;
  color: #12203a;
  font-weight: 650;
  box-shadow: 0 1px 3px rgba(18, 32, 58, 0.08);
}

.eb-card__hero {
  margin-top: 10px;
}

.eb-card__value {
  font-size: 32px;
  font-weight: 750;
  letter-spacing: -0.04em;
  color: #12203a;
}

.eb-card__sub {
  margin-top: 4px;
  font-size: 12px;
  color: #1a8f62;
  font-weight: 650;
}

.eb-card__chart {
  flex: 1;
  min-height: 140px;
  margin-top: 8px;
}
</style>
