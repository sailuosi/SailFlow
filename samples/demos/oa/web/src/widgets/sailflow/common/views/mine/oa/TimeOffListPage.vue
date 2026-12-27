<template>
  <formcard title="请假申请" width="" flex stretch>
    <template #toolbar>
      <div class="sf-toff-toolbar">
        <el-button @click="router.push('/sail/task-todo')">待办</el-button>
        <el-button type="primary" @click="router.push(TIMEOFF_CREATE_PATH)">新建请假</el-button>
        <el-button :loading="loading" @click="load">刷新</el-button>
      </div>
    </template>

    <div class="sf-toff">
      <OrgTreeSidePane
        storage-key="sail-timeoff"
        title="请假筛选"
        :default-expanded="true"
        :default-width="240"
      >
        <div class="sf-toff-side">
          <div>
            <div class="sf-toff-side__label">单据状态</div>
            <button
              v-for="item in statusFilters"
              :key="item.code"
              type="button"
              class="sf-toff-side__item"
              :class="{ 'is-active': statusFilter === item.code }"
              @click="statusFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-toff-side__label">请假类型</div>
            <button
              v-for="item in kindFilters"
              :key="item.code"
              type="button"
              class="sf-toff-side__item"
              :class="{ 'is-active': kindFilter === item.code }"
              @click="kindFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <p class="sf-toff-note">先存草稿再提交。草稿或驳回可再发起，审批中不可重复发起。</p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-toff-main">
        <div class="sf-toff-hero">
          <div>
            <strong>这次请几天假？</strong>
            <p>草稿可改可再提交。通过、驳回和撤销都留在这张列表里。</p>
          </div>
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索事由、单号、申请人"
            class="sf-toff-search"
          />
        </div>

        <div class="sf-toff-stats">
          <div class="sf-toff-stat"><span>全部</span><b>{{ rows.length }}</b></div>
          <div class="sf-toff-stat"><span>草稿</span><b>{{ countStatus(0) }}</b></div>
          <div class="sf-toff-stat"><span>审批中</span><b>{{ countStatus(10) }}</b></div>
          <div class="sf-toff-stat"><span>已通过</span><b>{{ countStatus(20) }}</b></div>
        </div>

        <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-toff-alert" />

        <div v-loading="loading" class="sf-toff-list">
          <article v-for="row in filtered" :key="String(row.ToffId)" class="sf-toff-card">
            <div class="sf-toff-card__icon" :class="'is-kind-' + Number(row.LeaveKind || 0)">
              {{ kindGlyph(row.LeaveKind) }}
            </div>
            <div class="sf-toff-card__body">
              <div class="sf-toff-card__title">{{ row.Excuse || '未填事由' }}</div>
              <div class="sf-toff-card__sub">
                <span class="sf-toff-card__meta">
                  <span class="sf-toff-card__label">类型：</span>
                  <span class="sf-toff-card__value">{{ timeOffKindLabel(row.LeaveKind) }}</span>
                </span>
                <span class="sf-toff-card__meta">
                  <span class="sf-toff-card__label">天数：</span>
                  <span class="sf-toff-card__value">{{ row.SpanDays ?? '-' }}</span>
                </span>
                <span class="sf-toff-card__meta">
                  <span class="sf-toff-card__label">申请人：</span>
                  <span class="sf-toff-card__value">{{ row.ApplicantName || '-' }}</span>
                </span>
              </div>
              <div class="sf-toff-card__foot">
                <span class="sf-toff-card__meta">
                  <span class="sf-toff-card__label">起止：</span>
                  <span class="sf-toff-card__value">{{ rangeText(row) }}</span>
                </span>
                <span class="sf-toff-card__meta">
                  <span class="sf-toff-card__label">流程进度：</span>
                  <span class="sf-toff-card__value">{{ row.FlowProgress || '-' }}</span>
                </span>
                <span class="sf-toff-card__meta">
                  <span class="sf-toff-card__label">申请时间：</span>
                  <span class="sf-toff-card__value">{{ fmtTime(row.AppliedAt) || '-' }}</span>
                </span>
              </div>
              <div class="sf-toff-card__id">
                <span class="sf-toff-card__label">单号：</span>
                <span class="sf-toff-card__value">{{ row.ToffId }}</span>
                <span class="sf-toff-tag" :class="'is-' + statusKey(row.DocStatus)">{{ docStatusLabel(row.DocStatus) }}</span>
              </div>
            </div>
            <div class="sf-toff-card__ops">
              <el-button type="primary" class="sf-toff-card__main" @click="goDetail(row)">详情</el-button>
              <div class="sf-toff-card__links">
                <button
                  v-if="canSubmitBill(row)"
                  type="button"
                  class="sf-toff-card__link"
                  @click="submitRow(row)"
                >
                  提交
                </button>
                <button
                  v-if="row.ProcInstId"
                  type="button"
                  class="sf-toff-card__link"
                  @click="goFlow(row)"
                >
                  流程
                </button>
              </div>
            </div>
          </article>
          <el-empty
            v-if="!loading && !filtered.length"
            :description="rows.length ? '没有符合条件的请假单' : '暂无请假单'"
            :image-size="72"
          />
        </div>
      </div>
    </div>

    <BizStartDialog
      v-model="startVisible"
      biz-key="TimeOff"
      :biz-pk="startId"
      :conditions="startConditions"
      :after-start="afterTimeOffStartBind"
      @done="onStartDone"
    />
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import { asRows, docStatusLabel, fmtTime, sailFail } from '@sail/api/bizDoc';
import { listTimeOff, TIMEOFF_CREATE_PATH, TIMEOFF_DETAIL_PATH, timeOffKindLabel, type TimeOffRow } from '@sail/api/timeOff';
import { afterTimeOffStartBind, canSubmitBill } from '@sail/api/bizStart';
import { unpackSailResult } from '@sail/utils/sailResult';
import BizStartDialog from '@sail/components/start/BizStartDialog.vue';

defineOptions({ name: 'TimeOffListPage' });

const router = useRouter();
const loading = ref(false);
const err = ref('');
const rows = ref<TimeOffRow[]>([]);
const keyword = ref('');
const statusFilter = ref('all');
const kindFilter = ref('all');
const startVisible = ref(false);
const startId = ref('');
const startConditions = ref<Record<string, string>>({ span_days: '1' });

function countStatus(status: number) {
  return rows.value.filter(r => Number(r.DocStatus) === status).length;
}

const statusFilters = computed(() => [
  { code: 'all', name: '全部', count: rows.value.length },
  { code: '0', name: '草稿', count: countStatus(0) },
  { code: '10', name: '审批中', count: countStatus(10) },
  { code: '20', name: '已通过', count: countStatus(20) },
  { code: '30', name: '已驳回', count: countStatus(30) },
  { code: '40', name: '已撤销', count: countStatus(40) }
]);

const kindFilters = computed(() => {
  const counts = { 1: 0, 2: 0, 3: 0 };
  for (const row of rows.value) {
    const k = Number(row.LeaveKind) as 1 | 2 | 3;
    if (k === 1 || k === 2 || k === 3) counts[k] += 1;
  }
  return [
    { code: 'all', name: '全部类型', count: rows.value.length },
    { code: '1', name: '病假', count: counts[1] },
    { code: '2', name: '事假', count: counts[2] },
    { code: '3', name: '婚假', count: counts[3] }
  ];
});

const filtered = computed(() => {
  const kw = keyword.value.trim().toLowerCase();
  return rows.value.filter(row => {
    if (statusFilter.value !== 'all' && String(Number(row.DocStatus)) !== statusFilter.value) return false;
    if (kindFilter.value !== 'all' && String(Number(row.LeaveKind)) !== kindFilter.value) return false;
    if (!kw) return true;
    const blob = [row.Excuse, row.ToffId, row.ApplicantName, row.FlowProgress, timeOffKindLabel(row.LeaveKind)]
      .join(' ')
      .toLowerCase();
    return blob.includes(kw);
  });
});

function kindGlyph(kind?: number) {
  return ({ 1: '病', 2: '事', 3: '婚' } as Record<number, string>)[Number(kind)] || '假';
}

function statusKey(status?: number) {
  return ({ 0: 'draft', 10: 'running', 20: 'ok', 30: 'reject', 40: 'abort' } as Record<number, string>)[Number(status)] || 'draft';
}

function rangeText(row: TimeOffRow) {
  const a = fmtTime(row.BeginAt);
  const b = fmtTime(row.FinishAt);
  if (!a && !b) return '-';
  return `${a || '—'} 至 ${b || '—'}`;
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listTimeOff();
    const packed = unpackSailResult<TimeOffRow[]>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      rows.value = [];
      return;
    }
    rows.value = asRows<TimeOffRow>(packed.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    rows.value = [];
  } finally {
    loading.value = false;
  }
}

function goDetail(row: TimeOffRow) {
  router.push({ path: TIMEOFF_DETAIL_PATH, query: { id: String(row.ToffId || '') } });
}

function goFlow(row: TimeOffRow) {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(row.ProcInstId) } });
}

function submitRow(row: TimeOffRow) {
  if (!row.ToffId) return;
  if (!canSubmitBill(row)) {
    err.value = '请假已发起审批，不能再次发起';
    return;
  }
  startId.value = String(row.ToffId);
  startConditions.value = { span_days: String(row.SpanDays ?? 1) };
  startVisible.value = true;
}

function onStartDone() {
  load();
}

onMounted(load);
</script>

<style scoped>
.sf-toff-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-toff {
  display: flex;
  min-height: 0;
  flex: 1;
  height: 100%;
}
.sf-toff-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  overflow: auto;
}
.sf-toff-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-toff-side__item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  margin-top: 4px;
  padding: 8px 10px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-regular);
  cursor: pointer;
  font-size: 13px;
  text-align: left;
}
.sf-toff-side__item em {
  font-style: normal;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-toff-side__item.is-active {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-weight: 600;
}
.sf-toff-note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.55;
}
.sf-toff-main {
  flex: 1;
  min-width: 0;
  min-height: 0;
  padding: 0 4px 12px 12px;
  overflow: auto;
}
.sf-toff-hero {
  display: grid;
  grid-template-columns: minmax(0, 1.2fr) minmax(220px, 280px);
  gap: 12px;
  align-items: center;
  margin-bottom: 14px;
  padding: 16px 18px;
  border-radius: 12px;
  background: linear-gradient(120deg, var(--oa-accent), var(--oa-accent-2) 58%, var(--oa-accent-2));
  color: #fff;
}
.sf-toff-hero p {
  margin: 6px 0 0;
  color: rgba(255, 255, 255, 0.78);
  font-size: 13px;
}
.sf-toff-search { width: 100%; }
.sf-toff-hero :deep(.el-input__wrapper) {
  background: #fff;
  box-shadow: none;
}
.sf-toff-hero :deep(.el-input__inner) {
  color: var(--el-text-color-primary);
}
.sf-toff-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 10px;
  margin-bottom: 14px;
}
.sf-toff-stat {
  padding: 12px 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-blank);
}
.sf-toff-stat span {
  display: block;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-toff-stat b {
  display: block;
  margin-top: 4px;
  font-size: 22px;
}
.sf-toff-alert { margin-bottom: 12px; }
.sf-toff-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
  min-height: 120px;
}
.sf-toff-card {
  display: grid;
  grid-template-columns: 42px minmax(0, 1fr) auto;
  gap: 12px;
  align-items: start;
  padding: 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}
.sf-toff-card__icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
  background: #2f6fed;
}
.sf-toff-card__icon.is-kind-1 { background: #b86a12; }
.sf-toff-card__icon.is-kind-2 { background: #2f6fed; }
.sf-toff-card__icon.is-kind-3 { background: #b4234a; }
.sf-toff-card__title {
  font-size: 15px;
  font-weight: 600;
  line-height: 1.45;
}
.sf-toff-card__sub,
.sf-toff-card__foot,
.sf-toff-card__id {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 8px;
  font-size: 12px;
}
.sf-toff-card__label { color: var(--el-text-color-secondary); }
.sf-toff-card__value { color: #666; }
.sf-toff-tag {
  padding: 2px 7px;
  border-radius: 999px;
  font-size: 11px;
}
.sf-toff-tag.is-draft { background: #eef1f5; color: #7b8798; }
.sf-toff-tag.is-running { background: #fff3e2; color: #b86a12; }
.sf-toff-tag.is-ok { background: #e5f5f1; color: #0f7a6c; }
.sf-toff-tag.is-reject { background: #fdecef; color: #b4234a; }
.sf-toff-tag.is-abort { background: #e8f0ff; color: var(--oa-accent); }
.sf-toff-card__ops {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  gap: 8px;
  min-width: 88px;
}
.sf-toff-card__main { width: 88px; }
.sf-toff-card__links {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 2px;
}
.sf-toff-card__link {
  border: 0;
  background: transparent;
  color: var(--el-color-primary);
  cursor: pointer;
  font-size: 12px;
  padding: 0;
}
@media (max-width: 900px) {
  .sf-toff-hero,
  .sf-toff-stats,
  .sf-toff-card {
    grid-template-columns: 1fr;
  }
  .sf-toff-card__ops { align-items: flex-start; }
  .sf-toff-card__links { align-items: flex-start; flex-direction: row; gap: 10px; }
}
</style>
