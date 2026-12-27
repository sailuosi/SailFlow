<template>
  <formcard title="回调死信" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button type="danger" plain :loading="batching" @click="onResetAll">全部重试死信</el-button>
        <el-button @click="router.push('/sail/processes')">流程定义</el-button>
      </div>
    </template>

    <div class="sf-todo-layout">
      <OrgTreeSidePane
        storage-key="sail-outbox"
        title="筛选"
        :default-expanded="true"
        :default-width="260"
      >
        <div class="sf-side">
          <div>
            <div class="sf-side__label">状态</div>
            <button
              v-for="item in statusFilters"
              :key="item.code"
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': status === item.code }"
              @click="onStatusSelect(item.code)"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-side__label">类型</div>
            <button
              v-for="item in kindFilters"
              :key="item.code || '__all__'"
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': kindFilter === item.code }"
              @click="kindFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-side__label">流程编码</div>
            <button
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': !processFilter }"
              @click="processFilter = ''"
            >
              <span>全部流程</span>
              <em>{{ keywordScoped.length }}</em>
            </button>
            <button
              v-for="item in processFilters"
              :key="item.code"
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': processFilter === item.code }"
              @click="processFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <p class="sf-side__note">当前状态最多展示 200 条。死信可单条或批量重回待处理。</p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-todo-main">
        <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-list-alert" />
        <div class="sf-todo-toolbar">
          <el-checkbox
            :model-value="allChecked"
            :indeterminate="someChecked && !allChecked"
            @change="toggleAll"
          >
            全选
          </el-checkbox>
          <el-button :loading="batching" @click="onBatch">批处理</el-button>
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索编号、处理器、事件、流程编码"
            class="sf-todo-search"
            @keyup.enter="reloadList"
            @clear="reloadList"
          />
          <el-button :loading="loading" @click="reloadList">查询</el-button>
        </div>

        <flexpan :flex="true" height="100%" class="sf-todo-vclist">
          <template #default="p">
            <vclist
              :list="mlist"
              :total="total"
              :para="queryParams"
              :height="listFace === 'card' ? null : p.height"
              :flex="true"
              query
              :orderCol="listFace === 'table'"
              :stripe="true"
              empty-text="暂无记录"
              v-loading="loading"
              v-model:face="listFace"
              faceKey="SailOutbox"
              @query="onListQuery"
            >
              <template #card="{ list }">
                <div v-if="!list.length" class="sf-todo-empty">暂无记录</div>
                <div v-for="(row, idx) in list" :key="rowKey(row, idx)" class="vc-li">
                  <article class="sf-todo-card">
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
                        <span class="sf-todo-card__status" :class="statusClass(row)">{{ statusLabel(String(field(row, 'Status', 'status') || status)) }}</span>
                      </div>
                      <div class="sf-todo-card__sub">
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">类型：</span>
                          <span class="sf-todo-card__value">{{ kindLabel(field(row, 'Kind', 'kind')) || '-' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">事件：</span>
                          <span class="sf-todo-card__value">{{ field(row, 'EventType', 'eventType') || '-' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">流程编码：</span>
                          <span class="sf-todo-card__value">{{ field(row, 'ProcessCode', 'processCode') || '-' }}</span>
                        </span>
                      </div>
                      <div class="sf-todo-card__foot">
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">重试次数：</span>
                          <span class="sf-todo-card__value">{{ field(row, 'Attempt', 'attempt') || '0' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">死信编号：</span>
                          <span class="sf-todo-card__value">{{ rowId(row) || '-' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">更新时间：</span>
                          <span class="sf-todo-card__value">{{ formatTime(row, 'UpdatedAt', 'updatedAt') }}</span>
                        </span>
                      </div>
                      <div class="sf-todo-card__foot">
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">最近错误：</span>
                          <span class="sf-todo-card__value">{{ field(row, 'LastError', 'lastError') || '—' }}</span>
                        </span>
                      </div>
                    </div>
                    <div class="sf-todo-card__ops">
                      <el-button
                        v-if="isDead(row)"
                        type="primary"
                        class="sf-todo-card__main"
                        @click="onResetOne(row)"
                      >
                        重试
                      </el-button>
                    </div>
                  </article>
                </div>
              </template>
              <vccol field="op" caption="操作" width="80px" type="text" disabled align="center" headerAlign="center">
                <template #default="{ row }">
                  <el-link v-if="isDead(row)" type="primary" @click="onResetOne(row)">重试</el-link>
                  <span v-else>—</span>
                </template>
              </vccol>
              <vccol field="HookOutboxId" caption="死信编号" min-width="160px" type="text" align="left" headerAlign="left">
                <template #default="{ row }">{{ rowId(row) || '-' }}</template>
              </vccol>
              <vccol field="Kind" caption="类型" width="100px" type="text" align="left" headerAlign="left">
                <template #default="{ row }">{{ kindLabel(field(row, 'Kind', 'kind')) || '-' }}</template>
              </vccol>
              <vccol field="HandlerName" caption="处理器" min-width="140px" type="text" align="left" headerAlign="left" />
              <vccol field="EventType" caption="事件" min-width="120px" type="text" align="left" headerAlign="left" />
              <vccol field="ProcessCode" caption="流程编码" width="120px" type="text" align="left" headerAlign="left" />
              <vccol field="Attempt" caption="重试次数" width="90px" type="text" align="center" headerAlign="center" />
              <vccol field="LastError" caption="最近错误" min-width="200px" type="text" align="left" headerAlign="left" />
              <vccol field="UpdatedAt" caption="更新时间" width="168px" type="datetime" align="left" headerAlign="left" />
            </vclist>
          </template>
        </flexpan>
      </div>
    </div>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import SailStayDuration from '@sail/components/shared/SailStayDuration.vue';
import {
  countOutboxByStatus,
  queryOutbox,
  resetAllOutboxDead,
  resetOutboxDead,
  resetOutboxDeadBatch
} from '@sail/api/outbox';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { workbenchTime as formatTime } from '@sail/utils/sailWorkbenchTree';

defineOptions({ name: 'SailOutboxPage' });

const router = useRouter();
const loading = ref(false);
const batching = ref(false);
const err = ref('');
const allRows = ref<Record<string, unknown>[]>([]);
const status = ref('Dead');
const kindFilter = ref('');
const processFilter = ref('');
const keyword = ref('');
const listFace = ref('card');
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const checkedIds = ref<string[]>([]);
const statusCounts = ref<Record<string, number>>({
  Dead: 0,
  Pending: 0,
  Failed: 0,
  Succeeded: 0
});

const statusOptions = [
  { value: 'Dead', label: '死信' },
  { value: 'Pending', label: '待处理' },
  { value: 'Failed', label: '失败' },
  { value: 'Succeeded', label: '成功' }
] as const;

const kindLabels: Record<string, string> = {
  Hook: '回调',
  hook: '回调',
  Portal: '门户',
  portal: '门户',
  Notify: '通知',
  notify: '通知',
  CopytoNotify: '抄送通知',
  copytonotify: '抄送通知',
  AssigneeAutoApprove: '自动审批',
  assigneeautoapprove: '自动审批'
};

function statusLabel(code: string) {
  return statusOptions.find(o => o.value === code)?.label ?? code;
}

function kindLabel(raw: unknown) {
  const s = String(raw ?? '').trim();
  if (!s) return '';
  return kindLabels[s] ?? s;
}

function field(row: Record<string, unknown>, ...keys: string[]) {
  return pickField(row, ...keys) ?? '';
}

function rowId(row: Record<string, unknown>) {
  return String(field(row, 'HookOutboxId', 'hookOutboxId', 'Id', 'id') || '').trim();
}

function rowKey(row: Record<string, unknown>, idx: number) {
  return rowId(row) || String(idx);
}

function titleOf(row: Record<string, unknown>) {
  return String(field(row, 'HandlerName', 'handlerName') || field(row, 'EventType', 'eventType') || rowId(row) || '未命名记录');
}

function stayAt(row: Record<string, unknown>) {
  return field(row, 'UpdatedAt', 'updatedAt', 'CreatedAt', 'createdAt');
}

function isDead(row: Record<string, unknown>) {
  return String(field(row, 'Status', 'status') || status.value) === 'Dead';
}

function statusClass(row: Record<string, unknown>) {
  const st = String(field(row, 'Status', 'status') || status.value);
  if (st === 'Dead' || st === 'Failed') return 'is-stop';
  if (st === 'Pending') return 'is-run';
  if (st === 'Succeeded') return '';
  return 'is-hold';
}

function matchesKeyword(row: Record<string, unknown>) {
  const kw = keyword.value.trim().toLowerCase();
  if (!kw) return true;
  const blob = [
    rowId(row),
    field(row, 'HandlerName', 'handlerName'),
    field(row, 'EventType', 'eventType'),
    field(row, 'ProcessCode', 'processCode'),
    field(row, 'LastError', 'lastError'),
    kindLabel(field(row, 'Kind', 'kind'))
  ].join(' ').toLowerCase();
  return blob.includes(kw);
}

const keywordScoped = computed(() => allRows.value.filter(matchesKeyword));
const kindBase = computed(() => {
  if (!processFilter.value) return keywordScoped.value;
  return keywordScoped.value.filter((row) => String(field(row, 'ProcessCode', 'processCode') || '') === processFilter.value);
});
const kindFilters = computed(() => {
  const rows = kindBase.value;
  const codes = Array.from(new Set(rows.map((row) => String(field(row, 'Kind', 'kind') || '').trim()).filter(Boolean)));
  return [
    { code: '', name: '全部', count: rows.length },
    ...codes.map((code) => ({
      code,
      name: kindLabel(code) || code,
      count: rows.filter((row) => String(field(row, 'Kind', 'kind') || '') === code).length
    }))
  ];
});
const processFilters = computed(() => {
  const rows = keywordScoped.value.filter((row) => {
    if (!kindFilter.value) return true;
    return String(field(row, 'Kind', 'kind') || '') === kindFilter.value;
  });
  const codes = Array.from(new Set(rows.map((row) => String(field(row, 'ProcessCode', 'processCode') || '').trim()).filter(Boolean)));
  return codes.map((code) => ({
    code,
    name: code,
    count: rows.filter((row) => String(field(row, 'ProcessCode', 'processCode') || '') === code).length
  }));
});
const statusFilters = computed(() =>
  statusOptions.map((opt) => ({
    code: opt.value,
    name: opt.label,
    count: statusCounts.value[opt.value] ?? 0
  }))
);
const filteredRows = computed(() => {
  return keywordScoped.value.filter((row) => {
    if (kindFilter.value && String(field(row, 'Kind', 'kind') || '') !== kindFilter.value) return false;
    if (processFilter.value && String(field(row, 'ProcessCode', 'processCode') || '') !== processFilter.value) return false;
    return true;
  });
});
const total = computed(() => filteredRows.value.length);
const mlist = computed(() => {
  const start = Math.max(0, (queryParams.value.pageNum - 1) * queryParams.value.pageSize);
  return filteredRows.value.slice(start, start + queryParams.value.pageSize);
});
const pageIds = computed(() => mlist.value.map((row, idx) => rowKey(row, idx)));
const allChecked = computed(
  () => pageIds.value.length > 0 && pageIds.value.every(id => checkedIds.value.includes(id))
);
const someChecked = computed(() => pageIds.value.some(id => checkedIds.value.includes(id)));

function isChecked(row: Record<string, unknown>) {
  return checkedIds.value.includes(rowKey(row, 0));
}
function toggleOne(row: Record<string, unknown>, on: boolean) {
  const id = rowKey(row, 0);
  if (on) {
    if (!checkedIds.value.includes(id)) checkedIds.value = [...checkedIds.value, id];
  } else {
    checkedIds.value = checkedIds.value.filter(x => x !== id);
  }
}
function toggleAll(val: boolean | string | number) {
  if (val) {
    const next = new Set(checkedIds.value);
    pageIds.value.forEach(id => next.add(id));
    checkedIds.value = [...next];
  } else {
    checkedIds.value = checkedIds.value.filter(id => !pageIds.value.includes(id));
  }
}

function countOf(data: unknown) {
  const r = unpackSailResult<Record<string, unknown>>(data);
  const entity = (r.entity || {}) as Record<string, unknown>;
  const n = entity.count ?? entity.Count ?? r.total;
  return Number(n || 0);
}

async function loadCounts() {
  const next: Record<string, number> = { ...statusCounts.value };
  await Promise.all(statusOptions.map(async (opt) => {
    try {
      const data = await countOutboxByStatus(opt.value);
      next[opt.value] = countOf(data);
    } catch {
      next[opt.value] = opt.value === status.value ? allRows.value.length : next[opt.value] ?? 0;
    }
  }));
  statusCounts.value = next;
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await queryOutbox({
      Status: status.value,
      Limit: 200
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '查询失败';
      allRows.value = [];
      return;
    }
    allRows.value = Array.isArray(r.entity) ? r.entity : [];
    checkedIds.value = [];
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    allRows.value = [];
  } finally {
    loading.value = false;
  }
}

function reloadList() {
  queryParams.value.pageNum = 1;
}
function reload() {
  void load();
  void loadCounts();
}
function onListQuery() {
  checkedIds.value = [];
}
function onStatusSelect(code: string) {
  if (status.value === code) return;
  status.value = code;
}

async function onResetOne(row: Record<string, unknown>) {
  const id = rowId(row);
  if (!id || !isDead(row)) return;
  try {
    const data = await resetOutboxDead(id);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '重试失败');
      return;
    }
    ElMessage.success('已重回待处理');
    reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function onBatch() {
  if (!checkedIds.value.length) {
    ElMessage.warning('请先选择记录');
    return;
  }
  if (status.value !== 'Dead') {
    ElMessage.warning('仅死信可批量重试');
    return;
  }
  batching.value = true;
  try {
    const data = await resetOutboxDeadBatch(checkedIds.value);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '批量重试失败');
      return;
    }
    ElMessage.success(data?.Message || data?.message || '已提交重试');
    reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    batching.value = false;
  }
}

async function onResetAll() {
  try {
    await ElMessageBox.confirm('将当前死信全部重置为待处理？', '全部重试', { type: 'warning' });
  } catch {
    return;
  }
  batching.value = true;
  try {
    const data = await resetAllOutboxDead(500);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '全部重试失败');
      return;
    }
    ElMessage.success(data?.Message || data?.message || '已全部提交重试');
    status.value = 'Dead';
    reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    batching.value = false;
  }
}

watch(status, () => {
  kindFilter.value = '';
  processFilter.value = '';
  queryParams.value.pageNum = 1;
  checkedIds.value = [];
  void load();
});
watch([keyword, kindFilter, processFilter], () => {
  queryParams.value.pageNum = 1;
  checkedIds.value = [];
});

onMounted(() => {
  void load();
  void loadCounts();
});
</script>

<style scoped src="../../mine/sailWorkbenchList.css"></style>
<style scoped>
.sf-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
}
.sf-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-side__item {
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
.sf-side__item em {
  font-style: normal;
  color: #3b82f6;
  font-size: 12px;
}
.sf-side__item.is-active {
  background: #e8f1ff;
  color: #1d4ed8;
  font-weight: 600;
}
.sf-side__note {
  margin: 0;
  font-size: 12px;
  line-height: 1.5;
  color: #9aa2b1;
}
.sf-list-alert {
  margin-bottom: 10px;
}
</style>
