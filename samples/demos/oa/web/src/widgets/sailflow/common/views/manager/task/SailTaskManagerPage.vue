<template>
  <formcard title="任务管理" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-input
          v-if="face === 'table'"
          v-model="keyword"
          clearable
          placeholder="应用名称"
          style="width: 200px"
          @keyup.enter="reload"
        />
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <mfaceToggle
          v-model="face"
          cache-key="SailTaskManager"
          show-label
          switch-to-list-title="切换为原列表"
          switch-to-card-title="切换为卡片"
        />
      </div>
    </template>

    <div v-if="face === 'card'" class="sf-todo-layout">
      <SailProcessCategoryTree
        storage-key="sail-task-manager"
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
            placeholder="搜索标题、流程、发起人"
            class="sf-todo-search"
            @keyup.enter="reloadList"
            @clear="reloadList"
          />
          <el-button :loading="loading" @click="reloadList">查询</el-button>
        </div>

        <div v-loading="loading" class="sf-todo-list">
          <div v-if="!mlist.length" class="sf-todo-empty">暂无任务</div>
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
              </div>
              <div class="sf-todo-card__sub">
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">类型：</span>
                  <span class="sf-todo-card__value">{{ processNameOf(row) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">办理人：</span>
                  <span class="sf-todo-card__value">{{ personWithDept(assigneeName(row), assigneeDept(row)) }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">发起人：</span>
                  <span class="sf-todo-card__value">{{ personWithDept(starterName(row), starterDept(row)) }}</span>
                </span>
              </div>
              <div class="sf-todo-card__foot">
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">当前节点：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'ActivityName', 'activityName') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">业务单号：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'BizPK', 'bizPK', 'BizCode', 'bizCode') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">到达时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'ActiveAt', 'activeAt', 'SendAt', 'sendAt') }}</span>
                </span>
              </div>
            </div>
            <div class="sf-todo-card__ops">
              <el-button type="primary" class="sf-todo-card__main" @click="goDetail(row)">查看</el-button>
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

    <flexpan v-else :flex="true" height="100%">
      <template #header>
        <el-alert
          title="管理员视角：未按办理人过滤的待办任务（Ready）"
          type="info"
          show-icon
          :closable="false"
          class="sf-vc-alert"
        />
      </template>
      <template #default="p">
        <vclist
          :list="mlist"
          :total="total"
          :para="queryParams"
          :height="p.height"
          :flex="true"
          query
          :orderCol="true"
          :stripe="true"
          empty-text="暂无任务"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="80px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="goDetail(row)">查看</el-link>
            </template>
          </vccol>
          <vccol field="Title" caption="应用" min-width="140px" type="text" align="left" headerAlign="left">
            <template #default="{ row }">
              {{ row?.Title || row?.ProcessName || row?.BizChannel || '-' }}
            </template>
          </vccol>
          <vccol field="ActivityName" caption="节点" min-width="120px" type="text" align="left" headerAlign="left" />
          <vccol field="SignDisplayName" caption="办理人" width="130px" type="text" disabled align="left" headerAlign="left">
            <template #default="{ row }">
              <div>{{ assigneeName(row) }}</div>
              <div v-if="assigneeDept(row)" class="sf-person-dept">{{ assigneeDept(row) }}</div>
            </template>
          </vccol>
          <vccol field="StarterDisplayName" caption="发起人" width="120px" type="text" disabled align="left" headerAlign="left">
            <template #default="{ row }">
              <div>{{ starterName(row) }}</div>
              <div v-if="starterDept(row)" class="sf-person-dept">{{ starterDept(row) }}</div>
            </template>
          </vccol>
          <vccol field="BizPK" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="ActiveAt" caption="到达时间" width="168px" type="datetime" align="left" headerAlign="left" />
        </vclist>
      </template>
    </flexpan>
  </formcard>
</template>

<script setup>
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import mfaceToggle from '@/ui/common/listCardView/mfaceToggle.vue';
import SailProcessCategoryTree from '@sail/components/shared/SailProcessCategoryTree.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import { querySailTodoList, querySailTodoTree } from '@sail/api/workbench';
import { personDept, personName } from '@sail/utils/personDisplay';
import {
  filterWorkbenchTree,
  normalizeWorkbenchTree,
  workbenchField as field,
  workbenchTime as formatTime
} from '@sail/utils/sailWorkbenchTree';

defineOptions({ name: 'SailTaskManagerPage' });

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const treeKeyword = ref('');
const selectedCategory = ref(null);
const selectedProcessId = ref('');
const face = ref('card');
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
function assigneeName(row) {
  return personName(row, 'SignDisplayName', 'SignName');
}
function assigneeDept(row) {
  return personDept(row, 'SignDeptName');
}
function starterName(row) {
  return personName(row, 'StarterDisplayName', 'CreatedUserName');
}
function starterDept(row) {
  return personDept(row, 'StarterDeptName');
}
function personWithDept(name, dept) {
  return dept ? `${name} · ${dept}` : name;
}
function rowKey(row, idx) {
  return field(row, 'TaskId', 'taskId', 'Id', 'id') || String(idx);
}
function stayAt(row) {
  return field(row, 'ActiveAt', 'activeAt', 'GotAt', 'gotAt', 'SendAt', 'sendAt', 'CreatedDateTime', 'createdDateTime');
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
    window.$message?.warning?.('请先选择任务');
    return;
  }
  window.$message?.info?.('批量操作尚未开通');
}

function queryPayload() {
  const payload = {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: false
  };
  if (face.value === 'card') {
    if (selectedProcessId.value) payload.processId = selectedProcessId.value;
    else if (selectedCategory.value != null) payload.categoryCode = selectedCategory.value;
  }
  return payload;
}

const loadTree = () => {
  querySailTodoTree({ mine: false })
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
  querySailTodoList(queryPayload())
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
  if (face.value === 'card') loadTree();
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
  router.push({
    path: '/sail/process-detail',
    query: {
      taskId: String(row?.TaskId || row?.Id || ''),
      processInstanceId: String(row?.ProcessInstanceId || '')
    }
  });
}

watch(face, (next, prev) => {
  if (next === prev) return;
  queryParams.value.pageSize = next === 'card' ? 12 : 20;
  queryParams.value.pageNum = 1;
  if (next === 'card') loadTree();
  getlist();
});

onMounted(() => {
  if (face.value === 'card') loadTree();
  getlist();
});
</script>

<style scoped src="../../mine/sailWorkbenchList.css"></style>
<style scoped>
.sf-person-dept {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.2;
}
.sf-vc-alert {
  margin-bottom: 8px;
}
</style>
