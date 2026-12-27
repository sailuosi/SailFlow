<template>
  <div class="sf-surr-setup" v-loading="loading">
    <header class="sf-surr-setup__head">
      <h3>委托规则</h3>
      <span>{{ filtered.length }} 条</span>
    </header>
    <div v-if="filtered.length" class="sf-surr-grid">
      <article
        v-for="row in filtered"
        :key="rowId(row)"
        class="sf-surr-card"
        :class="{ 'is-off': !isEnabled(row) }"
      >
        <div class="sf-surr-card__top">
          <div class="sf-surr-card__icon" :class="deptLabel(row) === '不限部门' ? 'is-default' : 'is-dept'">
            {{ glyphOf(agentName(row)) }}
          </div>
          <div>
            <div class="sf-surr-card__name">{{ agentName(row) }}</div>
            <div class="sf-surr-card__meta">{{ agentId(row) }} · {{ deptLabel(row) === '不限部门' ? '默认规则' : '部门规则' }}</div>
          </div>
          <el-switch
            :model-value="isEnabled(row)"
            @change="() => toggleEnabled(row)"
          />
        </div>
        <div class="sf-surr-card__tags">
          <span class="sf-surr-tag" :class="'is-' + statusOf(row)">{{ statusLabel(row) }}</span>
          <span class="sf-surr-tag">{{ processLabel(processIdOf(row)) }}</span>
          <span class="sf-surr-tag">{{ deptLabel(row) }}</span>
        </div>
        <div class="sf-surr-card__window">
          <span>{{ timeText(row) }}</span>
          <em>{{ remainText(row) }}</em>
        </div>
        <div class="sf-surr-card__meta">提醒：{{ notifyText(row) }}</div>
        <div class="sf-surr-card__actions">
          <el-button link type="primary" @click="openEdit(row)">编辑</el-button>
          <el-button link type="danger" @click="onDelete(row)">删除</el-button>
        </div>
      </article>
    </div>
    <el-empty v-else :description="mlist.length ? '没有符合条件的委托规则' : '暂无委托规则'" :image-size="72" />

    <el-drawer
      v-model="editVisible"
      :title="form.id ? '编辑委托' : '新增委托'"
      size="440px"
      destroy-on-close
    >
      <p class="sf-surr-drawer__lead">代理人、时间范围必填。部门留空即为默认规则。</p>
      <el-form label-position="top">
        <el-form-item label="代理人" required>
          <SailScopePicker
            v-model="agentPerformers"
            :multiple="false"
            variant="box"
            placeholder="姓名/编号/层级，空格多条件"
            :seed-users="agentSeed"
            @update:model-value="onAgentPerformers"
          />
        </el-form-item>
        <el-form-item label="发起人所在部门">
          <el-tree-select
            v-model="form.deptIds"
            :data="orgTree"
            multiple
            filterable
            clearable
            check-strictly
            show-checkbox
            node-key="id"
            :props="{ label: 'label', children: 'children', value: 'id' }"
            placeholder="空=默认代理（不限部门）"
            style="width: 100%"
          />
          <div class="sf-help">有部门时优先于默认代理；按流程发起人所属部门匹配</div>
        </el-form-item>
        <el-form-item label="流程类型">
          <el-select
            v-model="form.processId"
            clearable
            filterable
            placeholder="空=全部流程"
            style="width: 100%"
          >
            <el-option
              v-for="p in processOptions"
              :key="p.id"
              :label="p.name"
              :value="p.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="时间范围" required>
          <el-date-picker
            v-model="form.range"
            type="datetimerange"
            range-separator="至"
            start-placeholder="开始时间"
            end-placeholder="结束时间"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item label="提醒相关人员">
          <SailScopePicker
            v-model="notifyPerformers"
            :multiple="true"
            variant="box"
            placeholder="可选，重置/变更时通知"
            :seed-users="notifySeed"
            @update:model-value="onNotifyPerformers"
          />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="form.enabled" :active-value="1" :inactive-value="0" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import { getProcessListSimple } from '@sail/api/process';
import { getUnitScopeContext } from '@sail/api/unitScope';
import request from '@/utils/requestAPI6.js';
import {
  deleteSurrogate,
  queryMySurrogatePage,
  resetSurrogate,
  saveSurrogate,
  setSurrogateEnabled
} from '@sail/api/surrogate';
import { formatTime } from '@sail/utils/formatTime';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';

const props = defineProps<{
  keyword: string;
  statusFilter: string;
  processFilter: string | null;
}>();

const emit = defineEmits<{
  change: [payload: { rules: Record<string, unknown>[]; processes: Array<{ id: string; name: string }> }];
}>();

defineOptions({ name: 'SailSurrogateSetupPanel' });

const loading = ref(false);
const saving = ref(false);
const mlist = ref<Record<string, unknown>[]>([]);
const editVisible = ref(false);
const agentPerformers = ref<any[]>([]);
const notifyPerformers = ref<any[]>([]);
const processOptions = ref<Array<{ id: string; name: string }>>([]);
const processNameMap = ref<Record<string, string>>({});
const orgFlat = ref<Array<{ id: string; parentId?: string | null; name: string; orgNo: string }>>([]);
const orgTree = ref<any[]>([]);
const orgById = ref<Record<string, { id: string; name: string; orgNo: string }>>({});

const form = reactive({
  id: '',
  agentId: '',
  agentName: '',
  processId: '',
  deptIds: [] as string[],
  notifyUserIds: '',
  notifyUserNames: '',
  enabled: 1,
  range: null as Date[] | null
});

const agentSeed = computed(() =>
  form.agentId
    ? [{ UserId: form.agentId, UserName: form.agentName || form.agentId, Account: form.agentId }]
    : []
);

const notifySeed = computed(() => {
  const ids = splitCsv(form.notifyUserIds);
  const names = splitCsv(form.notifyUserNames);
  return ids.map((id, i) => ({
    UserId: id,
    UserName: names[i] || id,
    Account: id
  }));
});

function splitCsv(s: unknown) {
  if (!s) return [];
  return String(s)
    .split(/[,;，；]/)
    .map(x => x.trim())
    .filter(Boolean);
}

function rowId(row: Record<string, unknown>) {
  return String(pickField(row, 'Id', 'id') || '');
}
function agentId(row: Record<string, unknown>) {
  return String(pickField(row, 'AgentId', 'agentId') || '');
}
function agentName(row: Record<string, unknown>) {
  return String(pickField(row, 'AgentName', 'agentName') || agentId(row) || '-');
}
function processIdOf(row: Record<string, unknown>) {
  return String(pickField(row, 'ProcessId', 'processId') || '');
}
function isEnabled(row: Record<string, unknown>) {
  return Number(pickField(row, 'Enabled', 'enabled') ?? 1) === 1;
}

function onAgentPerformers(list: any[]) {
  const p = Array.isArray(list) ? list[0] : null;
  form.agentId = p?.UserId || '';
  form.agentName = p?.UserName || form.agentId;
}

function onNotifyPerformers(list: any[]) {
  const arr = Array.isArray(list) ? list : [];
  form.notifyUserIds = arr.map(p => p.UserId).filter(Boolean).join(',');
  form.notifyUserNames = arr.map(p => p.UserName || p.UserId).filter(Boolean).join(',');
}

function processLabel(pid: string) {
  if (!pid) return '全部流程';
  return processNameMap.value[pid] || pid;
}

function deptLabel(row: Record<string, unknown>) {
  const names = pickField(row, 'StarterDeptNames', 'starterDeptNames');
  if (names) return String(names);
  const codes = pickField(row, 'StarterDeptCodes', 'starterDeptCodes');
  return codes ? String(codes) : '不限部门';
}

function notifyText(row: Record<string, unknown>) {
  return String(pickField(row, 'NotifyUserNames', 'notifyUserNames') || pickField(row, 'NotifyUserIds', 'notifyUserIds') || '无');
}

function parseAt(raw: unknown) {
  if (!raw) return null;
  const d = new Date(String(raw));
  return Number.isNaN(d.getTime()) ? null : d;
}

function statusOf(row: Record<string, unknown>) {
  if (!isEnabled(row)) return 'off';
  const now = Date.now();
  const start = parseAt(pickField(row, 'StartAt', 'startAt'));
  const end = parseAt(pickField(row, 'EndAt', 'endAt'));
  if (start && now < start.getTime()) return 'soon';
  if (end && now > end.getTime()) return 'expired';
  if (end && (end.getTime() - now) / 86400000 <= 5) return 'ending';
  return 'active';
}

function statusLabel(row: Record<string, unknown>) {
  return ({ active: '生效中', ending: '即将到期', soon: '未开始', expired: '已过期', off: '已停用' } as Record<string, string>)[statusOf(row)];
}

function remainText(row: Record<string, unknown>) {
  const s = statusOf(row);
  if (s === 'off') return '已停用';
  if (s === 'soon') return '尚未开始';
  if (s === 'expired') return '已过期';
  const end = parseAt(pickField(row, 'EndAt', 'endAt'));
  if (!end) return '';
  const days = Math.max(0, Math.ceil((end.getTime() - Date.now()) / 86400000));
  return `还剩 ${days} 天`;
}

function timeText(row: Record<string, unknown>) {
  const s = formatTime(pickField(row, 'StartAt', 'startAt'));
  const e = formatTime(pickField(row, 'EndAt', 'endAt'));
  const a = s === '-' ? '' : s.slice(5, 16);
  const b = e === '-' ? '' : e.slice(5, 16);
  if (!a && !b) return '未设时间窗';
  return `${a || '—'} 至 ${b || '—'}`;
}

function glyphOf(name: string) {
  const hit = String(name || '').match(/[\u4e00-\u9fff]/);
  return hit ? hit[0] : (name || '?').slice(0, 1).toUpperCase();
}

const filtered = computed(() => {
  const kw = (props.keyword || '').trim().toLowerCase();
  return mlist.value.filter(row => {
    if (kw) {
      const blob = [agentName(row), agentId(row), processLabel(processIdOf(row)), deptLabel(row), notifyText(row)]
        .join(' ')
        .toLowerCase();
      if (!blob.includes(kw)) return false;
    }
    if (props.statusFilter && props.statusFilter !== 'all') {
      const s = statusOf(row);
      if (props.statusFilter === 'active') {
        if (s !== 'active' && s !== 'ending') return false;
      } else if (s !== props.statusFilter) return false;
    }
    if (props.processFilter !== null && processIdOf(row) !== props.processFilter) return false;
    return true;
  });
});

function emitChange() {
  emit('change', { rules: mlist.value, processes: processOptions.value });
}

function buildOrgTree(flat: Array<{ id: string; parentId?: string | null; name: string; orgNo: string }>) {
  const map: Record<string, any> = {};
  flat.forEach(n => {
    map[n.id] = { id: n.id, label: n.name || n.orgNo || n.id, orgNo: n.orgNo || '', children: [] };
  });
  const roots: any[] = [];
  flat.forEach(n => {
    const node = map[n.id];
    const parentId = n.parentId;
    if (parentId && map[parentId]) map[parentId].children.push(node);
    else roots.push(node);
  });
  const prune = (nodes: any[]): any[] =>
    nodes.map(n => {
      const children = n.children?.length ? prune(n.children) : undefined;
      return children?.length ? { ...n, children } : { id: n.id, label: n.label, orgNo: n.orgNo };
    });
  return prune(roots);
}

function applyOrgs(list: Array<{ id: string; parentId?: string | null; name: string; orgNo: string }>) {
  orgFlat.value = list;
  const byId: Record<string, { id: string; name: string; orgNo: string }> = {};
  list.forEach(o => {
    byId[o.id] = o;
  });
  orgById.value = byId;
  orgTree.value = buildOrgTree(list);
}

function flattenOrgs(nodes: any[], parentId: string | null = null, out: Array<{ id: string; parentId?: string | null; name: string; orgNo: string }> = []) {
  for (const n of nodes || []) {
    const id = String(n?.Id ?? n?.id ?? '').trim();
    if (!id) continue;
    out.push({
      id,
      parentId: (n?.Pid ?? n?.pid ?? n?.parentId ?? parentId) || null,
      name: String(n?.Name ?? n?.name ?? n?.label ?? id),
      orgNo: String(n?.Code ?? n?.code ?? n?.OrgNo ?? n?.orgNo ?? '').trim()
    });
    flattenOrgs(n?.Children ?? n?.children ?? [], id, out);
  }
  return out;
}

async function loadOrgs() {
  try {
    const res = await getUnitScopeContext();
    const body = (res as any)?.Entity || (res as any)?.entity || res || {};
    const orgs = body.orgs || body.units || [];
    const list = (Array.isArray(orgs) ? orgs : [])
      .map((o: any) => ({
        id: String(o.id || o.Id || '').trim(),
        parentId: o.parentId || o.ParentId || null,
        name: String(o.name || o.Name || o.label || '').trim(),
        orgNo: String(o.orgNo || o.OrgNo || '').trim()
      }))
      .filter((o: { id: string }) => o.id);
    if (list.length) {
      applyOrgs(list);
      return;
    }
  } catch {
    /* 单位上下文无组织时回落 SysOrg 树 */
  }
  try {
    const tree = await request({ url: '/biz/sysorglist/tree', method: 'post' });
    const raw = Array.isArray(tree) ? tree : ((tree as any)?.Data ?? (tree as any)?.data ?? (tree as any)?.Entity ?? (tree as any)?.entity ?? []);
    applyOrgs(flattenOrgs(Array.isArray(raw) ? raw : []));
  } catch {
    applyOrgs([]);
  }
}

async function getlist() {
  loading.value = true;
  try {
    const res = await queryMySurrogatePage({ pageIndex: 1, pageSize: 200 });
    const r = unpackSailResult<Record<string, unknown>[]>(res);
    mlist.value = Array.isArray(r.entity) ? r.entity : [];
  } catch (err: any) {
    mlist.value = [];
    ElMessage.error(err?.message || String(err));
  } finally {
    loading.value = false;
    emitChange();
  }
}

async function reload() {
  await getlist();
}

async function loadProcesses() {
  try {
    const res = await getProcessListSimple();
    const r = unpackSailResult<Record<string, unknown>[]>(res);
    const list = Array.isArray(r.entity) ? r.entity : Array.isArray(res) ? (res as any[]) : [];
    const map: Record<string, string> = {};
    processOptions.value = list
      .map((row: any) => {
        const id = String(row.processId ?? row.ProcessId ?? row.id ?? row.Id ?? '').trim();
        const name = String(row.processName ?? row.ProcessName ?? row.name ?? row.Name ?? id).trim() || id;
        if (!id) return null;
        map[id] = name;
        return { id, name };
      })
      .filter(Boolean) as Array<{ id: string; name: string }>;
    processNameMap.value = map;
  } catch {
    processOptions.value = [];
  }
  emitChange();
}

function codesFromDeptIds(ids: string[]) {
  const codes: string[] = [];
  const names: string[] = [];
  (ids || []).forEach(id => {
    const n = orgById.value[id];
    if (!n) return;
    codes.push(n.orgNo || n.id);
    names.push(n.name || n.orgNo || n.id);
  });
  return { codes: codes.join(','), names: names.join(',') };
}

function deptIdsFromCodes(codesCsv: unknown) {
  const codes = splitCsv(codesCsv);
  if (!codes.length) return [];
  return orgFlat.value.filter(o => codes.includes(o.orgNo) || codes.includes(o.id)).map(o => o.id);
}

function openEdit(row?: Record<string, unknown>) {
  if (row) {
    form.id = rowId(row);
    form.agentId = agentId(row);
    form.agentName = agentName(row);
    form.processId = processIdOf(row);
    form.enabled = isEnabled(row) ? 1 : 0;
    form.notifyUserIds = String(pickField(row, 'NotifyUserIds', 'notifyUserIds') || '');
    form.notifyUserNames = String(pickField(row, 'NotifyUserNames', 'notifyUserNames') || '');
    form.deptIds = deptIdsFromCodes(pickField(row, 'StarterDeptCodes', 'starterDeptCodes'));
    const s = pickField(row, 'StartAt', 'startAt');
    const e = pickField(row, 'EndAt', 'endAt');
    form.range = s || e ? [s ? new Date(String(s)) : (null as any), e ? new Date(String(e)) : (null as any)] : null;
    agentPerformers.value = form.agentId ? [{ UserId: form.agentId, UserName: form.agentName || form.agentId }] : [];
    notifyPerformers.value = notifySeed.value.map(u => ({ UserId: u.UserId, UserName: u.UserName }));
  } else {
    form.id = '';
    form.agentId = '';
    form.agentName = '';
    form.processId = '';
    form.enabled = 1;
    form.range = null;
    form.deptIds = [];
    form.notifyUserIds = '';
    form.notifyUserNames = '';
    agentPerformers.value = [];
    notifyPerformers.value = [];
  }
  editVisible.value = true;
}

async function onSave() {
  if (!form.agentId) {
    ElMessage.warning('请选择代理人');
    return;
  }
  const range = form.range || [];
  if (!range[0] || !range[1]) {
    ElMessage.warning('请选择时间范围');
    return;
  }
  const { codes, names } = codesFromDeptIds(form.deptIds);
  saving.value = true;
  try {
    await saveSurrogate({
      Id: form.id || undefined,
      AgentId: form.agentId,
      AgentName: form.agentName || form.agentId,
      ProcessId: form.processId || null,
      StarterDeptCodes: codes || null,
      StarterDeptNames: names || null,
      NotifyUserIds: form.notifyUserIds || null,
      NotifyUserNames: form.notifyUserNames || null,
      Enabled: form.enabled,
      StartAt: range[0] || null,
      EndAt: range[1] || null,
      Weight: 1
    });
    ElMessage.success('已保存');
    editVisible.value = false;
    await getlist();
  } catch (err: any) {
    ElMessage.error(err?.message || String(err));
  } finally {
    saving.value = false;
  }
}

async function toggleEnabled(row: Record<string, unknown>) {
  const id = rowId(row);
  if (!id) return;
  try {
    await setSurrogateEnabled(id, !isEnabled(row));
    await getlist();
  } catch (err: any) {
    ElMessage.error(err?.message || String(err));
  }
}

async function onDelete(row: Record<string, unknown>) {
  const id = rowId(row);
  if (!id) return;
  try {
    await ElMessageBox.confirm('确认删除该代理？', '提示', { type: 'warning' });
  } catch {
    return;
  }
  try {
    await deleteSurrogate(id);
    ElMessage.success('已删除');
    await getlist();
  } catch (err: any) {
    ElMessage.error(err?.message || String(err));
  }
}

async function resetAll(notify: boolean) {
  try {
    await ElMessageBox.confirm(
      '将按当前生效规则同步您名下打开待办的代理人，是否继续？',
      '重置全部代理',
      { type: 'warning' }
    );
  } catch {
    return;
  }
  try {
    const res = await resetSurrogate(notify);
    const r = (res as any)?.Entity || (res as any)?.entity || res || {};
    const added = r.added ?? r.Added ?? 0;
    const removed = r.removed ?? r.Removed ?? 0;
    ElMessage.success(`已重置：新增 ${added}，撤消 ${removed}`);
    await getlist();
  } catch (err: any) {
    ElMessage.error(err?.message || String(err));
  }
}

watch(
  () => [props.keyword, props.statusFilter, props.processFilter],
  () => undefined
);

onMounted(async () => {
  await Promise.all([loadProcesses(), loadOrgs()]);
  await getlist();
});

defineExpose({ openEdit, reload, resetAll });
</script>

<style scoped>
.sf-surr-setup {
  min-height: 0;
}
.sf-surr-setup__head {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  margin-bottom: 10px;
}
.sf-surr-setup__head h3 {
  margin: 0;
  font-size: 14px;
}
.sf-surr-setup__head span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-surr-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: 12px;
}
.sf-surr-card {
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}
.sf-surr-card.is-off { opacity: 0.72; }
.sf-surr-card__top {
  display: grid;
  grid-template-columns: 42px 1fr auto;
  gap: 10px;
  align-items: start;
}
.sf-surr-card__icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
}
.sf-surr-card__icon.is-default { background: #0f7a6c; }
.sf-surr-card__icon.is-dept { background: #b86a12; }
.sf-surr-card__name {
  font-size: 15px;
  font-weight: 600;
}
.sf-surr-card__meta {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-surr-card__tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.sf-surr-tag {
  padding: 2px 7px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 11px;
}
.sf-surr-tag.is-active { background: #e5f5f1; color: #0f7a6c; }
.sf-surr-tag.is-ending { background: #fff3e2; color: #b86a12; }
.sf-surr-tag.is-soon { background: #e8f0ff; color: var(--oa-accent); }
.sf-surr-tag.is-expired,
.sf-surr-tag.is-off { background: #eef1f5; color: #7b8798; }
.sf-surr-card__window {
  display: flex;
  justify-content: space-between;
  gap: 8px;
  font-size: 12px;
  color: var(--el-text-color-regular);
}
.sf-surr-card__window em {
  font-style: normal;
  color: var(--el-text-color-secondary);
}
.sf-surr-card__actions {
  display: flex;
  justify-content: space-between;
  padding-top: 8px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
.sf-surr-drawer__lead {
  margin: 0 0 12px;
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.sf-help {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.3;
}
</style>
