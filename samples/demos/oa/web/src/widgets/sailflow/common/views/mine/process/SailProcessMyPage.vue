<template>
  <formcard title="我的流程" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button type="primary" @click="router.push('/sail/process-create')">发起流程</el-button>
      </div>
    </template>

    <div class="sf-todo-layout">
      <SailProcessCategoryTree
        storage-key="sail-process-my"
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
          <el-select v-model="processState" clearable placeholder="状态" style="width: 120px" @change="reloadAll">
            <el-option label="运行中" :value="2" />
            <el-option label="已完成" :value="4" />
            <el-option label="已挂起" :value="5" />
            <el-option label="已取消" :value="6" />
          </el-select>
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
          <div v-if="!mlist.length" class="sf-todo-empty">暂无流程</div>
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
                <button
                  v-if="canCancelRow(row)"
                  type="button"
                  class="sf-todo-card__link is-danger"
                  :disabled="cancelingId === rowKey(row, idx)"
                  @click="onCancel(row)"
                >
                  撤销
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
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import SailProcessCategoryTree from '@sail/components/shared/SailProcessCategoryTree.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import { querySailProcessList, querySailProcessTree } from '@sail/api/workbench';
import { buttonsOperation } from '@sail/api/runtime';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { processStateLabel } from '@sail/utils/processState';
import { personName } from '@sail/utils/personDisplay';
import {
  filterWorkbenchTree,
  normalizeWorkbenchTree,
  workbenchField as field,
  workbenchTime as formatTime
} from '@sail/utils/sailWorkbenchTree';

defineOptions({ name: 'SailProcessMyPage' });

const router = useRouter();
const { userId, userName } = useSailCurrentUser();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const treeKeyword = ref('');
const selectedCategory = ref(null);
const selectedProcessId = ref('');
const processState = ref(undefined);
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const treeTotal = ref(0);
const treeCats = ref([]);
const checkedIds = ref([]);
const cancelingId = ref('');
const cancelGate = ref({});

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
  return field(row, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || String(idx);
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
function canCancelRow(row) {
  const st = Number(row?.ProcessState ?? 0);
  if (st !== 2) return false;
  const starter = String(row?.CreatedUserId || '');
  if (!starter || starter !== userId.value) return false;
  const pid = String(row?.ProcessId || '');
  const ver = String(row?.Version || '1');
  const key = `${pid}|${ver}`;
  if (key in cancelGate.value) return !!cancelGate.value[key];
  return true;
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
    window.$message?.warning?.('请先选择流程');
    return;
  }
  window.$message?.info?.('批量操作尚未开通');
}

function queryPayload() {
  const payload = {
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    processState: processState.value ?? null,
    mine: true
  };
  if (selectedProcessId.value) payload.processId = selectedProcessId.value;
  else if (selectedCategory.value != null) payload.categoryCode = selectedCategory.value;
  return payload;
}

const loadTree = () => {
  querySailProcessTree({ mine: true, processState: processState.value ?? null })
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
function reloadAll() {
  loadTree();
  reloadList();
}
function reload() {
  reloadAll();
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
  const pi = rowKey(row, 0);
  if (!pi) {
    window.$message?.warning?.('缺少流程实例');
    return;
  }
  void router.push({
    path: '/sail/process-detail',
    query: { processInstanceId: pi }
  });
}

async function onCancel(row) {
  try {
    await ElMessageBox.confirm('确认撤销该审批中的申请？', '撤销', { type: 'warning' });
  } catch {
    return;
  }
  const id = rowKey(row, 0);
  cancelingId.value = id;
  try {
    const data = await buttonsOperation({
      ButtonId: 'Close',
      Context: {
        UserId: userId.value,
        UserName: userName.value,
        ProcessId: String(row?.ProcessId || ''),
        Version: String(row?.Version || '1'),
        ProcessInstanceId: id,
        BizPK: String(row?.BizPK || ''),
        BizChannel: String(row?.BizChannel || row?.Title || '')
      }
    });
    const entity = unpackSailResult(data);
    const status = Number(
      pickField(entity, 'Status', 'status') ?? data?.Status ?? data?.status
    );
    if (status === -1) {
      const msg = String(
        pickField(entity, 'Message', 'message') || data?.Message || data?.message || '撤销失败'
      );
      if (String(pickField(entity, 'ReasonCode', 'reasonCode') || '').includes('Cancel')) {
        const pid = String(row?.ProcessId || '');
        const ver = String(row?.Version || '1');
        cancelGate.value = { ...cancelGate.value, [`${pid}|${ver}`]: false };
      }
      throw new Error(msg);
    }
    ElMessage.success('已撤销');
    reloadAll();
  } catch (e) {
    ElMessage.error(e?.message || String(e));
  } finally {
    cancelingId.value = '';
  }
}

onMounted(() => {
  loadTree();
  getlist();
});
</script>

<style scoped src="../sailWorkbenchList.css"></style>
