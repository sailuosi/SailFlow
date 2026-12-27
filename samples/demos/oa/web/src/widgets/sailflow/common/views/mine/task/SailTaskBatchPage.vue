<template>
  <formcard :title="pageTitle" width="" flex stretch>
    <template #toolbar>
      <div class="sf-batch-toolbar">
        <el-button @click="goBack">返回待办</el-button>
      </div>
    </template>

    <div v-loading="loading" class="sf-batch-page">
      <el-dialog v-model="cohortVisible" title="选择批处理分组" width="520px" :close-on-click-modal="false">
        <p class="sf-batch-note">当前勾选来自不同流程或节点。请先选定一组，再拉取该组每条待办的办理按钮。</p>
        <el-radio-group v-model="pickedCohort" class="sf-batch-cohort">
          <el-radio v-for="g in cohorts" :key="g.key" :value="g.key" :label="g.key">
            {{ g.label }}（{{ g.ids.length }}）
          </el-radio>
          <el-radio v-if="transferCount >= 2" value="__transfer__" label="__transfer__">
            跨流程转办（{{ transferCount }}）
          </el-radio>
        </el-radio-group>
        <template #footer>
          <el-button @click="goBack">取消</el-button>
          <el-button type="primary" @click="enterPicked">进入批量办理</el-button>
        </template>
      </el-dialog>

      <template v-if="panelReady">
        <div class="sf-batch-bar">
          <el-popover placement="bottom-start" :width="380" trigger="click">
            <template #reference>
              <el-button class="sf-batch-help" text circle aria-label="办理说明">
                <el-icon><QuestionFilled /></el-icon>
              </el-button>
            </template>
            <div class="sf-batch-help__body">
              <p v-for="(line, i) in helpLines" :key="i">{{ line }}</p>
            </div>
          </el-popover>
          <div class="sf-batch-actions">
            <el-button
              v-for="v in toolbar.outer"
              :key="v.id"
              :type="v.type || undefined"
              :plain="v.plain"
              :link="v.link"
              :style="{ order: v.order }"
              @click="openVerb(v.id)"
            >
              {{ v.label }}
            </el-button>
            <el-dropdown
              v-if="toolbar.more.length"
              class="sf-batch-more"
              trigger="click"
              :style="{ order: toolbar.moreOrder }"
              @command="openVerb"
            >
              <el-button plain>
                更多
                <el-icon class="el-icon--right"><ArrowDown /></el-icon>
              </el-button>
              <template #dropdown>
                <el-dropdown-menu>
                  <el-dropdown-item v-for="it in toolbar.more" :key="it.id" :command="it.id">
                    {{ it.label }}
                  </el-dropdown-item>
                </el-dropdown-menu>
              </template>
            </el-dropdown>
          </div>
        </div>
        <p v-if="!commonVerbs.length" class="sf-batch-note">当前没有共同可用的流程按钮。</p>

        <div class="sf-batch-panel">
          <div class="sf-batch-list">
            <article
              v-for="row in panelRows"
              :key="row.id"
              class="sf-batch-card"
              :class="{ 'is-off': !row.enabled, 'is-focus': row.id === focusId }"
              @click="focusId = row.id"
            >
              <el-checkbox v-model="row.checked" @click.stop />
              <div class="sf-batch-card__body">
                <div class="sf-batch-card__title">{{ row.title }}</div>
                <div class="sf-batch-card__meta">{{ row.sub }}</div>
                <div class="sf-batch-card__decision">{{ decisionText(row) }}</div>
                <div v-if="row.snap.loadError || row.blockReason" class="sf-batch-card__warn">
                  {{ row.snap.loadError || row.blockReason }}
                </div>
                <div v-if="row.result" :class="row.result.ok ? 'is-ok' : 'is-fail'">{{ row.result.message }}</div>
              </div>
              <el-switch v-model="row.enabled" inline-prompt active-text="纳入" inactive-text="关闭" @click.stop />
            </article>
          </div>
          <div class="sf-batch-inspect">
            <SailBatchInspectPane
              v-if="focused"
              :snap="focused.snap"
              :tab="inspectTab"
              :included="focused.enabled"
              @update:tab="inspectTab = $event"
              @open-single="singleVisible = true"
            />
          </div>
        </div>

        <div class="sf-batch-submit">
          <strong>{{ submitSummary }}</strong>
          <el-button type="primary" :disabled="!canSubmit" :loading="submitting" @click="submitAll">
            {{ mode === 'transfer' ? '批量转办' : '批量提交' }}
          </el-button>
        </div>
      </template>
    </div>

    <SailBatchVerbDialog
      v-model="dialogVisible"
      :verb-id="dialogVerb"
      :verb-label="dialogLabel"
      :items="dialogItems"
      @confirm="onDialogConfirm"
    />

    <el-dialog v-model="singleVisible" title="单笔办理" width="860px" destroy-on-close>
      <SailOperationBar
        v-if="focused"
        :task="focused.snap.task"
        :process-instance="focused.snap.processInstance"
        :next-nodes="focused.snap.nextNodes"
        :previous-nodes="focused.snap.previousNodes"
        :form-values="focused.snap.formValues"
        :field-modes="focused.snap.fieldModes"
        :can-handle="focused.snap.canHandle"
        :show-approve="focused.snap.showApprove"
        :show-withdraw="focused.snap.showWithdraw"
        :show-resend="focused.snap.showResend"
        :show-close="focused.snap.showClose"
        :show-jump="focused.snap.showJump"
        :has-back-src="focused.snap.hasBackSrc"
        :is-last-task="focused.snap.isLastTask"
        :buttons-setting="focused.snap.buttonsSetting"
        :assignee-role="focused.snap.assigneeRole"
        :consult-pending="focused.snap.consultPending"
        :open-participant-count="focused.snap.openParticipantCount"
        :sign-enable="focused.snap.signEnable"
        :reason-require="focused.snap.reasonRequire"
        :opinion-policy="focused.snap.opinionPolicy"
        :removable-assignees="focused.snap.removableAssignees"
        :current-assignees="focused.snap.currentAssignees"
        layout="header"
        @done="onSingleDone"
      />
    </el-dialog>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { ArrowDown, QuestionFilled } from '@element-plus/icons-vue';
import { useRoute, useRouter } from 'vue-router';
import formcard from '@/ui/panels/formcard.vue';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { pickField } from '@sail/utils/sailResult';
import SailOperationBar from '@sail/components/handle/SailOperationBar.vue';
import SailBatchInspectPane from '@sail/components/handle/SailBatchInspectPane.vue';
import SailBatchVerbDialog, {
  type SailBatchDialogItem
} from '@sail/components/handle/SailBatchVerbDialog.vue';
import {
  cohortKeyOf,
  cohortLabelOf,
  loadSailBatchSnapshot,
  type SailBatchSnapshot
} from '@sail/components/handle/loadSailBatchSnapshot';
import { executeVerbDecision, type SailVerbDecision } from '@sail/components/handle/sailHandleVerbSubmit';
import { layoutHandleToolbarVerbs, verbLabelOf } from '@sail/components/handle/sailHandleVerbRules';

defineOptions({ name: 'SailTaskBatchPage' });

type PanelRow = {
  id: string;
  title: string;
  sub: string;
  enabled: boolean;
  checked: boolean;
  snap: SailBatchSnapshot;
  decision: SailVerbDecision | null;
  result: { ok: boolean; message: string } | null;
  blockReason: string;
};

const route = useRoute();
const router = useRouter();
const { userId, userName } = useSailCurrentUser();

const loading = ref(false);
const submitting = ref(false);
const snapshots = ref<SailBatchSnapshot[]>([]);
const panelRows = ref<PanelRow[]>([]);
const focusId = ref('');
const inspectTab = ref('form');
const cohortVisible = ref(false);
const pickedCohort = ref('');
const mode = ref<'node' | 'transfer'>('node');
const panelReady = ref(false);
const dialogVisible = ref(false);
const dialogVerb = ref('');
const dialogLabel = ref('');
const singleVisible = ref(false);

const focused = computed(() => panelRows.value.find(r => r.id === focusId.value) || panelRows.value[0] || null);

const cohorts = computed(() => {
  const map = new Map<string, { key: string; label: string; ids: string[] }>();
  for (const snap of snapshots.value) {
    const key = cohortKeyOf(snap);
    const hit = map.get(key) || { key, label: cohortLabelOf(snap), ids: [] };
    hit.ids.push(snap.taskId);
    map.set(key, hit);
  }
  return [...map.values()];
});

const transferCount = computed(
  () => snapshots.value.filter(s => !s.loadError && s.verbs.some(v => v.id === 'Transfer')).length
);

const pageTitle = computed(() => {
  if (mode.value === 'transfer') return '跨流程转办';
  const first = panelRows.value[0]?.snap;
  return first ? `批量办理 · ${cohortLabelOf(first)}` : '批量办理';
});

const helpLines = computed(() => {
  const lines = [
    mode.value === 'transfer'
      ? '跨流程、跨节点只做转办。没有转办的条目不进入共同按钮，也不能移交。'
      : '右侧可查看当前实例的审批详情、流程图、流程记录、关联流程和流程说明。',
    '关闭开关的条目不提交；勾选框只圈定本次弹窗范围。',
    '纳入提交的条目需先完成弹窗选择。底部只负责提交，不改各条动作。'
  ];
  if (!commonVerbs.value.length) {
    lines.unshift('当前没有共同可用的流程按钮。');
  } else {
    const names = commonVerbs.value.map(v => v.label).join('、');
    const more = toolbar.value.more.map(v => v.label);
    lines.unshift(more.length ? `共同可用：${names}。其中 ${more.join('、')} 在「更多」里。` : `共同可用：${names}。`);
  }
  return lines;
});

const eligibleRows = computed(() =>
  panelRows.value.filter(r => !r.snap.loadError && r.snap.canHandle && !r.result?.ok)
);

const commonVerbs = computed(() => {
  const rows = eligibleRows.value;
  if (!rows.length) return [] as { id: string; label: string }[];
  let ids = rows[0].snap.verbs.map(v => v.id);
  for (const row of rows.slice(1)) {
    const set = new Set(row.snap.verbs.map(v => v.id));
    ids = ids.filter(id => set.has(id));
  }
  if (mode.value === 'transfer') ids = ids.filter(id => id === 'Transfer');
  const first = rows[0].snap;
  const allBack = rows.every(r => r.snap.hasBackSrc && r.snap.canHandle);
  return ids.map(id => {
    let label = verbLabelOf(id, first.buttonsSetting, first.assigneeRole);
    if (id === 'Approve' && allBack) label = '正常发送';
    if (id === 'Resend' && allBack) label = '返送退回人';
    return { id, label };
  });
});

const toolbar = computed(() => {
  const first = eligibleRows.value[0]?.snap;
  return layoutHandleToolbarVerbs(
    commonVerbs.value,
    first?.buttonsSetting,
    first?.assigneeRole
  );
});

const includedRows = computed(() => panelRows.value.filter(r => r.enabled && !r.result?.ok));

const canSubmit = computed(() => {
  const rows = includedRows.value;
  return rows.length > 0 && rows.every(r => !!r.decision);
});

const submitSummary = computed(() => {
  const n = includedRows.value.length;
  const pending = includedRows.value.filter(r => !r.decision).length;
  if (!n) return '没有纳入提交的条目';
  if (pending) return `纳入 ${n} 条，尚有未完成弹窗选择`;
  return `纳入 ${n} 条，可以提交`;
});

const dialogItems = computed((): SailBatchDialogItem[] => {
  const verb = dialogVerb.value;
  return panelRows.value
    .filter(r => r.checked && r.enabled && !r.result?.ok && r.snap.verbs.some(v => v.id === verb))
    .filter(r => !(verb === 'Approve' || verb === 'VoteSubmit') || !r.snap.approveBlockReason)
    .map(r => ({ id: r.id, title: r.title, snap: r.snap, decision: r.decision }));
});

function taskTitle(snap: SailBatchSnapshot) {
  return (
    String(pickField(snap.processInstance || {}, 'Title', 'title') || '') ||
    String(pickField(snap.task, 'Title', 'title') || '') ||
    snap.taskId
  );
}

function rowSub(snap: SailBatchSnapshot) {
  const starter = String(pickField(snap.processInstance || {}, 'CreatedUserName', 'createdUserName') || '-');
  const node = String(pickField(snap.task, 'ActivityName', 'activityName') || '-');
  return `${starter} · ${node}`;
}

function decisionText(row: PanelRow) {
  if (row.result?.ok) return '已办理';
  if (row.decision?.summary) return row.decision.summary;
  if (!row.enabled) return '不纳入提交';
  return '尚未选择办理动作';
}

function parseRefs() {
  const raw = String(route.query.tasks || route.query.taskIds || '').trim();
  return raw
    .split(',')
    .map(s => s.trim())
    .filter(Boolean)
    .map(part => {
      const [taskId, processInstanceId] = part.split(':');
      return { taskId: taskId || '', processInstanceId: processInstanceId || '' };
    })
    .filter(x => x.taskId);
}

function buildRows(list: SailBatchSnapshot[]) {
  panelRows.value = list.map(snap => ({
    id: snap.taskId,
    title: taskTitle(snap),
    sub: rowSub(snap),
    enabled: !snap.loadError && snap.canHandle,
    checked: true,
    snap,
    decision: null,
    result: null,
    blockReason: snap.consultPending ? '沟通未完成，审批已锁定' : snap.canHandle ? '' : '当前不可办理'
  }));
  focusId.value = panelRows.value[0]?.id || '';
  inspectTab.value = 'form';
  panelReady.value = true;
}

async function loadAll() {
  const refs = parseRefs();
  if (!refs.length) {
    window.$message?.warning?.('请先选择待办');
    goBack();
    return;
  }
  loading.value = true;
  try {
    snapshots.value = await Promise.all(
      refs.map(r => loadSailBatchSnapshot(r.taskId, r.processInstanceId, userId.value))
    );
    if (cohorts.value.length <= 1) {
      mode.value = 'node';
      buildRows(snapshots.value);
      return;
    }
    pickedCohort.value = cohorts.value[0]?.key || '';
    cohortVisible.value = true;
  } finally {
    loading.value = false;
  }
}

function enterPicked() {
  cohortVisible.value = false;
  if (pickedCohort.value === '__transfer__') {
    mode.value = 'transfer';
    buildRows(snapshots.value.filter(s => s.verbs.some(v => v.id === 'Transfer')));
    return;
  }
  mode.value = 'node';
  buildRows(snapshots.value.filter(s => cohortKeyOf(s) === pickedCohort.value));
}

function openVerb(id: string) {
  dialogVerb.value = id;
  dialogLabel.value = commonVerbs.value.find(v => v.id === id)?.label || id;
  if (!dialogItems.value.length) {
    window.$message?.warning?.('勾选范围内没有可办理该动作的条目');
    return;
  }
  dialogVisible.value = true;
}

function onDialogConfirm(map: Record<string, SailVerbDecision>) {
  panelRows.value.forEach(row => {
    if (map[row.id]) row.decision = map[row.id];
  });
}

function onSingleDone() {
  const row = focused.value;
  if (!row) return;
  row.result = { ok: true, message: '已单笔办理' };
  row.enabled = false;
  singleVisible.value = false;
}

async function submitAll() {
  if (!canSubmit.value) return;
  submitting.value = true;
  try {
    for (const row of includedRows.value) {
      if (!row.decision) continue;
      try {
        const res = await executeVerbDecision(row.snap, row.decision, {
          userId: userId.value,
          userName: userName.value
        });
        row.result = res;
        if (res.ok) row.enabled = false;
      } catch (e: unknown) {
        row.result = { ok: false, message: e instanceof Error ? e.message : String(e) };
      }
    }
  } finally {
    submitting.value = false;
  }
}

function goBack() {
  void router.push('/sail/task-todo');
}

onMounted(() => {
  void loadAll();
});
</script>

<style scoped>
.sf-batch-page {
  height: 100%;
  min-height: 0;
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.sf-batch-note {
  margin: 0;
  color: #4d5b70;
  font-size: 13px;
}
.sf-batch-bar,
.sf-batch-submit {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  align-items: center;
}
.sf-batch-help {
  flex: 0 0 auto;
  color: #7b8798;
}
.sf-batch-help__body {
  display: grid;
  gap: 8px;
  color: #4d5b70;
  font-size: 13px;
  line-height: 1.5;
}
.sf-batch-help__body p {
  margin: 0;
}
.sf-batch-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  align-items: center;
}
.sf-batch-more {
  display: inline-flex;
}
.sf-batch-panel {
  flex: 1 1 auto;
  min-height: 0;
  display: grid;
  grid-template-columns: 340px 1fr;
  gap: 12px;
}
.sf-batch-list {
  overflow: auto;
  display: flex;
  flex-direction: column;
  gap: 8px;
}
.sf-batch-card {
  display: flex;
  gap: 8px;
  align-items: flex-start;
  border: 1px solid #e6e9f2;
  border-radius: 10px;
  padding: 10px;
  cursor: pointer;
  background: #fff;
}
.sf-batch-card.is-focus {
  border-color: #2f6fed;
}
.sf-batch-card.is-off {
  opacity: 0.55;
}
.sf-batch-card__body {
  flex: 1;
  min-width: 0;
}
.sf-batch-card__title {
  font-weight: 700;
}
.sf-batch-card__meta,
.sf-batch-card__decision {
  margin-top: 4px;
  font-size: 12px;
  color: #666;
}
.sf-batch-card__warn,
.is-fail {
  margin-top: 4px;
  color: #b4234a;
  font-size: 12px;
}
.is-ok {
  margin-top: 4px;
  color: #0f7a6c;
  font-size: 12px;
}
.sf-batch-inspect {
  min-width: 0;
  border: 1px solid #e6e9f2;
  border-radius: 10px;
  padding: 12px;
  overflow: auto;
}
.sf-batch-cohort {
  display: grid;
  gap: 8px;
}
.sf-batch-toolbar {
  display: flex;
  gap: 8px;
}
</style>
