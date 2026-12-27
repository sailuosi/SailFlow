<template>
  <el-dialog
    :model-value="modelValue"
    :title="title"
    width="700px"
    align-center
    destroy-on-close
    :close-on-click-modal="false"
    @update:model-value="emit('update:modelValue', $event)"
  >
    <p class="sf-batch-dlg__hint">{{ hint }}</p>
    <div class="sf-batch-dlg__scroll">
      <section v-for="g in grouped.groups" :key="g.gid" class="sf-batch-dlg__group">
        <div class="sf-batch-dlg__group-head">
          <strong>{{ g.rows.length }} 条选项相同</strong>
          <el-button link type="primary" @click="toggleExpand(g.gid)">
            {{ expanded[g.gid] ? '收起' : '展开' }}
          </el-button>
        </div>
        <div v-if="expanded[g.gid]" class="sf-batch-dlg__acc">
          <div v-for="row in g.rows" :key="row.id" class="sf-batch-dlg__acc-item">
            <button type="button" class="sf-batch-dlg__acc-title" @click="toggleAcc(row.id)">
              {{ row.title }}
            </button>
            <div v-if="accOpen[row.id]" class="sf-batch-dlg__acc-body">
              <p>本条跟随本组填写。拆出后可单独改。</p>
              <el-button size="small" @click="detach(row.id)">拆出折叠组</el-button>
            </div>
          </div>
        </div>
        <VerbFields
          v-if="groupDraft[g.gid]"
          :verb-id="verbId"
          :draft="groupDraft[g.gid]"
          :snap="g.rows[0].snap"
          :users="groupUsers[g.gid] || []"
          :nodes="nodesOf(g.rows[0].snap)"
          :comment-required="commentRequired(g.rows[0].snap)"
          :attitude-required="attitudeRequired(g.rows[0].snap)"
          :needs-pick="needsPick(g.rows[0].snap, groupDraft[g.gid])"
          group-mode
          :group-blocked="groupPickBlocked(g)"
          @change="d => onGroupChange(g, d)"
        />
        <p v-if="groupPickBlocked(g)" class="sf-batch-dlg__warn">
          本组候选人没有交集，请拆出后逐条选择。
        </p>
      </section>

      <section v-for="row in grouped.singles" :key="row.id" class="sf-batch-dlg__single">
        <strong>{{ row.title }}</strong>
        <VerbFields
          v-if="drafts[row.id]"
          :verb-id="verbId"
          :draft="drafts[row.id]"
          :snap="row.snap"
          :users="itemUsers[row.id] || []"
          :nodes="nodesOf(row.snap)"
          :comment-required="commentRequired(row.snap)"
          :attitude-required="attitudeRequired(row.snap)"
          :needs-pick="needsPick(row.snap, drafts[row.id])"
          @change="d => (drafts[row.id] = d)"
        />
      </section>
    </div>
    <template #footer>
      <el-button @click="emit('update:modelValue', false)">取消</el-button>
      <el-button type="primary" @click="confirm">确定</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { getTaskActivityList, loadOpinionConditions, loadScopeCandidates } from '@sail/api/runtime';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import { resolveNextNodeScope } from '@sail/utils/nextNodeScope';
import { readRolePickSlots, validateRolePickBag } from '@sail/utils/rolePickSlots';
import type { SailBatchSnapshot } from '@sail/components/handle/loadSailBatchSnapshot';
import {
  approveAttitudeRequired,
  approveCommentRequired,
  attitudeOptionsOf,
  buttonNeedsPick,
  buttonScopeOf,
  buttonFlagOf,
  buttonSelectLimit,
  nextHopNeedsManualPick,
  nodeIdOf,
  nodeNameOf,
  nodeUsersOf,
  pickerScopeUnconstrained,
  SAIL_CONFIRM_VERBS
} from '@sail/components/handle/sailHandleVerbRules';
import { buildHandleCommandContext, type SailVerbDecision } from '@sail/components/handle/sailHandleVerbSubmit';
import { intersectUsers, liveBatchGroups } from '@sail/components/handle/sailBatchGroups';
import VerbFields from '@sail/components/handle/SailBatchVerbFields.vue';

defineOptions({ name: 'SailBatchVerbDialog' });

export type SailBatchDialogItem = {
  id: string;
  title: string;
  snap: SailBatchSnapshot;
  decision: SailVerbDecision | null;
};

const props = defineProps<{
  modelValue: boolean;
  verbId: string;
  verbLabel: string;
  items: SailBatchDialogItem[];
}>();

const emit = defineEmits<{
  'update:modelValue': [boolean];
  confirm: [Record<string, SailVerbDecision>];
}>();

const drafts = reactive<Record<string, SailVerbDecision>>({});
const groupDraft = reactive<Record<string, SailVerbDecision>>({});
const expanded = reactive<Record<string, boolean>>({});
const accOpen = reactive<Record<string, boolean>>({});
const detached = reactive<Record<string, boolean>>({});
const itemUsers = reactive<Record<string, Array<{ UserId: string; UserName: string }>>>({});
const groupUsers = reactive<Record<string, Array<{ UserId: string; UserName: string }>>>({});
const jumpNodes = ref<Record<string, Record<string, unknown>[]>>({});

const title = computed(() => `批量${props.verbLabel || props.verbId}`);
const hint = computed(() =>
  (SAIL_CONFIRM_VERBS as readonly string[]).includes(props.verbId)
    ? '确认后回填到批量面板，提交仍在面板底部。'
    : '选项相同的条目会合成一组，可一次填写。需要单独改某一条时，点展开后拆出。'
);

const grouped = computed(() =>
  liveBatchGroups(props.items, row => mergeKey(row), detached)
);

function emptyDraft(): SailVerbDecision {
  return {
    verbId: props.verbId,
    comment: '',
    attitude: '',
    activityId: '',
    performers: [],
    assistPerformers: [],
    informPerformers: [],
    signForwardType: 'SignForwardParallel'
  };
}

function nodesOf(snap: SailBatchSnapshot) {
  if (props.verbId === 'Approve' || props.verbId === 'VoteSubmit') return snap.nextNodes;
  if (props.verbId === 'SendBack') return snap.previousNodes;
  if (props.verbId === 'Jump') return jumpNodes.value[snap.taskId] || [];
  return [];
}

function commentRequired(snap: SailBatchSnapshot) {
  if (props.verbId === 'Approve' || props.verbId === 'VoteSubmit') {
    return approveCommentRequired({
      attitude: '',
      opinionPolicy: snap.opinionPolicy,
      buttonsSetting: snap.buttonsSetting,
      reasonRequire: snap.reasonRequire
    });
  }
  if (props.verbId === 'Reject') return buttonFlagOf(snap.buttonsSetting, 'Reject', 'commentRequire') ?? true;
  if (props.verbId === 'SendBack') return buttonFlagOf(snap.buttonsSetting, 'SendBack', 'commentRequire') ?? false;
  if (props.verbId === 'Acknowledge') return true;
  return false;
}

function attitudeRequired(snap: SailBatchSnapshot) {
  if (props.verbId !== 'Approve' && props.verbId !== 'VoteSubmit') return false;
  return approveAttitudeRequired({
    attitude: '',
    opinionPolicy: snap.opinionPolicy,
    buttonsSetting: snap.buttonsSetting
  });
}

function needsPick(snap: SailBatchSnapshot, draft?: { activityId?: string; signForwardType?: string }) {
  const id = props.verbId;
  if ((SAIL_CONFIRM_VERBS as readonly string[]).includes(id)) return false;
  if (id === 'Reject' || id === 'Acknowledge') return false;
  if (id === 'Approve' || id === 'VoteSubmit') {
    if (snap.isLastTask === false) return false;
    const node = snap.nextNodes.find(n => nodeIdOf(n) === (draft?.activityId || drafts[snap.taskId]?.activityId || nodeIdOf(snap.nextNodes[0])));
    const slots = readRolePickSlots(node);
    if (slots.length) return true;
    return nextHopNeedsManualPick(node, snap.isLastTask);
  }
  if (id === 'Jump') return true;
  if (id === 'SendBack') {
    const node =
      snap.previousNodes.find(n => nodeIdOf(n) === (draft?.activityId || drafts[snap.taskId]?.activityId)) ||
      snap.previousNodes[0];
    return readRolePickSlots(node).length > 0 || nodeUsersOf(node).length > 0;
  }
  if (id === 'Urge' || id === 'Copyto' || id === 'RemoveAssignee') return true;
  const pickId = id === 'SignForward' && draft?.signForwardType === 'AddAssignee' ? 'AddAssignee' : id;
  return buttonNeedsPick(snap.buttonsSetting, snap.assigneeRole, pickId === 'SignForward' ? 'SignForward' : pickId);
}

function hopUnconstrained(snap: SailBatchSnapshot, draft?: { activityId?: string }) {
  const nodes = nodesOf(snap);
  const node = nodes.find(n => nodeIdOf(n) === (draft?.activityId || drafts[snap.taskId]?.activityId)) || nodes[0];
  const resolved = resolveNextNodeScope(node);
  return pickerScopeUnconstrained(resolved.scopeType) && !resolved.seedUsers.length && !nodeUsersOf(node).length;
}

function verbUnconstrained(snap: SailBatchSnapshot, draft?: { signForwardType?: string }) {
  const id = props.verbId;
  if (id === 'Approve' || id === 'VoteSubmit' || id === 'SendBack' || id === 'Jump') return hopUnconstrained(snap, draft);
  if (id === 'RemoveAssignee' || id === 'Urge') return false;
  const pickId = id === 'SignForward' && draft?.signForwardType === 'AddAssignee' ? 'AddAssignee' : id;
  const scope = buttonScopeOf(snap.buttonsSetting, snap.assigneeRole, pickId);
  return pickerScopeUnconstrained(scope.scopeType);
}

function groupPickBlocked(g: { gid: string; rows: SailBatchDialogItem[] }) {
  const snap = g.rows[0].snap;
  const draft = groupDraft[g.gid];
  if (!needsPick(snap, draft)) return false;
  if (verbUnconstrained(snap, draft)) return false;
  return !(groupUsers[g.gid] || []).length;
}

function mergeKey(row: SailBatchDialogItem) {
  const snap = row.snap;
  const id = props.verbId;
  if (id === 'Approve' || id === 'VoteSubmit') {
    const attitudes = attitudeOptionsOf(snap.opinionPolicy)
      .map(a => a.code)
      .join(',');
    const nodes = snap.nextNodes.map(n => nodeIdOf(n)).join(',');
    return `${attitudes}|${nodes}|${snap.isLastTask !== false}`;
  }
  if (id === 'SendBack') return snap.previousNodes.map(n => nodeIdOf(n)).join(',');
  if (id === 'Jump') return (jumpNodes.value[snap.taskId] || []).map(n => nodeIdOf(n)).join(',');
  if (id === 'RemoveAssignee') {
    return snap.removableAssignees
      .map(u => String(u.UserId || u.userId || ''))
      .filter(Boolean)
      .sort()
      .join(',');
  }
  if (id === 'SignForward') {
    const scope = buttonScopeOf(snap.buttonsSetting, snap.assigneeRole, 'SignForward');
    return `${scope.scopeType}|${scope.params}`;
  }
  if (
    ['Transfer', 'Delegate', 'Consult', 'AddAssignee', 'AddAssist', 'AddInform', 'ChangeAssignee', 'Copyto'].includes(
      id
    )
  ) {
    const scope = buttonScopeOf(snap.buttonsSetting, snap.assigneeRole, id);
    return `${scope.scopeType}|${scope.params}|${buttonNeedsPick(snap.buttonsSetting, snap.assigneeRole, id)}`;
  }
  return id;
}

function seedDraft(item: SailBatchDialogItem) {
  const prev = item.decision && item.decision.verbId === props.verbId ? item.decision : null;
  const draft = prev ? { ...emptyDraft(), ...prev, performers: [...(prev.performers || [])] } : emptyDraft();
  if ((props.verbId === 'Approve' || props.verbId === 'VoteSubmit') && !draft.activityId) {
    draft.activityId = nodeIdOf(item.snap.nextNodes[0]);
  }
  if (props.verbId === 'SendBack' && !draft.activityId) {
    draft.activityId = nodeIdOf(item.snap.previousNodes[0]);
  }
  drafts[item.id] = draft;
}

async function loadScopeUsers(
  snap: SailBatchSnapshot,
  scopeType: string,
  params: string,
  activityId: string
) {
  try {
    const data = await loadScopeCandidates({
      ScopeType: scopeType,
      Params: params,
      ProcessId: String(pickField(snap.task, 'ProcessId', 'processId') || ''),
      Version: String(pickField(snap.task, 'Version', 'version') || '1'),
      ProcessInstanceId: snap.processInstanceId,
      ActivityId: activityId || String(pickField(snap.task, 'ActivityId', 'activityId') || '')
    });
    const packed = unpackSailResult<Record<string, unknown>>(data);
    const entity = (packed.entity || data?.Entity || data?.entity || data) as Record<string, unknown>;
    const unconstrained =
      pickField(entity, 'Unconstrained', 'unconstrained') === true ||
      pickField(entity, 'Unconstrained', 'unconstrained') === 'true';
    if (unconstrained) return [] as Array<{ UserId: string; UserName: string }>;
    const list = (pickField(entity, 'Candidates', 'candidates') as Record<string, unknown>[]) || [];
    return (Array.isArray(list) ? list : [])
      .map(u => ({
        UserId: String(pickField(u, 'UserId', 'userId', 'Account', 'account') || ''),
        UserName: String(pickField(u, 'UserName', 'userName', 'Name', 'name') || '')
      }))
      .filter(u => u.UserId)
      .map(u => ({ UserId: u.UserId, UserName: u.UserName || u.UserId }));
  } catch {
    return [] as Array<{ UserId: string; UserName: string }>;
  }
}

async function loadHopUsers(snap: SailBatchSnapshot, node: Record<string, unknown> | undefined) {
  const seeds = nodeUsersOf(node);
  if (seeds.length) return seeds;
  const resolved = resolveNextNodeScope(node);
  if (resolved.seedUsers.length) {
    return resolved.seedUsers.map(u => ({ UserId: u.UserId, UserName: u.UserName || u.UserId }));
  }
  if (pickerScopeUnconstrained(resolved.scopeType)) return [];
  return loadScopeUsers(snap, resolved.scopeType, resolved.scopeParams, nodeIdOf(node));
}

async function loadUsersFor(item: SailBatchDialogItem) {
  const snap = item.snap;
  if (props.verbId === 'Approve' || props.verbId === 'VoteSubmit') {
    const node = snap.nextNodes.find(n => nodeIdOf(n) === drafts[item.id]?.activityId) || snap.nextNodes[0];
    itemUsers[item.id] = await loadHopUsers(snap, node);
    return;
  }
  if (props.verbId === 'SendBack') {
    const node = snap.previousNodes.find(n => nodeIdOf(n) === drafts[item.id]?.activityId) || snap.previousNodes[0];
    itemUsers[item.id] = await loadHopUsers(snap, node);
    return;
  }
  if (props.verbId === 'Jump') {
    const node = (jumpNodes.value[snap.taskId] || []).find(n => nodeIdOf(n) === drafts[item.id]?.activityId);
    itemUsers[item.id] = await loadHopUsers(snap, node);
    return;
  }
  if (props.verbId === 'RemoveAssignee') {
    itemUsers[item.id] = snap.removableAssignees
      .map(u => ({
        UserId: String(u.UserId || u.userId || ''),
        UserName: String(u.UserName || u.userName || u.UserId || u.userId || '')
      }))
      .filter(u => u.UserId);
    return;
  }
  if (props.verbId === 'ChangeAssignee' || props.verbId === 'Urge') {
    itemUsers[item.id] = snap.currentAssignees
      .map(u => ({
        UserId: String(u.UserId || u.userId || ''),
        UserName: String(u.UserName || u.userName || u.UserId || u.userId || '')
      }))
      .filter(u => u.UserId);
    return;
  }
  const pickId =
    props.verbId === 'SignForward' && drafts[item.id]?.signForwardType === 'AddAssignee'
      ? 'AddAssignee'
      : props.verbId;
  const scope = buttonScopeOf(snap.buttonsSetting, snap.assigneeRole, pickId);
  if (pickerScopeUnconstrained(scope.scopeType)) {
    itemUsers[item.id] = [];
    return;
  }
  itemUsers[item.id] = await loadScopeUsers(
    snap,
    scope.scopeType,
    scope.params,
    String(pickField(snap.task, 'ActivityId', 'activityId') || '')
  );
}

async function refreshNextByAttitude(item: SailBatchDialogItem, attitude: string) {
  if (props.verbId !== 'Approve' && props.verbId !== 'VoteSubmit') return;
  try {
    const context = buildHandleCommandContext(item.snap, { attitude });
    const res = await loadOpinionConditions({
      Context: context,
      Attitude: attitude || undefined,
      AttitudeVarKey: 'opinionAttitude',
      IncludeNextNodes: true
    });
    const packed = unpackSailResult(res);
    if (!packed.ok) return;
    const extra = (res?.ExtraData ?? res?.extraData ?? packed.entity ?? {}) as Record<string, unknown>;
    const nodes = (extra.NextNodes ?? extra.nextNodes ?? []) as Record<string, unknown>[];
    if (Array.isArray(nodes)) item.snap.nextNodes = nodes;
  } catch {
    /* 态度刷新失败不挡填写 */
  }
}

function refreshGroupUsers() {
  for (const g of grouped.value.groups) {
    groupUsers[g.gid] = intersectUsers(g.rows.map(r => itemUsers[r.id] || []));
    if (!groupDraft[g.gid]) groupDraft[g.gid] = { ...drafts[g.rows[0].id] };
  }
}

async function prepare() {
  Object.keys(detached).forEach(k => delete detached[k]);
  Object.keys(expanded).forEach(k => delete expanded[k]);
  props.items.forEach(seedDraft);
  if (props.verbId === 'Jump') {
    const first = props.items[0]?.snap;
    if (first) {
      const data = await getTaskActivityList({
        ProcessId: String(pickField(first.task, 'ProcessId', 'processId') || ''),
        Version: String(pickField(first.task, 'Version', 'version') || '1')
      });
      const packed = unpackSailResult<Record<string, unknown>[]>(data);
      const list = Array.isArray(packed.entity) ? packed.entity : [];
      props.items.forEach(it => {
        jumpNodes.value[it.snap.taskId] = list;
      });
    }
  }
  if (needsPick(props.items[0]?.snap || ({} as SailBatchSnapshot), drafts[props.items[0]?.id]) || props.verbId === 'Urge') {
    await Promise.all(props.items.map(loadUsersFor));
  }
  refreshGroupUsers();
}

watch(
  () => props.modelValue,
  open => {
    if (open) void prepare();
  }
);

function toggleExpand(gid: string) {
  expanded[gid] = !expanded[gid];
}
function toggleAcc(id: string) {
  accOpen[id] = !accOpen[id];
}
function detach(id: string) {
  detached[id] = true;
  refreshGroupUsers();
}

async function onGroupChange(g: { gid: string; rows: SailBatchDialogItem[] }, draft: SailVerbDecision) {
  const prev = groupDraft[g.gid];
  groupDraft[g.gid] = draft;
  if (draft.attitude && draft.attitude !== prev?.attitude) {
    await Promise.all(g.rows.map(r => refreshNextByAttitude(r, draft.attitude || '')));
    await Promise.all(g.rows.map(loadUsersFor));
  } else if (draft.activityId && draft.activityId !== prev?.activityId) {
    await Promise.all(g.rows.map(loadUsersFor));
  } else if (draft.signForwardType && draft.signForwardType !== prev?.signForwardType) {
    await Promise.all(g.rows.map(loadUsersFor));
  }
  refreshGroupUsers();
}

function summarize(d: SailVerbDecision, snap: SailBatchSnapshot) {
  const bits = [props.verbLabel || d.verbId];
  if (d.attitude) {
    const hit = attitudeOptionsOf(snap.opinionPolicy).find(a => a.code === d.attitude);
    bits.push(hit?.label || d.attitude);
  }
  if (d.activityId) {
    const node = [...snap.nextNodes, ...snap.previousNodes, ...(jumpNodes.value[snap.taskId] || [])].find(
      n => nodeIdOf(n) === d.activityId
    );
    bits.push(nodeNameOf(node) || d.activityId);
  }
  if (d.performers?.length) bits.push(d.performers.map(p => p.UserName || p.UserId).join('、'));
  if (d.comment) bits.push(d.comment);
  return bits.join(' · ');
}

function validateOne(id: string, snap: SailBatchSnapshot, d: SailVerbDecision) {
  if (attitudeRequired(snap) && !d.attitude) return '请选择批示态度';
  if (commentRequired(snap) && !String(d.comment || '').trim()) return '请填写意见';
  if ((props.verbId === 'Approve' || props.verbId === 'VoteSubmit') && snap.isLastTask !== false) {
    if (snap.nextNodes.length && !d.activityId) return '请选择下一节点';
    const node = snap.nextNodes.find(n => nodeIdOf(n) === d.activityId);
    const slots = readRolePickSlots(node);
    const slotErr = validateRolePickBag(
      slots,
      d.performers || [],
      d.assistPerformers || [],
      d.informPerformers || [],
      nextHopNeedsManualPick(node, snap.isLastTask)
    );
    if (slotErr) return slotErr;
  }
  if ((props.verbId === 'SendBack' || props.verbId === 'Jump') && !d.activityId) return '请选择目标节点';
  if (props.verbId === 'SendBack' || props.verbId === 'Jump') {
    const node = nodesOf(snap).find(n => nodeIdOf(n) === d.activityId);
    const slots = readRolePickSlots(node);
    const slotErr = validateRolePickBag(
      slots,
      d.performers || [],
      d.assistPerformers || [],
      d.informPerformers || [],
      props.verbId === 'Jump' && !slots.length
    );
    if (slotErr) return slotErr;
  }
  const pickId = props.verbId === 'SignForward' && d.signForwardType === 'AddAssignee' ? 'AddAssignee' : props.verbId;
  if (needsPick(snap, d) && !['Approve', 'VoteSubmit', 'SendBack', 'Jump', 'Urge'].includes(props.verbId)) {
    const n = (d.performers || []).length;
    if (!n) return props.verbId === 'Copyto' ? '请选择抄送人' : '请选择办理人';
    if (!['Copyto', 'RemoveAssignee'].includes(props.verbId)) {
      const lim = buttonSelectLimit(snap.buttonsSetting, snap.assigneeRole, pickId);
      if (n < lim.min) return `至少选择 ${lim.min} 人`;
      if (lim.max > 0 && n > lim.max) return `最多选择 ${lim.max} 人`;
    }
  }
  if (props.verbId === 'Copyto' && !(d.performers || []).length) return '请选择抄送人';
  return '';
}

function confirm() {
  const out: Record<string, SailVerbDecision> = {};
  for (const g of grouped.value.groups) {
    const shared = groupDraft[g.gid] || drafts[g.rows[0].id];
    if (groupPickBlocked(g)) {
      ElMessage.warning('本组候选人没有交集，请拆出后逐条选择');
      return;
    }
    for (const row of g.rows) {
      const d = {
        ...shared,
        verbId: props.verbId,
        performers: [...(shared.performers || [])],
        assistPerformers: [...(shared.assistPerformers || [])],
        informPerformers: [...(shared.informPerformers || [])]
      };
      const err = validateOne(row.id, row.snap, d);
      if (err) {
        ElMessage.warning(`${row.title}：${err}`);
        return;
      }
      d.summary = summarize(d, row.snap);
      out[row.id] = d;
    }
  }
  for (const row of grouped.value.singles) {
    const d = { ...(drafts[row.id] || emptyDraft()), verbId: props.verbId };
    const err = validateOne(row.id, row.snap, d);
    if (err) {
      ElMessage.warning(`${row.title}：${err}`);
      return;
    }
    d.summary = summarize(d, row.snap);
    out[row.id] = d;
  }
  emit('confirm', out);
  emit('update:modelValue', false);
}
</script>

<style scoped>
.sf-batch-dlg__hint {
  margin: 0 0 10px;
  color: #4d5b70;
  font-size: 13px;
}
.sf-batch-dlg__scroll {
  max-height: 58vh;
  overflow: auto;
  display: grid;
  gap: 12px;
}
.sf-batch-dlg__group,
.sf-batch-dlg__single {
  border: 1px solid #e6e9f2;
  border-radius: 10px;
  padding: 12px;
}
.sf-batch-dlg__group-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}
.sf-batch-dlg__acc {
  display: grid;
  gap: 6px;
  margin-bottom: 10px;
}
.sf-batch-dlg__acc-item {
  background: #f6f8fb;
  border-radius: 8px;
  padding: 8px;
}
.sf-batch-dlg__acc-title {
  border: 0;
  background: transparent;
  padding: 0;
  cursor: pointer;
  font-weight: 600;
}
.sf-batch-dlg__warn {
  margin: 8px 0 0;
  color: #b86a12;
  font-size: 12px;
}
</style>
