<template>
  <formcard title="流程实例管理" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-select v-model="processState" clearable placeholder="状态" style="width: 120px" @change="reloadAll">
          <el-option label="就绪" :value="1" />
          <el-option label="运行中" :value="2" />
          <el-option label="完成" :value="4" />
          <el-option label="挂起" :value="5" />
          <el-option label="已取消" :value="6" />
          <el-option label="已终止" :value="8" />
        </el-select>
        <el-input
          v-if="face === 'table'"
          v-model="keyword"
          clearable
          placeholder="应用名称"
          style="width: 180px"
          @keyup.enter="reload"
        />
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-tag v-if="!isPlatformAdmin" type="info" size="small">
          点击标题打开运维弹窗（需平台管理员或流程 Manager）
        </el-tag>
        <el-tag v-else type="success" size="small">平台管理员</el-tag>
        <mfaceToggle
          v-model="face"
          cache-key="SailProcessManager"
          show-label
          switch-to-list-title="切换为原列表"
          switch-to-card-title="切换为卡片"
        />
      </div>
    </template>

    <div v-if="face === 'card'" class="sf-todo-layout">
      <SailProcessCategoryTree
        storage-key="sail-process-manager"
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
          <div v-if="!mlist.length" class="sf-todo-empty">暂无实例</div>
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
                <span class="sf-todo-card__status" :class="statusClass(row)">{{ stateLabel(row) }}</span>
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
                  <span class="sf-todo-card__label">业务单号：</span>
                  <span class="sf-todo-card__value">{{ field(row, 'BizCode', 'bizCode', 'BizPK', 'bizPK') || '-' }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">发起时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'ProcessStartedAt', 'processStartedAt', 'CreatedDateTime', 'createdDateTime') }}</span>
                </span>
                <span class="sf-todo-card__meta">
                  <span class="sf-todo-card__label">最近办理时间：</span>
                  <span class="sf-todo-card__value">{{ formatTime(row, 'LastHandledAt', 'lastHandledAt', 'UpdatedDateTime', 'updatedDateTime') }}</span>
                </span>
              </div>
            </div>
            <div class="sf-todo-card__ops">
              <el-button type="primary" class="sf-todo-card__main" @click="goDetail(row)">详情</el-button>
              <div class="sf-todo-card__links">
                <button type="button" class="sf-todo-card__link" @click="openOps(row)">运维</button>
                <button
                  v-if="isPlatformAdmin && canForceEnd(row)"
                  type="button"
                  class="sf-todo-card__link is-danger"
                  :disabled="endingId === rowId(row)"
                  @click="onForceEnd(row)"
                >
                  强制结束
                </button>
                <button
                  v-if="isPlatformAdmin && canForceEnd(row)"
                  type="button"
                  class="sf-todo-card__link"
                  :disabled="syncingId === rowId(row)"
                  @click="onPortalSync(row)"
                >
                  门户补推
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

    <flexpan v-else :flex="true" height="100%">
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
          empty-text="暂无实例"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="220px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="goDetail(row)">详情</el-link>
              <el-link type="primary" class="sf-op-link" @click="openOps(row)">运维</el-link>
              <el-link
                v-if="isPlatformAdmin && canForceEnd(row)"
                type="danger"
                class="sf-op-link"
                :disabled="endingId === rowId(row)"
                @click="onForceEnd(row)"
              >
                强制结束
              </el-link>
              <el-link
                v-if="isPlatformAdmin && canForceEnd(row)"
                type="warning"
                class="sf-op-link"
                :disabled="syncingId === rowId(row)"
                @click="onPortalSync(row)"
              >
                门户补推
              </el-link>
            </template>
          </vccol>
          <vccol field="ProcessName" caption="流程" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="Title" caption="应用" min-width="140px" type="text" disabled align="left" headerAlign="left">
            <template #default="{ row }">
              <el-link type="primary" @click="openOps(row)">
                {{ row.Title || row.ProcessName || '-' }}
              </el-link>
            </template>
          </vccol>
          <vccol field="BizPK" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="CreatedUserName" caption="发起人" width="110px" type="text" align="left" headerAlign="left" />
          <vccol field="ProcessStateLabel" caption="状态" width="88px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-tag v-if="row.ProcessStateTag" :type="row.ProcessStateTag" size="small" effect="light">
                {{ row.ProcessStateLabel || PROCESS_STATE_LABEL[row.ProcessState] || row.ProcessState || '-' }}
              </el-tag>
              <span v-else>{{ row.ProcessStateLabel || PROCESS_STATE_LABEL[row.ProcessState] || row.ProcessState || '-' }}</span>
            </template>
          </vccol>
          <vccol field="CreatedDateTime" caption="发起时间" width="168px" type="datetime" align="left" headerAlign="left" />
        </vclist>
      </template>
    </flexpan>

    <SailInstanceOpsDialog
      v-model="opsVisible"
      :process-instance-id="opsProcessInstanceId"
      @changed="getlist"
    />
  </formcard>
</template>

<script setup>
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import mfaceToggle from '@/ui/common/listCardView/mfaceToggle.vue';
import SailProcessCategoryTree from '@sail/components/shared/SailProcessCategoryTree.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import SailInstanceOpsDialog from '@sail/components/shared/ops/SailInstanceOpsDialog.vue';
import { querySailProcessList, querySailProcessTree } from '@sail/api/workbench';
import { terminateProcess } from '@sail/api/runtime';
import { syncPortalPush } from '@sail/api/portal';
import { getUnitScopeContext } from '@sail/api/unitScope';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { processStateLabel } from '@sail/utils/processState';
import { personName } from '@sail/utils/personDisplay';
import {
  filterWorkbenchTree,
  normalizeWorkbenchTree,
  workbenchField as field,
  workbenchTime as formatTime
} from '@sail/utils/sailWorkbenchTree';

defineOptions({ name: 'SailProcessManagerPage' });

const PROCESS_STATE_LABEL = {
  0: '未启动',
  1: '就绪',
  2: '运行中',
  4: '已完成',
  5: '已挂起',
  6: '已取消',
  7: '已作废',
  8: '已终止'
};

const FORCE_END_STATES = new Set([1, 2, 5]);

const router = useRouter();
const loading = ref(false);
const endingId = ref('');
const syncingId = ref('');
const isPlatformAdmin = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const treeKeyword = ref('');
const selectedCategory = ref(null);
const selectedProcessId = ref('');
const processState = ref(undefined);
const face = ref('card');
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const treeTotal = ref(0);
const treeCats = ref([]);
const checkedIds = ref([]);
const opsVisible = ref(false);
const opsProcessInstanceId = ref('');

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
function rowId(row) {
  return String(row?.ProcessInstanceId || row?.Id || '');
}
function rowKey(row, idx) {
  return rowId(row) || String(idx);
}
function stayAt(row) {
  return field(row, 'LastHandledAt', 'lastHandledAt', 'UpdatedDateTime', 'updatedDateTime', 'CreatedDateTime', 'createdDateTime');
}
function stateLabel(row) {
  return processStateLabel(row);
}
function statusClass(row) {
  const st = Number(row?.ProcessState ?? row?.processState);
  if (st === 2) return 'is-run';
  if (st === 5) return 'is-hold';
  if (st === 6 || st === 7 || st === 8) return 'is-stop';
  return '';
}
function canForceEnd(row) {
  return FORCE_END_STATES.has(Number(row?.ProcessState || 0));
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
    ElMessage.warning('请先选择实例');
    return;
  }
  ElMessage.info('批量操作尚未开通');
}

async function loadOpsContext() {
  try {
    const raw = await getUnitScopeContext();
    const data = unpackSailResult(raw);
    const entity = pickField(data, 'Entity', 'entity') || data || {};
    isPlatformAdmin.value = !!(entity.isPlatformAdmin || entity.IsPlatformAdmin);
  } catch {
    isPlatformAdmin.value = false;
  }
}

function queryPayload() {
  const payload = {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    processState: processState.value ?? null,
    mine: false
  };
  if (face.value === 'card') {
    if (selectedProcessId.value) payload.processId = selectedProcessId.value;
    else if (selectedCategory.value != null) payload.categoryCode = selectedCategory.value;
  }
  return payload;
}

const loadTree = () => {
  querySailProcessTree({ mine: false, processState: processState.value ?? null })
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
  querySailProcessList(queryPayload())
    .then((res) => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
      checkedIds.value = [];
    })
    .catch((err) => {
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
  if (face.value === 'card') loadTree();
  reloadList();
}
function reloadAll() {
  reload();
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
    query: { processInstanceId: rowId(row) }
  });
}

function openOps(row) {
  const id = rowId(row);
  if (!id) return;
  opsProcessInstanceId.value = id;
  opsVisible.value = true;
}

async function onForceEnd(row) {
  const id = rowId(row);
  if (!id || !canForceEnd(row) || !isPlatformAdmin.value) return;
  try {
    await ElMessageBox.confirm(
      '确认强制结束该流程实例？运行中/挂起实例将被终止，相关待办一并收口。操作将记入运维审计。',
      '强制结束',
      { type: 'warning', confirmButtonText: '强制结束', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }

  endingId.value = id;
  try {
    await terminateProcess({
      ProcessInstanceId: id,
      BizPK: String(row?.BizPK || ''),
      BizChannel: String(row?.BizChannel || ''),
      ProcessId: String(row?.ProcessId || ''),
      Version: String(row?.Version || '')
    });
    ElMessage.success('已强制结束');
    getlist();
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  } finally {
    endingId.value = '';
  }
}

async function onPortalSync(row) {
  const id = rowId(row);
  if (!id || !isPlatformAdmin.value) return;
  try {
    await ElMessageBox.confirm(
      '按该实例等待中任务补推门户待办？需 UnifiedReport:Enabled=true。',
      '门户补推',
      { type: 'info', confirmButtonText: '补推', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }

  syncingId.value = id;
  try {
    const raw = await syncPortalPush(id, {
      processId: String(row?.ProcessId || ''),
      version: String(row?.Version || '')
    });
    const data = unpackSailResult(raw);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '补推失败');
      return;
    }
    ElMessage.success(data?.Message || data?.message || '补推完成');
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  } finally {
    syncingId.value = '';
  }
}

watch(face, (next, prev) => {
  if (next === prev) return;
  queryParams.value.pageSize = next === 'card' ? 12 : 20;
  queryParams.value.pageNum = 1;
  if (next === 'card') loadTree();
  getlist();
});

onMounted(async () => {
  await loadOpsContext();
  if (face.value === 'card') loadTree();
  getlist();
});
</script>

<style scoped src="../../mine/sailWorkbenchList.css"></style>
<style scoped>
.sf-op-link {
  margin-left: 10px;
}
</style>
