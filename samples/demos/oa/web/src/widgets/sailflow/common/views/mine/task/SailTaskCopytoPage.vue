<template>
  <formcard title="抄送我的" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
      </div>
    </template>

    <div class="sf-todo-layout">
      <SailProcessCategoryTree
        storage-key="sail-copyto"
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
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索流程、任务、抄送人"
            class="sf-todo-search"
            @keyup.enter="reloadList"
            @clear="reloadList"
          />
          <el-button :loading="loading" @click="reloadList">查询</el-button>
        </div>

        <div v-loading="loading" class="sf-todo-list">
          <div v-if="!mlist.length" class="sf-todo-empty">暂无抄送</div>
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
                <span class="sf-todo-card__status" :class="isRead(row) ? '' : 'is-unread'">
                  {{ isRead(row) ? '已阅' : '未阅' }}
                </span>
              </div>
              <div class="sf-todo-card__sub">
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">类型：</span>
                  <span class="sf-todo-card__value">{{ processNameOf(row) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">发起人：</span>
                  <span class="sf-todo-card__value">{{ starterName(row) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">抄送人：</span>
                  <span class="sf-todo-card__value">{{ creatorName(row) }}</span>
                </span>
              </div>
              <div class="sf-todo-card__foot">
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">任务：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'TaskName', 'taskName') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">原因：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'Reason', 'reason') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">抄送时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'CreateTime', 'createTime') }}</span>
                </span>
              </div>
            </div>
            <div class="sf-todo-card__ops">
              <el-button type="primary" class="sf-todo-card__main" @click="goDetail(row)">查看</el-button>
              <div class="sf-todo-card__links">
                <button
                  v-if="!isRead(row)"
                  type="button"
                  class="sf-todo-card__link"
                  :disabled="markingId === rowKey(row, idx)"
                  @click="markRead(row)"
                >
                  已阅
                </button>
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
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import SailProcessCategoryTree from '@sail/components/shared/SailProcessCategoryTree.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import { querySailCopytoList, querySailCopytoTree } from '@sail/api/workbench';
import { markCopytoRead } from '@sail/api/copyto';
import { personName } from '@sail/utils/personDisplay';
import {
  filterWorkbenchTree,
  normalizeWorkbenchTree,
  workbenchField as field,
  workbenchTime as formatTime
} from '@sail/utils/sailWorkbenchTree';

defineOptions({ name: 'SailTaskCopytoPage' });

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
const markingId = ref('');

function titleOf(row) {
  return field(row, 'Title', 'title', 'TaskName', 'taskName', 'ProcessName', 'processName') || '-';
}
function processNameOf(row) {
  return field(row, 'ProcessName', 'processName') || '-';
}
function starterName(row) {
  return personName(row, 'StarterDisplayName', 'StartDisplayName', 'CreatedUserName');
}
function creatorName(row) {
  return personName(row, 'CreatorDisplayName', 'CreatorName', 'creatorName');
}
function rowKey(row, idx) {
  return field(row, 'ProcessCopytoId', 'processCopytoId') || String(idx);
}
function stayAt(row) {
  return field(row, 'CreateTime', 'createTime');
}
function isRead(row) {
  if (row?.IsRead === true || row?.IsRead === 1) return true;
  return !!row?.ReadTime;
}

const filteredTree = computed(() => filterWorkbenchTree(treeCats.value, treeKeyword.value));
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
    window.$message?.warning?.('请先选择抄送');
    return;
  }
  window.$message?.info?.('批量操作尚未开通');
}

function queryPayload() {
  const payload = {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: true
  };
  if (selectedProcessId.value) payload.processId = selectedProcessId.value;
  else if (selectedCategory.value != null) payload.categoryCode = selectedCategory.value;
  return payload;
}

const loadTree = () => {
  querySailCopytoTree({ mine: true })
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
  querySailCopytoList(queryPayload())
    .then(res => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
      checkedIds.value = [];
    })
    .catch(err => {
      mlist.value = [];
      total.value = 0;
      ElMessage.error(err?.message || String(err));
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

function goDetail(row) {
  const taskId = field(row, 'TaskId', 'taskId');
  const pi = field(row, 'ProcessInstanceId', 'processInstanceId');
  if (pi && taskId) {
    void router.push({
      path: `/sail/task/${encodeURIComponent(pi)}/${encodeURIComponent(taskId)}`
    });
    return;
  }
  const q = {};
  if (taskId) q.taskId = taskId;
  if (pi) q.processInstanceId = pi;
  void router.push({ path: '/sail/process-detail', query: q });
}

async function markRead(row) {
  const id = rowKey(row, 0);
  if (!id) {
    ElMessage.warning('缺少抄送 Id');
    return;
  }
  markingId.value = id;
  try {
    await markCopytoRead(id);
    ElMessage.success('已标记已阅');
    reload();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    markingId.value = '';
  }
}

onMounted(() => {
  loadTree();
  getlist();
});
</script>

<style scoped src="../sailWorkbenchList.css"></style>
