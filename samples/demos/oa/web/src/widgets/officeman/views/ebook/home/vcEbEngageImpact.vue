<template>
  <div class="eb-card" :style="{ minHeight: height ? height + 'px' : undefined }">
    <div class="eb-card__head">
      <div class="eb-card__title">互动影响</div>
      <span class="eb-card__scope">累计</span>
    </div>
    <div class="eb-engage__list">
      <div v-for="item in items" :key="item.key" class="eb-engage__item" @click="goNote">
        <div class="eb-engage__icon" :style="{ background: item.bg, color: item.color }">
          <SvgIcon :name="item.icon" />
        </div>
        <div class="eb-engage__meta">
          <div class="eb-engage__label">{{ item.label }}</div>
          <div class="eb-engage__hint">来自笔记互动字段汇总</div>
          <div class="eb-engage__bar">
            <i :style="{ width: item.bar + '%', background: item.color }"></i>
          </div>
        </div>
        <div class="eb-engage__value">{{ formatNum(item.value) }}</div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue';
import { useRouter } from 'vue-router';
import { useEbHomeDashboard } from './useEbHomeDashboard.js';

defineOptions({ name: 'vcEbEngageImpact' });

defineProps({
  vc: Object,
  cell: Object,
  para: Object,
  height: { default: null },
  width: { default: null }
});

const router = useRouter();
const { data, refresh } = useEbHomeDashboard();

const items = computed(() => {
  const e = data.value?.engage || {};
  const likes = Number(e.likes) || 0;
  const bookmarks = Number(e.bookmarks) || 0;
  const views = Number(e.views) || 0;
  const max = Math.max(likes, bookmarks, views, 1);
  return [
    {
      key: 'likes',
      label: '总点赞',
      value: likes,
      bar: Math.round((likes * 100) / max),
      icon: 'fa fa-thumbs-o-up',
      color: '#1a8f62',
      bg: '#e3f5ec'
    },
    {
      key: 'bookmarks',
      label: '总收藏',
      value: bookmarks,
      bar: Math.round((bookmarks * 100) / max),
      icon: 'fa fa-bookmark-o',
      color: '#2b63d6',
      bg: '#e7eefc'
    },
    {
      key: 'views',
      label: '总浏览',
      value: views,
      bar: Math.round((views * 100) / max),
      icon: 'fa fa-eye',
      color: '#c47a12',
      bg: '#f8eedc'
    }
  ];
});

function formatNum(n) {
  const v = Number(n) || 0;
  return v.toLocaleString('zh-CN');
}

function goNote() {
  router.push('/officeman/note');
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

.eb-card__scope {
  font-size: 12px;
  color: #5d6d86;
}

.eb-engage__list {
  margin-top: 14px;
  display: flex;
  flex-direction: column;
  gap: 10px;
  flex: 1;
}

.eb-engage__item {
  display: grid;
  grid-template-columns: auto 1fr auto;
  gap: 12px;
  align-items: center;
  padding: 10px 8px;
  border-radius: 12px;
  cursor: pointer;
  transition: background 0.15s ease;
}

.eb-engage__item:hover {
  background: #f3f6fb;
}

.eb-engage__icon {
  width: 42px;
  height: 42px;
  border-radius: 13px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
}

.eb-engage__label {
  font-size: 14px;
  font-weight: 650;
  color: #12203a;
}

.eb-engage__hint {
  margin-top: 2px;
  font-size: 12px;
  color: #5d6d86;
}

.eb-engage__bar {
  margin-top: 6px;
  height: 5px;
  background: #e8eef6;
  border-radius: 99px;
  overflow: hidden;
}

.eb-engage__bar > i {
  display: block;
  height: 100%;
  border-radius: inherit;
}

.eb-engage__value {
  font-size: 20px;
  font-weight: 750;
  color: #12203a;
}
</style>
