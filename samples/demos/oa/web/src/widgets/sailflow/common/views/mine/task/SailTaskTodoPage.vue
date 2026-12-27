<template>
  <formcard title="我的待办" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button type="primary" @click="router.push('/sail/process-create')">发起流程</el-button>
      </div>
    </template>

    <div class="sf-todo-layout">
      <OrgTreeSidePane storage-key="sail-todo" title="流程分类" :default-expanded="true" :default-width="260">
        <el-input
          v-model="treeKeyword"
          clearable
          placeholder="搜索分类或流程"
          class="sf-todo-tree-search"
        />
        <button
          type="button"
          class="sf-todo-tree-all"
          :class="{ 'is-active': !selectedCategory && !selectedProcessId }"
          @click="selectAll"
        >
          <span>全部</span>
          <em>{{ treeTotal }}</em>
        </button>
        <div v-if="!filteredTree.length" class="sf-todo-tree-empty">暂无分类</div>
        <div v-for="cat in filteredTree" :key="cat.code || '__none__'" class="sf-todo-tree-cat">
          <button
            type="button"
            class="sf-todo-tree-node"
            :class="{ 'is-active': selectedCategory === cat.code && !selectedProcessId }"
            @click="selectCategory(cat.code)"
          >
            <span class="sf-todo-tree-node__name">{{ cat.name }}</span>
            <em>{{ cat.count }}</em>
          </button>
          <button
            v-for="proc in cat.processes"
            :key="proc.processId"
            type="button"
            class="sf-todo-tree-node is-child"
            :class="{ 'is-active': selectedProcessId === proc.processId }"
            @click="selectProcess(cat.code, proc.processId)"
          >
            <span class="sf-todo-tree-node__name">{{ proc.processName }}</span>
            <em>{{ proc.count }}</em>
          </button>
        </div>
      </OrgTreeSidePane>

      <div class="sf-todo-main">
        <div class="sf-todo-toolbar">
          <el-checkbox
            :model-value="allChecked"
            :indeterminate="someChecked && !allChecked"
            @change="toggleAll"
          >
            全选
          </el-checkbox>
          <el-button @click="onBatch">批处理</el-button>
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索标题、流程、发起人"
            class="sf-todo-search"
            @keyup.enter="reloadList"
            @clear="reloadList"
          />
          <el-button :loading="loading" @click="reloadList">查询</el-button>
        </div>

        <div v-loading="loading" class="sf-todo-list">
          <div v-if="!mlist.length" class="sf-todo-empty">暂无待办</div>
          <article
            v-for="(row, idx) in mlist"
            :key="rowKey(row, idx)"
            class="sf-todo-card"
          >
            <span class="sf-todo-card__check">
              <el-checkbox
                :model-value="isChecked(row)"
                @change="(val: boolean | string | number) => toggleOne(row, Boolean(val))"
              />
            </span>
            <div class="sf-todo-card__body">
              <div class="sf-todo-card__title">
                <span v-if="hurryOf(row) > 0" class="sf-todo-card__hurry">【{{ hurryLabel(hurryOf(row)) }}】</span>
                <span class="sf-todo-card__title-text">{{ titleOf(row) }}</span>
                <SailStayDuration :time="stayAt(row)" />
              </div>
              <div class="sf-todo-card__sub">
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">类型：</span>
                  <span class="sf-todo-card__value">{{ processNameOf(row) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">发起单位：</span>
                  <span class="sf-todo-card__value">{{ startUnitOf(row) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">发起人：</span>
                  <span class="sf-todo-card__value">{{ starterName(row) }}</span>
                </span>
              </div>
              <div class="sf-todo-card__foot">
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">当前节点：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'ActivityName', 'activityName') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">发起时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'ProcessStartedAt', 'processStartedAt', 'CreatedDateTime') }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">最近办理时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'LastHandledAt', 'lastHandledAt', 'SendAt', 'sendAt') }}</span>
                </span>
              </div>
            </div>
            <div class="sf-todo-card__ops">
              <el-button type="primary" class="sf-todo-card__main" @click="goHandle(row)">办理</el-button>
              <div class="sf-todo-card__links">
                <button type="button" class="sf-todo-card__link" @click="goProcessDetail(row)">详情</button>
              </div>
            </div>
          </article>
        </div>

        <div class="sf-todo-pager">
          <el-pagination
            background
            layout="total, prev, pager, next, sizes"
            :total="total"
            :page-size="queryParams.pageSize"
            :current-page="queryParams.pageNum"
            :page-sizes="[10, 12, 20, 50]"
            @current-change="onPageChange"
            @size-change="onSizeChange"
          />
        </div>
      </div>
    </div>
  </formcard>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import { querySailTodoList, querySailTodoTree } from '@sail/api/workbench';
import { openSailTask } from '@sail/form-bind/openSailTask';
import { personName } from '@sail/utils/personDisplay';
import { hurryLabel } from '@sail/utils/rowPara';
import { formatTimeMinute } from '@sail/utils/formatTime';

defineOptions({ name: 'SailTaskTodoPage' });

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const treeKeyword = ref('');
const selectedCategory = ref(null);
const selectedProcessId = ref('');
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const treeTotal = ref(0);
const treeCats = ref([]);
const checkedIds = ref([]);

function field(row, ...keys) {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '';
}
function titleOf(row) {
  return field(row, 'Title', 'title', 'ProcessName', 'processName') || '-';
}
function processNameOf(row) {
  return field(row, 'ProcessName', 'processName', 'BizChannel', 'bizChannel') || '-';
}
function startUnitOf(row) {
  return field(row, 'StartUnitName', 'startUnitName', 'StarterDeptName', 'starterDeptName') || '-';
}
function starterName(row) {
  return personName(row, 'StarterDisplayName', 'CreatedUserName');
}
function rowKey(row, idx) {
  return field(row, 'TaskId', 'taskId', 'Id', 'id') || String(idx);
}
function hurryOf(row) {
  return Number(row?.Hurry ?? row?.hurry ?? 0) || 0;
}
function stayAt(row) {
  return field(row, 'ActiveAt', 'activeAt', 'GotAt', 'gotAt', 'SendAt', 'sendAt', 'CreatedDateTime', 'createdDateTime');
}
function formatTime(row, ...keys) {
  const raw = field(row, ...keys);
  if (!raw) return '-';
  return formatTimeMinute(raw);
}
function pickNum(obj, ...keys) {
  for (const k of keys) {
    if (obj?.[k] != null && obj[k] !== '') return Number(obj[k]) || 0;
  }
  return 0;
}
function pickStr(obj, ...keys) {
  for (const k of keys) {
    if (obj?.[k] != null && String(obj[k]).trim()) return String(obj[k]).trim();
  }
  return '';
}

const filteredTree = computed(() => {
  const kw = treeKeyword.value.trim().toLowerCase();
  if (!kw) return treeCats.value;
  return treeCats.value
    .map(cat => {
      const processes = cat.processes.filter(p => p.processName.toLowerCase().includes(kw));
      if (cat.name.toLowerCase().includes(kw) || processes.length) {
        return { ...cat, processes: cat.name.toLowerCase().includes(kw) ? cat.processes : processes };
      }
      return null;
    })
    .filter(Boolean);
});

const pageIds = computed(() => mlist.value.map((row, idx) => rowKey(row, idx)));
const allChecked = computed(
  () => pageIds.value.length > 0 && pageIds.value.every(id => checkedIds.value.includes(id))
);
const someChecked = computed(() => pageIds.value.some(id => checkedIds.value.includes(id)));

function isChecked(row) {
  return checkedIds.value.includes(rowKey(row, 0));
}
function toggleOne(row, on) {
  const id = rowKey(row, 0);
  if (on) {
    if (!checkedIds.value.includes(id)) checkedIds.value = [...checkedIds.value, id];
  } else {
    checkedIds.value = checkedIds.value.filter(x => x !== id);
  }
}
function toggleAll(val) {
  if (val) {
    const next = new Set(checkedIds.value);
    pageIds.value.forEach(id => next.add(id));
    checkedIds.value = [...next];
  } else {
    checkedIds.value = checkedIds.value.filter(id => !pageIds.value.includes(id));
  }
}
function onBatch() {
  if (!checkedIds.value.length) {
    window.$message?.warning?.('请先选择待办');
    return;
  }
  const tasks = mlist.value
    .map((row, idx) => {
      const id = rowKey(row, idx);
      if (!checkedIds.value.includes(id)) return '';
      const pi = field(row, 'ProcessInstanceId', 'processInstanceId');
      return pi ? `${id}:${pi}` : id;
    })
    .filter(Boolean);
  if (!tasks.length) {
    window.$message?.warning?.('请先选择待办');
    return;
  }
  void router.push({ path: '/sail/task-batch', query: { tasks: tasks.join(',') } });
}

function normalizeTree(res) {
  const raw = res?.categories || res?.Categories || res?.entity?.categories || res?.Entity?.Categories || [];
  const cats = (Array.isArray(raw) ? raw : []).map(item => {
    const processes = item.processes || item.Processes || [];
    return {
      code: pickStr(item, 'code', 'Code'),
      name: pickStr(item, 'name', 'Name') || '未分类',
      count: pickNum(item, 'count', 'Count'),
      processes: (Array.isArray(processes) ? processes : []).map(p => ({
        processId: pickStr(p, 'processId', 'ProcessId'),
        processName: pickStr(p, 'processName', 'ProcessName') || pickStr(p, 'processId', 'ProcessId') || '-',
        count: pickNum(p, 'count', 'Count')
      }))
    };
  });
  return {
    total: pickNum(res, 'total', 'Total'),
    cats
  };
}

const loadTree = () => {
  querySailTodoTree({ mine: true })
    .then(res => {
      const packed = normalizeTree(res || {});
      treeTotal.value = packed.total;
      treeCats.value = packed.cats;
    })
    .catch(() => {
      treeTotal.value = 0;
      treeCats.value = [];
    });
};

const getlist = () => {
  loading.value = true;
  const payload = {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: true
  };
  if (selectedProcessId.value) payload.processId = selectedProcessId.value;
  else if (selectedCategory.value != null) payload.categoryCode = selectedCategory.value;
  querySailTodoList(payload)
    .then(res => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
      checkedIds.value = [];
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

function reloadList() {
  queryParams.value.pageNum = 1;
  getlist();
}

function reload() {
  loadTree();
  reloadList();
}

function selectAll() {
  selectedCategory.value = null;
  selectedProcessId.value = '';
  reloadList();
}
function selectCategory(code) {
  selectedCategory.value = code;
  selectedProcessId.value = '';
  reloadList();
}
function selectProcess(code, processId) {
  selectedCategory.value = code;
  selectedProcessId.value = processId;
  reloadList();
}

function onPageChange(page) {
  queryParams.value.pageNum = page;
  getlist();
}
function onSizeChange(size) {
  queryParams.value.pageSize = size;
  queryParams.value.pageNum = 1;
  getlist();
}

async function goHandle(row) {
  try {
    await openSailTask(router, row);
  } catch (e) {
    window.$message?.error?.(e?.message || String(e));
  }
}

function goProcessDetail(row) {
  const pi = field(row, 'ProcessInstanceId', 'processInstanceId');
  const taskId = field(row, 'TaskId', 'taskId');
  if (!pi) {
    window.$message?.warning?.('缺少流程实例');
    return;
  }
  void router.push({
    path: '/sail/process-detail',
    query: {
      processInstanceId: pi,
      ...(taskId ? { taskId } : {})
    }
  });
}

onMounted(() => {
  loadTree();
  getlist();
});
</script>

<style scoped>
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-todo-layout {
  display: flex;
  height: 100%;
  min-height: 0;
  gap: 8px;
}
.sf-todo-layout :deep(.sail-org-body) {
  overflow: auto;
}
.sf-todo-tree-search {
  margin-bottom: 8px;
}
.sf-todo-tree-all,
.sf-todo-tree-node {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  border: none;
  background: transparent;
  padding: 7px 8px;
  border-radius: 6px;
  cursor: pointer;
  color: inherit;
  text-align: left;
}
.sf-todo-tree-all {
  font-weight: 600;
  margin-bottom: 4px;
}
.sf-todo-tree-all em,
.sf-todo-tree-node em {
  font-style: normal;
  color: #3b82f6;
  font-size: 12px;
}
.sf-todo-tree-all.is-active,
.sf-todo-tree-node.is-active {
  background: #e8f1ff;
  color: #1d4ed8;
}
.sf-todo-tree-node.is-child {
  padding-left: 20px;
  font-size: 13px;
}
.sf-todo-tree-node__name {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  margin-right: 8px;
}
.sf-todo-tree-empty {
  padding: 16px 8px;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}
.sf-todo-main {
  flex: 1 1 auto;
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
}
.sf-todo-toolbar {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 10px;
  flex-wrap: wrap;
}
.sf-todo-search {
  width: 240px;
  margin-left: auto;
}
.sf-todo-list {
  flex: 1 1 auto;
  min-height: 0;
  overflow: auto;
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding-right: 4px;
}
.sf-todo-empty {
  padding: 48px 0;
  text-align: center;
  color: #9aa2b1;
}
.sf-todo-card {
  display: flex;
  align-items: stretch;
  gap: 12px;
  background: #fff;
  border: 1px solid #e6e9f2;
  border-radius: 10px;
  padding: 14px 16px;
}
.sf-todo-card:hover {
  border-color: #c9d7f5;
  box-shadow: 0 6px 18px rgba(28, 33, 48, 0.08);
}
.sf-todo-card__check {
  margin-top: 2px;
}
.sf-todo-card__body {
  flex: 1 1 auto;
  min-width: 0;
}
.sf-todo-card__title {
  display: flex;
  align-items: center;
  flex-wrap: nowrap;
  gap: 8px;
  min-width: 0;
  font-size: 15px;
  font-weight: 700;
  line-height: 1.4;
}
.sf-todo-card__title-text {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.sf-todo-card__hurry {
  flex: 0 0 auto;
  color: #dc2626;
  margin-right: 4px;
}
.sf-todo-card__title :deep(.sail-stay) {
  flex: 0 0 auto;
}
.sf-todo-card__sub,
.sf-todo-card__foot {
  display: flex;
  flex-wrap: wrap;
  gap: 16px;
  margin-top: 8px;
  font-size: 12.5px;
}
.sf-todo-card__meta {
  display: inline-flex;
  align-items: baseline;
  min-width: 0;
}
.sf-todo-card__label {
  color: #b0b6c2;
}
.sf-todo-card__value {
  color: #666;
}
.sf-todo-card__ops {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  justify-content: center;
  gap: 8px;
  min-width: 88px;
}
.sf-todo-card__main {
  min-width: 72px;
  height: 36px;
  padding: 0 18px;
  font-size: 14px;
  border-radius: 4px;
}
.sf-todo-card__links {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0;
}
.sf-todo-card__link {
  border: none;
  background: transparent;
  padding: 0;
  color: #3b82f6;
  font-size: 13px;
  line-height: 1.4;
  cursor: pointer;
}
.sf-todo-card__link:hover {
  color: #1d4ed8;
}
.sf-todo-pager {
  display: flex;
  justify-content: flex-end;
  padding-top: 10px;
}
</style>
