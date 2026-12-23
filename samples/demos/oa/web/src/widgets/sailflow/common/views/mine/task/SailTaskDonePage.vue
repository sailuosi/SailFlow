<template>
  <formcard title="" width="" flex stretch class="sf-done-shell">
    <div class="sf-done-body">
      <div class="sf-done-head">
        <div class="sf-done-head__title">
          <h2>我的已办</h2>
          <p>查看和管理我已办理的流程任务</p>
        </div>
        <div class="sf-done-head__tools">
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索标题、单号、申请人等"
            class="sf-done-search"
            @keyup.enter="reload"
            @clear="reload"
          >
            <template #prefix>
              <el-icon><Search /></el-icon>
            </template>
          </el-input>
          <el-button type="primary" :loading="loading" @click="reload">搜索</el-button>
          <el-popover v-model:visible="filterOpen" placement="bottom-end" :width="320" trigger="click">
            <template #reference>
              <el-button :type="hasExtraFilter ? 'primary' : 'default'" plain>
                <el-icon><Filter /></el-icon>
                筛选
              </el-button>
            </template>
            <div class="sf-done-filter">
              <div class="sf-done-filter__item">
                <div class="sf-done-filter__label">流程名称</div>
                <el-input v-model="processName" clearable placeholder="按流程名称筛选" />
              </div>
              <div class="sf-done-filter__item">
                <div class="sf-done-filter__label">完成时间</div>
                <el-date-picker
                  v-model="dateRange"
                  type="daterange"
                  unlink-panels
                  range-separator="至"
                  start-placeholder="开始日期"
                  end-placeholder="结束日期"
                  value-format="YYYY-MM-DD"
                  style="width: 100%"
                />
              </div>
              <div class="sf-done-filter__actions">
                <el-button @click="resetExtraFilter">重置</el-button>
                <el-button type="primary" @click="applyExtraFilter">确定</el-button>
              </div>
            </div>
          </el-popover>
          <el-button :loading="loading" @click="reload">
            <el-icon><Refresh /></el-icon>
            刷新
          </el-button>
          <el-dropdown trigger="click" @command="onBatchCommand">
            <el-button>
              批量操作
              <el-icon class="el-icon--right"><ArrowDown /></el-icon>
            </el-button>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item command="export">导出当前页</el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </div>
      </div>

      <div class="sf-done-stats">
        <button
          v-for="item in statItems"
          :key="item.key"
          type="button"
          class="sf-done-stat"
          :class="[item.tone, { 'is-active': doneFilter === item.filter }]"
          @click="onStatClick(item)"
        >
          <div class="sf-done-stat__icon">
            <el-icon><component :is="item.icon" /></el-icon>
          </div>
          <div class="sf-done-stat__main">
            <div class="sf-done-stat__label">{{ item.label }}</div>
            <div class="sf-done-stat__num">{{ item.value }}</div>
            <div class="sf-done-stat__hint">{{ item.hint }}</div>
          </div>
        </button>
      </div>

      <div class="sf-done-chips">
        <button
          v-for="chip in chipItems"
          :key="chip.filter"
          type="button"
          class="sf-done-chip"
          :class="{ 'is-active': doneFilter === chip.filter }"
          @click="onChipClick(chip.filter)"
        >
          {{ chip.label }} ({{ chip.value }})
        </button>
      </div>

      <flexpan :flex="true" height="100%">
        <template #default="p">
          <vclist
            ref="listRef"
            class="sf-done-list"
            :list="mlist"
            :total="total"
            :para="queryParams"
            :height="p.height"
            :flex="true"
            query
            :orderCol="listFace === 'table'"
            :stripe="true"
            empty-text="暂无已办"
            v-loading="loading"
            v-model:face="listFace"
            faceKey="SailTaskDonePage"
            @query="getlist"
          >
            <template #card="{ list }">
              <div v-if="!list?.length" class="sf-done-empty">暂无已办</div>
              <div v-else class="sf-done-cards">
                <article
                  v-for="(row, idx) in list"
                  :key="rowKey(row, idx)"
                  class="sf-done-card"
                  @click="goDetail(row)"
                >
                  <div class="sf-done-card__icon">
                    <el-icon><Document /></el-icon>
                  </div>
                  <div class="sf-done-card__body">
                    <div class="sf-done-card__top">
                      <div class="sf-done-card__title">{{ titleOf(row) }}</div>
                      <span class="sf-done-card__status" :class="statusClass(row)">
                        {{ statusLabel(row) }}
                      </span>
                    </div>
                    <div class="sf-done-card__sub">{{ categoryLabel(row) }}</div>
                    <div class="sf-done-card__grid">
                      <div class="sf-done-card__cell">
                        <div class="sf-done-card__k">任务编号</div>
                        <div class="sf-done-card__v">{{ bizNo(row) || '-' }}</div>
                      </div>
                      <div class="sf-done-card__cell">
                        <div class="sf-done-card__k">发起人</div>
                        <div class="sf-done-card__v">{{ starterName(row) }}</div>
                        <div v-if="starterDept(row)" class="sf-done-card__s">{{ starterDept(row) }}</div>
                      </div>
                      <div class="sf-done-card__cell">
                        <div class="sf-done-card__k">办结说明</div>
                        <div class="sf-done-card__v">{{ endText(row) }}</div>
                        <div class="sf-done-card__s">{{ field(row, 'ActivityName', 'activityName') || '自行办结' }}</div>
                      </div>
                      <div class="sf-done-card__cell">
                        <div class="sf-done-card__k">完成时间</div>
                        <div class="sf-done-card__v">{{ formatTime(row?.CompletedAt ?? row?.completedAt) }}</div>
                      </div>
                    </div>
                  </div>
                  <div class="sf-done-card__action" @click.stop>
                    <el-button plain type="primary" @click="goDetail(row)">查看</el-button>
                  </div>
                </article>
              </div>
            </template>

            <vccol field="op" caption="操作" width="80px" type="text" disabled align="center" headerAlign="center">
              <template #default="{ row }">
                <el-link type="primary" @click="goDetail(row)">查看</el-link>
              </template>
            </vccol>
            <vccol field="Title" caption="标题" min-width="160px" type="text" align="left" headerAlign="left">
              <template #default="{ row }">
                {{ titleOf(row) }}
              </template>
            </vccol>
            <vccol field="ActivityName" caption="节点" min-width="120px" type="text" align="left" headerAlign="left" />
            <vccol field="StarterDisplayName" caption="发起人" width="120px" type="text" disabled align="left" headerAlign="left">
              <template #default="{ row }">
                <div>{{ starterName(row) }}</div>
                <div v-if="starterDept(row)" class="sf-person-dept">{{ starterDept(row) }}</div>
              </template>
            </vccol>
            <vccol field="BizPK" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left">
              <template #default="{ row }">
                {{ bizNo(row) || '-' }}
              </template>
            </vccol>
            <vccol field="EndText" caption="办结说明" min-width="120px" type="text" align="left" headerAlign="left" />
            <vccol field="ProcessStateLabel" caption="流程状态" width="100px" type="text" disabled align="center" headerAlign="center">
              <template #default="{ row }">
                {{ statusLabel(row) }}
              </template>
            </vccol>
            <vccol field="CompletedAt" caption="完成时间" width="168px" type="datetime" align="left" headerAlign="left" />
          </vclist>
        </template>
      </flexpan>
    </div>
  </formcard>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import {
  ArrowDown,
  CircleCheck,
  Clock,
  Document,
  Filter,
  Refresh,
  Search,
  Warning
} from '@element-plus/icons-vue';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import { querySailDoneList, querySailDoneSummary } from '@sail/api/workbench';
import { openSailTask } from '@sail/form-bind/openSailTask';
import { personDept, personName } from '@sail/utils/personDisplay';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailTaskDonePage' });

function starterName(row) {
  return personName(row, 'StarterDisplayName', 'CreatedUserName');
}
function starterDept(row) {
  return personDept(row, 'StarterDeptName');
}
function field(row, ...keys) {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '';
}
function titleOf(row) {
  return field(row, 'Title', 'title', 'ProcessName', 'processName', 'BizChannel', 'bizChannel') || '-';
}
function categoryLabel(row) {
  return field(row, 'ProcessName', 'processName', 'BizChannel', 'bizChannel') || '流程申请';
}
function bizNo(row) {
  return field(row, 'BizCode', 'bizCode', 'BizPK', 'bizPK');
}
function endText(row) {
  return field(row, 'EndText', 'endText') || field(row, 'ActivityName', 'activityName') || '-';
}
function rowKey(row, idx) {
  return field(row, 'TaskId', 'taskId', 'Id', 'id') || String(idx);
}
function processState(row) {
  const n = Number(row?.ProcessState ?? row?.processState);
  return Number.isFinite(n) ? n : null;
}
function statusLabel(row) {
  const labeled = field(row, 'ProcessStateLabel', 'processStateLabel');
  if (labeled) {
    if (labeled === '运行中' || labeled === '已挂起') return labeled === '已挂起' ? '已挂起' : '处理中';
    return labeled;
  }
  const st = processState(row);
  if (st === 2) return '处理中';
  if (st === 5) return '已挂起';
  if (st === 4) return '已完成';
  if (st === 6) return '已取消';
  if (st === 7) return '已作废';
  if (st === 8) return '已终止';
  return '已完成';
}
function statusClass(row) {
  const st = processState(row);
  if (st === 2) return 'is-run';
  if (st === 5) return 'is-hold';
  if (st === 6 || st === 7 || st === 8) return 'is-stop';
  return 'is-ok';
}
function formatTime(v) {
  if (v == null || v === '') return '-';
  return String(v).replace('T', ' ').slice(0, 19);
}

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const processName = ref('');
const dateRange = ref(null);
const filterOpen = ref(false);
const doneFilter = ref('all');
const listFace = ref('card');
const queryParams = ref({ pageSize: 20, pageNum: 1 });
const summary = ref({
  total: 0,
  monthDone: 0,
  processing: 0,
  overdue: 0,
  completed: 0
});

const hasExtraFilter = computed(() => {
  return !!(processName.value || (Array.isArray(dateRange.value) && dateRange.value.length === 2));
});

const statItems = computed(() => [
  {
    key: 'all',
    filter: 'all',
    tone: 's-total',
    icon: Document,
    value: summary.value.total,
    label: '全部已办',
    hint: '累计已办理'
  },
  {
    key: 'month',
    filter: 'month',
    tone: 's-ok',
    icon: CircleCheck,
    value: summary.value.monthDone,
    label: '本月完成',
    hint: '本月已办结'
  },
  {
    key: 'processing',
    filter: 'processing',
    tone: 's-warn',
    icon: Clock,
    value: summary.value.processing,
    label: '待处理',
    hint: '当前待处理'
  },
  {
    key: 'overdue',
    filter: 'overdue',
    tone: 's-late',
    icon: Warning,
    value: summary.value.overdue,
    label: '已逾期',
    hint: '已逾期任务'
  }
]);

const chipItems = computed(() => [
  { filter: 'all', label: '全部', value: summary.value.total },
  { filter: 'completed', label: '已完成', value: summary.value.completed },
  { filter: 'processing', label: '处理中', value: summary.value.processing },
  { filter: 'overdue', label: '已逾期', value: summary.value.overdue }
]);

function queryPayload() {
  const range = Array.isArray(dateRange.value) ? dateRange.value : [];
  return {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: true,
    doneFilter: doneFilter.value,
    processName: processName.value || undefined,
    completedFrom: range[0] || undefined,
    completedTo: range[1] || undefined
  };
}

function readSummary(res) {
  const packed = unpackSailResult(res);
  const raw = packed.entity && typeof packed.entity === 'object' ? packed.entity : res || {};
  return {
    total: Number(raw.total ?? raw.Total ?? 0),
    monthDone: Number(raw.monthDone ?? raw.MonthDone ?? 0),
    processing: Number(raw.processing ?? raw.Processing ?? 0),
    overdue: Number(raw.overdue ?? raw.Overdue ?? 0),
    completed: Number(raw.completed ?? raw.Completed ?? 0)
  };
}

const loadSummary = () => {
  querySailDoneSummary(queryPayload())
    .then(res => {
      summary.value = readSummary(res);
    })
    .catch(() => {
      summary.value = { total: 0, monthDone: 0, processing: 0, overdue: 0, completed: 0 };
    });
};

const getlist = () => {
  loading.value = true;
  querySailDoneList(queryPayload())
    .then(res => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
    })
    .catch(err => {
      mlist.value = [];
      total.value = 0;
      window.$message?.error?.(err?.message || String(err));
    })
    .finally(() => {
      loading.value = false;
    });
};

function reload() {
  queryParams.value.pageNum = 1;
  loadSummary();
  getlist();
}

function onStatClick(item) {
  doneFilter.value = item.filter || 'all';
  reload();
}

function onChipClick(filter) {
  doneFilter.value = filter || 'all';
  reload();
}

function applyExtraFilter() {
  filterOpen.value = false;
  reload();
}

function resetExtraFilter() {
  processName.value = '';
  dateRange.value = null;
  filterOpen.value = false;
  reload();
}

function csvCell(v) {
  const s = String(v ?? '').replace(/"/g, '""');
  return `"${s}"`;
}

function onBatchCommand(cmd) {
  if (cmd !== 'export') return;
  if (!mlist.value.length) {
    window.$message?.warning?.('当前没有可导出的已办');
    return;
  }
  const header = ['标题', '流程', '节点', '发起人', '部门', '业务单号', '办结说明', '流程状态', '完成时间'];
  const lines = [header.map(csvCell).join(',')];
  for (const row of mlist.value) {
    lines.push([
      titleOf(row),
      categoryLabel(row),
      field(row, 'ActivityName', 'activityName'),
      starterName(row),
      starterDept(row),
      bizNo(row),
      endText(row),
      statusLabel(row),
      formatTime(row?.CompletedAt ?? row?.completedAt)
    ].map(csvCell).join(','));
  }
  const blob = new Blob(['\uFEFF' + lines.join('\n')], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `我的已办-${new Date().toISOString().slice(0, 10)}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}

async function goDetail(row) {
  try {
    await openSailTask(router, row);
  } catch (e) {
    window.$message?.error?.(e?.message || String(e));
  }
}

onMounted(() => {
  loadSummary();
  getlist();
});
</script>

<style scoped>
.sf-person-dept {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.2;
}
.sf-done-shell :deep(.fc-head),
.sf-done-shell :deep(.fc-head .head-tt::before) {
  display: none;
}
.sf-done-shell :deep(.fc-body) {
  padding-top: 16px;
}
.sf-done-body {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
}
.sf-done-body :deep(.flexpan) {
  flex: 1 1 0;
  min-height: 0;
}
.sf-done-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 16px;
  flex: 0 0 auto;
}
.sf-done-head__title h2 {
  margin: 0;
  font-size: 22px;
  line-height: 1.3;
  color: #1f2a44;
  position: relative;
  padding-left: 12px;
}
.sf-done-head__title h2::before {
  content: "";
  position: absolute;
  left: 0;
  top: 4px;
  width: 4px;
  height: 20px;
  border-radius: 2px;
  background: var(--el-color-primary);
}
.sf-done-head__title p {
  margin: 4px 0 0 12px;
  font-size: 13px;
  color: #8b93a7;
}
.sf-done-head__tools {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  justify-content: flex-end;
}
.sf-done-search {
  width: 260px;
}
.sf-done-filter__item + .sf-done-filter__item {
  margin-top: 12px;
}
.sf-done-filter__label {
  margin-bottom: 6px;
  font-size: 13px;
  color: #6b7284;
}
.sf-done-filter__actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 14px;
}
.sf-done-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
  margin-bottom: 14px;
  flex: 0 0 auto;
}
.sf-done-stat {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  text-align: left;
  border: 1px solid transparent;
  border-radius: 14px;
  padding: 14px 16px;
  cursor: pointer;
  transition: transform 0.2s ease, box-shadow 0.2s ease, border-color 0.2s ease;
}
.sf-done-stat:hover,
.sf-done-stat.is-active {
  transform: translateY(-2px);
  box-shadow: 0 10px 26px rgba(28, 33, 48, 0.08);
}
.sf-done-stat.s-total { background: #eef4ff; }
.sf-done-stat.s-ok { background: #eaf8f0; }
.sf-done-stat.s-warn { background: #fff4e8; }
.sf-done-stat.s-late { background: #f4eeff; }
.sf-done-stat.s-total.is-active { border-color: #8eb0ff; }
.sf-done-stat.s-ok.is-active { border-color: #7dcea0; }
.sf-done-stat.s-warn.is-active { border-color: #f0b36a; }
.sf-done-stat.s-late.is-active { border-color: #c3a6f0; }
.sf-done-stat__icon {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex: 0 0 auto;
  font-size: 18px;
}
.sf-done-stat.s-total .sf-done-stat__icon { background: #dce8ff; color: #3b6cff; }
.sf-done-stat.s-ok .sf-done-stat__icon { background: #d4f3e2; color: #22a35a; }
.sf-done-stat.s-warn .sf-done-stat__icon { background: #ffe4c7; color: #e0891a; }
.sf-done-stat.s-late .sf-done-stat__icon { background: #e6d8fb; color: #8a5cf6; }
.sf-done-stat__label {
  font-size: 13px;
  color: #5d6780;
}
.sf-done-stat__num {
  margin-top: 2px;
  font-size: 26px;
  font-weight: 700;
  line-height: 1.2;
}
.sf-done-stat.s-total .sf-done-stat__num { color: #2f62f0; }
.sf-done-stat.s-ok .sf-done-stat__num { color: #1f9d55; }
.sf-done-stat.s-warn .sf-done-stat__num { color: #d67b12; }
.sf-done-stat.s-late .sf-done-stat__num { color: #7c4ee0; }
.sf-done-stat__hint {
  margin-top: 2px;
  font-size: 12px;
  color: #9aa2b1;
}
.sf-done-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 12px;
  flex: 0 0 auto;
}
.sf-done-chip {
  border: 0;
  background: #f3f5f9;
  color: #5d6780;
  border-radius: 999px;
  padding: 6px 12px;
  font-size: 13px;
  cursor: pointer;
}
.sf-done-chip.is-active {
  background: var(--el-color-primary);
  color: #fff;
}
.sf-done-list :deep(.query-bar) {
  display: none;
}
.sf-done-empty {
  padding: 48px 0;
  text-align: center;
  color: #9aa2b1;
}
.sf-done-cards {
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 2px 2px 12px;
}
.sf-done-card {
  display: flex;
  align-items: stretch;
  gap: 14px;
  background: #fff;
  border: 1px solid #e6e9f2;
  border-radius: 14px;
  padding: 16px 18px;
  box-shadow: 0 1px 3px rgba(28, 33, 48, 0.05);
  cursor: pointer;
  transition: transform 0.2s ease, box-shadow 0.2s ease, border-color 0.2s ease;
}
.sf-done-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 10px 26px rgba(28, 33, 48, 0.08);
  border-color: #d5dcf0;
}
.sf-done-card__icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: #eef4ff;
  color: #3b6cff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 20px;
  flex: 0 0 auto;
}
.sf-done-card__body {
  flex: 1 1 auto;
  min-width: 0;
}
.sf-done-card__top {
  display: flex;
  align-items: center;
  gap: 10px;
}
.sf-done-card__title {
  font-size: 16px;
  font-weight: 700;
  color: #1f2a44;
}
.sf-done-card__status {
  margin-left: auto;
  font-size: 12px;
  padding: 2px 8px;
  border-radius: 999px;
  background: #eaf8f0;
  color: #1f9d55;
}
.sf-done-card__status.is-run { background: #fff4e8; color: #d67b12; }
.sf-done-card__status.is-hold { background: #eef2f7; color: #6b7284; }
.sf-done-card__status.is-stop { background: #fdecec; color: #d14343; }
.sf-done-card__sub {
  margin-top: 4px;
  font-size: 12px;
  color: #9aa2b1;
}
.sf-done-card__grid {
  display: grid;
  grid-template-columns: 1.3fr 1fr 1fr 1.1fr;
  gap: 12px 18px;
  margin-top: 12px;
}
.sf-done-card__k {
  font-size: 12px;
  color: #9aa2b1;
}
.sf-done-card__v {
  margin-top: 2px;
  font-size: 13px;
  color: #30384d;
  word-break: break-all;
}
.sf-done-card__s {
  margin-top: 2px;
  font-size: 12px;
  color: #9aa2b1;
}
.sf-done-card__action {
  display: flex;
  align-items: center;
  flex: 0 0 auto;
}
@media (max-width: 980px) {
  .sf-done-head {
    flex-direction: column;
  }
  .sf-done-stats {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .sf-done-card__grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
@media (max-width: 640px) {
  .sf-done-stats,
  .sf-done-card__grid {
    grid-template-columns: 1fr;
  }
  .sf-done-search {
    width: 100%;
  }
}
</style>
