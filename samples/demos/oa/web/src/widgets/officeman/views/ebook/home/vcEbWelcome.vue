<template>
  <div class="eb-welcome" :style="{ minHeight: height ? height + 'px' : undefined }">
    <div class="eb-welcome__hero">
      <div class="eb-welcome__top">
        <div class="eb-welcome__greet">
          <div class="eb-welcome__kicker">创作工作台</div>
          <div class="eb-welcome__hello">{{ greeting }}，{{ userName }}</div>
          <div class="eb-welcome__tagline">本周创作节奏不错</div>
        </div>
        <div class="eb-welcome__actions">
          <el-input
            v-model="keyword"
            class="eb-welcome__search"
            clearable
            placeholder="搜索笔记标题"
            @keyup.enter="goNoteSearch"
          >
            <template #prefix>
              <el-icon><Search /></el-icon>
            </template>
          </el-input>
          <button type="button" class="eb-welcome__icon-btn" title="笔记" @click="go('/officeman/note')">
            <el-icon><Bell /></el-icon>
          </button>
          <button type="button" class="eb-welcome__icon-btn" title="选题池" @click="go('/officeman/topic')">
            <el-icon><Calendar /></el-icon>
          </button>
        </div>
      </div>

      <div class="eb-welcome__body">
        <div class="eb-welcome__summary">
          <div class="eb-welcome__summary-left">
            <div class="eb-welcome__summary-title">总选题数 {{ welcome.topicTotal }}</div>
            <div class="eb-welcome__summary-rows">
              <div class="eb-welcome__summary-row">
                <span class="dot dot--ok"></span>
                进行中 {{ welcome.inProgress }}
              </div>
              <div class="eb-welcome__summary-row">
                <span class="dot dot--pub"></span>
                已发布 {{ welcome.published }}
              </div>
            </div>
          </div>
          <svg class="eb-welcome__ring" viewBox="0 0 120 120" :aria-label="`笔记 ${welcome.noteTotal}`">
            <circle cx="60" cy="60" r="46" fill="none" stroke="rgba(255,255,255,0.16)" stroke-width="10" />
            <circle
              cx="60"
              cy="60"
              r="46"
              fill="none"
              stroke="#8eb6ff"
              stroke-width="10"
              stroke-linecap="round"
              :stroke-dasharray="ringDash"
              transform="rotate(-90 60 60)"
            />
            <text x="60" y="56" text-anchor="middle" fill="#f4f7fc" font-size="12">笔记</text>
            <text x="60" y="76" text-anchor="middle" fill="#fff" font-size="20" font-weight="700">{{ welcome.noteTotal }}</text>
          </svg>
        </div>

        <div class="eb-welcome__side">
          <div class="eb-welcome__date">{{ todayText }}</div>
          <div class="eb-welcome__week-grid">
            <div class="eb-welcome__week-tile">
              <span>本周选题</span>
              <strong>{{ welcome.weekTopicNew }}</strong>
            </div>
            <div class="eb-welcome__week-tile">
              <span>本周素材</span>
              <strong>{{ welcome.weekMatNew }}</strong>
            </div>
            <div class="eb-welcome__week-tile">
              <span>本周笔记</span>
              <strong>{{ welcome.weekNoteNew }}</strong>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, ref } from 'vue';
import { useRouter } from 'vue-router';
import { Bell, Calendar, Search } from '@element-plus/icons-vue';
import { useAuthStore } from '@/store/modules/auth';
import { useEbHomeDashboard } from './useEbHomeDashboard.js';

defineOptions({ name: 'vcEbWelcome' });

defineProps({
  vc: Object,
  cell: Object,
  para: Object,
  height: { default: null },
  width: { default: null }
});

const router = useRouter();
const authStore = useAuthStore();
const { data, refresh } = useEbHomeDashboard();
const keyword = ref('');

const userName = computed(() => authStore.userInfo?.userName || authStore.userInfo?.userAccount || '创作者');

const greeting = computed(() => {
  const h = new Date().getHours();
  if (h < 12) return '早上好';
  if (h < 18) return '下午好';
  return '晚上好';
});

const weekdays = ['星期日', '星期一', '星期二', '星期三', '星期四', '星期五', '星期六'];
const todayText = computed(() => {
  const d = new Date();
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${weekdays[d.getDay()]}`;
});

const welcome = computed(() => data.value?.welcome || {
  topicTotal: 0, inProgress: 0, published: 0, noteTotal: 0,
  weekTopicNew: 0, weekMatNew: 0, weekNoteNew: 0
});

const RING = 2 * Math.PI * 46;
const ringDash = computed(() => {
  const noteTotal = Number(welcome.value.noteTotal) || 0;
  const topicTotal = Math.max(Number(welcome.value.topicTotal) || 0, 1);
  const filled = Math.min(RING, (noteTotal / topicTotal) * RING);
  return `${filled.toFixed(1)} ${RING.toFixed(1)}`;
});

function go(path) {
  router.push(path);
}

function goNoteSearch() {
  const q = keyword.value?.trim();
  router.push({ path: '/officeman/note', query: q ? { keyword: q } : undefined });
}

defineExpose({ refresh });
</script>

<style scoped>
.eb-welcome {
  height: auto;
  box-sizing: border-box;
  padding: 0;
}

.eb-welcome__hero {
  position: relative;
  overflow: hidden;
  height: auto;
  border-radius: 22px;
  padding: 22px 22px 18px;
  background:
    radial-gradient(ellipse 78% 92% at 108% -8%, rgba(255, 250, 240, 0.16), transparent 64%),
    linear-gradient(208deg, rgba(255, 252, 246, 0.08) 0%, transparent 46%),
    linear-gradient(135deg, #1b3f78 0%, #24508f 58%, #2d5ea3 100%);
  box-shadow: 0 16px 36px rgba(20, 46, 88, 0.22);
  color: #f4f7fc;
  box-sizing: border-box;
}

.eb-welcome__hero::before {
  content: '';
  position: absolute;
  top: -28%;
  right: -18%;
  width: 72%;
  height: 118%;
  background: radial-gradient(ellipse at 88% 12%, rgba(255, 252, 246, 0.20) 0%, rgba(255, 244, 226, 0.08) 36%, transparent 70%);
  pointer-events: none;
}

.eb-welcome__hero::after {
  content: '';
  position: absolute;
  inset: 0;
  background: linear-gradient(198deg, rgba(255, 255, 255, 0.07) 0%, rgba(255, 248, 236, 0.03) 28%, transparent 58%);
  pointer-events: none;
}

.eb-welcome__top,
.eb-welcome__body {
  position: relative;
  z-index: 1;
}

.eb-welcome__top {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.eb-welcome__kicker {
  margin-bottom: 6px;
  font-size: 12px;
  line-height: 16px;
  letter-spacing: 0.08em;
  color: rgba(244, 247, 252, 0.72);
}

.eb-welcome__hello {
  font-size: 28px;
  font-weight: 720;
  line-height: 1.2;
  color: #f4f7fc;
}

.eb-welcome__tagline {
  margin-top: 8px;
  color: #d7e4f7;
  font-size: 14px;
  line-height: 18px;
}

.eb-welcome__actions {
  display: flex;
  align-items: center;
  gap: 8px;
}

.eb-welcome__search {
  width: 240px;
}

.eb-welcome__search :deep(.el-input__wrapper) {
  height: 38px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.12);
  box-shadow: none;
  border: 1px solid rgba(255, 255, 255, 0.18);
}

.eb-welcome__search :deep(.el-input__inner) {
  color: #fff;
}

.eb-welcome__search :deep(.el-input__inner::placeholder) {
  color: rgba(255, 255, 255, 0.62);
}

.eb-welcome__search :deep(.el-input__prefix),
.eb-welcome__search :deep(.el-input__suffix),
.eb-welcome__search :deep(.el-icon) {
  color: rgba(255, 255, 255, 0.72);
}

.eb-welcome__icon-btn {
  width: 38px;
  height: 38px;
  border-radius: 50%;
  border: 1px solid rgba(255, 255, 255, 0.2);
  background: rgba(255, 255, 255, 0.12);
  color: #fff;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
}

.eb-welcome__body {
  display: grid;
  grid-template-columns: 1.45fr 0.85fr;
  gap: 12px;
  margin-top: 18px;
}

.eb-welcome__summary,
.eb-welcome__side {
  border-radius: 16px;
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.16);
}

.eb-welcome__summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 18px;
  gap: 12px;
}

.eb-welcome__summary-title {
  font-size: 18px;
  font-weight: 700;
  color: #f4f7fc;
}

.eb-welcome__summary-rows {
  margin-top: 14px;
  display: flex;
  gap: 18px;
  color: #d7e4f7;
  font-size: 13px;
}

.eb-welcome__summary-row {
  display: flex;
  align-items: center;
  gap: 8px;
}

.dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
}

.dot--ok { background: #4fd39a; }
.dot--pub { background: #8eb6ff; }

.eb-welcome__ring {
  width: 108px;
  height: 108px;
  flex: 0 0 108px;
}

.eb-welcome__side {
  padding: 16px 18px;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 14px;
}

.eb-welcome__date {
  font-size: 13px;
  color: #d7e4f7;
}

.eb-welcome__week-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 8px;
}

.eb-welcome__week-tile {
  background: rgba(8, 22, 46, 0.22);
  border-radius: 12px;
  padding: 10px 10px 8px;
}

.eb-welcome__week-tile span {
  display: block;
  font-size: 12px;
  color: #c9d8ee;
}

.eb-welcome__week-tile strong {
  display: block;
  margin-top: 6px;
  font-size: 22px;
  line-height: 1;
  color: #fff;
}

@media (max-width: 900px) {
  .eb-welcome__body {
    grid-template-columns: 1fr;
  }
}
</style>
