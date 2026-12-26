<template>
  <formcard title="我的已办" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
      </div>
    </template>

    <div class="sf-todo-layout">
      <SailProcessCategoryTree
        storage-key="sail-done"
        v-model:keyword="treeKeyword"
        :total="treeTotal"
        :categories="filteredTree"
        :selected-category="selectedCategory"
        :selected-process-id="selectedProcessId"
        @select-all="selectAll"
        @select-category="selectCategory"
        @select-process="selectProcess"
      />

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
          <button
            v-for="chip in chipItems"
            :key="chip.filter"
            type="button"
            class="sf-todo-chip"
            :class="{ 'is-active': doneFilter === chip.filter }"
            @click="onChipClick(chip.filter)"
          >
            {{ chip.label }}
          </button>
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
          <div v-if="!mlist.length" class="sf-todo-empty">暂无已办</div>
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
                <span class="sf-todo-card__title-text">{{ titleOf(row) }}</span>
                <SailStayDuration :time="stayAt(row)" />
                <span class="sf-todo-card__status" :class="statusClass(row)">{{ statusLabel(row) }}</span>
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
                  <span class="sf-todo-card__label">办理节点：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'ActivityName', 'activityName') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">办结说明：</span>
                  <span class="sf-todo-card__value">{{ endText(row) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">完成时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'CompletedAt', 'completedAt') }}</span>
                </span>
              </div>
            </div>
            <div class="sf-todo-card__ops">
              <el-button type="primary" class="sf-todo-card__main" @click="goHandle(row)">查看</el-button>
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
import SailProcessCategoryTree from '@sail/components/shared/SailProcessCategoryTree.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import { querySailDoneList, querySailDoneTree } from '@sail/api/workbench';
import { openSailTask } from '@sail/form-bind/openSailTask';
import { personName } from '@sail/utils/personDisplay';
import {
  filterWorkbenchTree,
  normalizeWorkbenchTree,
  workbenchField as field,
  workbenchTime as formatTime
} from '@sail/utils/sailWorkbenchTree';

defineOptions({ name: 'SailTaskDonePage' });

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const treeKeyword = ref('');
const selectedCategory = ref(null);
const selectedProcessId = ref('');
const doneFilter = ref('all');
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const treeTotal = ref(0);
const treeCats = ref([]);
const checkedIds = ref([]);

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
function endText(row) {
  return field(row, 'EndText', 'endText') || field(row, 'ActivityName', 'activityName') || '-';
}
function rowKey(row, idx) {
  return field(row, 'TaskId', 'taskId', 'Id', 'id') || String(idx);
}
function stayAt(row) {
  return field(row, 'CompletedAt', 'completedAt', 'LastHandledAt', 'lastHandledAt');
}
function processState(row) {
  const n = Number(row?.ProcessState ?? row?.processState);
  return Number.isFinite(n) ? n : null;
}
function statusLabel(row) {
  const labeled = field(row, 'ProcessStateLabel', 'processStateLabel');
  if (labeled) {
    if (labeled === '运行中') return '处理中';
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
  return '';
}

const filteredTree = computed(() => filterWorkbenchTree(treeCats.value, treeKeyword.value));
const chipItems = [
  { filter: 'all', label: '全部' },
  { filter: 'completed', label: '已完成' },
  { filter: 'processing', label: '处理中' },
  { filter: 'overdue', label: '已逾期' }
];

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
    window.$message?.warning?.('请先选择已办');
    return;
  }
  window.$message?.info?.('批量操作尚未开通');
}

function queryPayload() {
  const payload = {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: true,
    doneFilter: doneFilter.value
  };
  if (selectedProcessId.value) payload.processId = selectedProcessId.value;
  else if (selectedCategory.value != null) payload.categoryCode = selectedCategory.value;
  return payload;
}

const loadTree = () => {
  querySailDoneTree({ mine: true })
    .then(res => {
      const packed = normalizeWorkbenchTree(res || {});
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
  querySailDoneList(queryPayload())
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
function onChipClick(filter) {
  doneFilter.value = filter || 'all';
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

<style scoped src="../sailWorkbenchList.css"></style>
