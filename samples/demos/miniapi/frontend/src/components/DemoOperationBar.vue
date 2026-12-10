<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import {
  bucketByPriority,
  buttonDisplayName,
  buttonFlexOrder,
  buttonMatchesPlat,
  buttonMatchesRole,
  buttonSettingOf,
  isButtonEnabled,
  isCustomButton,
  mergeButtonsSetting,
  resolveButtonElType,
  resolveButtonPriority,
  SAIL_BUTTON_OUTER_PRIORITY_MAX,
  type SailButtonSetting,
} from '@sail/bpmn/buttonsCatalog';
import {
  execCommand,
  type DemoButtonSetting,
  type DemoNextNode,
  type DemoUser,
} from '../api/demo';

const HURRY_OPTIONS = [
  { value: 0, label: '无' },
  { value: 1, label: '平急' },
  { value: 2, label: '加急' },
  { value: 3, label: '特急' },
  { value: 4, label: '特提' },
];

const REMIND_WAY_OPTIONS = [
  { value: 'sms', label: '短信' },
  { value: 'mail', label: '邮件' },
  { value: 'app', label: 'APP' },
];

const ATTITUDE_OPTIONS = [
  { code: 'Yes', label: '同意' },
  { code: 'No', label: '不同意' },
  { code: 'None', label: '弃权' },
];

const props = defineProps<{
  taskId: string;
  activityId?: string;
  canHandle: boolean;
  assigneeRole?: number;
  buttonsSetting?: DemoButtonSetting[] | null;
  nextNodes?: DemoNextNode[] | null;
  comment?: string;
  users: DemoUser[];
  currentUser: DemoUser;
  readonly?: boolean;
}>();

const emit = defineEmits<{
  done: [];
  refresh: [];
  back: [];
  'update:comment': [string];
}>();

const loading = ref(false);

const approveVisible = ref(false);
const approveComment = ref('');
const attitude = ref('');
const approveHurry = ref(0);
const approveTips = ref('');
const approveRemindWays = ref<string[]>([]);
const selectedActivityId = ref('');
const selectedPerformerIds = ref<string[]>([]);

const signVisible = ref(false);
const signForwardType = ref('SignForwardParallel');
const signUserIds = ref<string[]>([]);
const transferVisible = ref(false);
const transferUserId = ref('');

const assigneeRoleNum = computed(() => {
  const n = Number(props.assigneeRole ?? 0);
  return Number.isFinite(n) ? n : 0;
});

const buttons = computed(() =>
  mergeButtonsSetting((props.buttonsSetting || []) as SailButtonSetting[]).filter(
    (b) => buttonMatchesPlat(b, 'pc') && buttonMatchesRole(b, assigneeRoleNum.value),
  ),
);

const priorityBuckets = computed(() =>
  bucketByPriority(buttons.value, { assigneeRole: assigneeRoleNum.value }),
);

const nextNodes = computed(() => props.nextNodes || []);

const selectedNode = computed(() =>
  nextNodes.value.find((n) => n.activityId === selectedActivityId.value),
);

const needsNextHopPick = computed(() => nextNodes.value.length > 0);
const selectedNeedsPerformer = computed(() => !!selectedNode.value?.needsPerformer);

const approveCommentRequire = computed(() => {
  const hit = buttonSettingOf(buttons.value, 'Approve');
  return !!hit?.commentRequire;
});

const approveAttitudeRequire = computed(() => {
  const hit = buttonSettingOf(buttons.value, 'VoteSubmit') || buttonSettingOf(buttons.value, 'Approve');
  return !!hit?.attitudeRequire;
});

const showAttitudePicker = computed(
  () => approveAttitudeRequire.value || btnOn('VoteSubmit'),
);

function btnOn(id: string) {
  return isButtonEnabled(buttons.value, id);
}
function btnLabel(id: string) {
  return buttonDisplayName(buttons.value, id);
}
function btnOrder(id: string) {
  return buttonFlexOrder(buttons.value, id);
}
function btnType(id: string) {
  return resolveButtonElType(buttons.value, id, id === 'Approve' ? 'success' : '');
}
function btnPriority(id: string) {
  const hit = buttons.value.find((b) => b.id === id) || ({ id } as SailButtonSetting);
  return resolveButtonPriority(hit);
}
function isOuterBtn(id: string) {
  return btnPriority(id) <= SAIL_BUTTON_OUTER_PRIORITY_MAX;
}
function isTextBtn(id: string) {
  const p = btnPriority(id);
  return p >= 3 && p <= SAIL_BUTTON_OUTER_PRIORITY_MAX;
}
function btnPlain(id: string) {
  if (isTextBtn(id)) return false;
  return btnPriority(id) > 1;
}

function isVerbVisible(id: string): boolean {
  if (!props.canHandle || props.readonly) {
    return id === 'Refresh' || id === 'Back' || id === 'Print';
  }
  if (!btnOn(id)) return false;
  if (id === 'Acknowledge') return assigneeRoleNum.value === 1 || assigneeRoleNum.value === 2;
  if (id === 'Approve' || id === 'VoteSubmit' || id === 'Reject' || id === 'SendBack')
    return assigneeRoleNum.value === 0;
  return true;
}

const outerFlowButtons = computed(() => {
  const ids = ['Approve', 'VoteSubmit', 'SendBack', 'Resend', 'TakeOn', 'Acknowledge'];
  return ids
    .filter((id) => isVerbVisible(id) && isOuterBtn(id))
    .sort((a, b) => btnOrder(a) - btnOrder(b));
});

const outerCustomButtons = computed(() =>
  [...priorityBuckets.value.prominent, ...priorityBuckets.value.normal, ...priorityBuckets.value.weak]
    .filter(isCustomButton)
    .filter((b) => b.enable !== false && isVerbVisible(b.id)),
);

const moreMenuItems = computed(() => {
  const items: { id: string; label: string; custom?: boolean }[] = [];
  for (const b of priorityBuckets.value.more) {
    if (!isVerbVisible(b.id)) continue;
    if (isCustomButton(b)) {
      items.push({ id: b.id, label: b.displayName || b.id, custom: true });
      continue;
    }
    if (!btnOn(b.id)) continue;
    items.push({ id: b.id, label: btnLabel(b.id) });
  }
  return items;
});

const moreMenuOrder = computed(() => {
  if (!moreMenuItems.value.length) return 9999;
  return Math.min(...moreMenuItems.value.map((it) => btnOrder(it.id)));
});

watch(
  () => approveVisible.value,
  (open) => {
    if (!open) return;
    approveComment.value = props.comment || '';
    attitude.value = '';
    approveHurry.value = 0;
    approveTips.value = '';
    approveRemindWays.value = [];
    selectedPerformerIds.value = [];
    if (nextNodes.value.length === 1) {
      selectedActivityId.value = nextNodes.value[0].activityId;
    } else {
      selectedActivityId.value = '';
    }
  },
);

function setNextNode(id: string, checked: boolean) {
  selectedActivityId.value = checked ? id : '';
  selectedPerformerIds.value = [];
}

async function runVerb(verb: string, extra?: Record<string, unknown>) {
  loading.value = true;
  try {
    const res = await execCommand({
      taskId: props.taskId,
      verb,
      userId: props.currentUser.userId,
      userName: props.currentUser.userName,
      comment: (extra?.comment as string) ?? props.comment ?? undefined,
      activityId: (extra?.activityId as string) ?? props.activityId,
      ...(extra || {}),
    });
    if (!res.ok) {
      ElMessage.error(res.message || res.status || `${verb} 失败`);
      return false;
    }
    ElMessage.success(`${btnLabel(verb)}成功`);
    emit('done');
    return true;
  } catch (e: any) {
    ElMessage.error(e?.message || String(e));
    return false;
  } finally {
    loading.value = false;
  }
}

function openApproveDialog() {
  approveVisible.value = true;
}

async function onConfirmApprove() {
  if (approveAttitudeRequire.value && !attitude.value) {
    ElMessage.warning('请选择批示态度');
    return;
  }
  if (approveCommentRequire.value && !approveComment.value.trim()) {
    ElMessage.warning('请输入办理意见');
    return;
  }
  if (needsNextHopPick.value && nextNodes.value.length && !selectedActivityId.value) {
    ElMessage.warning('请选择下一节点');
    return;
  }
  if (selectedNeedsPerformer.value && !selectedPerformerIds.value.length) {
    ElMessage.warning('请选择下一办理人');
    return;
  }

  emit('update:comment', approveComment.value);

  const performers = selectedPerformerIds.value.map((uid) => {
    const u = props.users.find((x) => x.userId === uid);
    return { userId: uid, userName: u?.userName || uid };
  });

  const verb = btnOn('VoteSubmit') && showAttitudePicker.value ? 'VoteSubmit' : 'Approve';
  const ok = await runVerb(verb, {
    comment: approveComment.value || undefined,
    activityId: selectedActivityId.value || undefined,
    performers: performers.length ? performers : undefined,
    hurry: approveHurry.value || 0,
    tips: approveTips.value.trim() || undefined,
    remindWays: approveRemindWays.value.length ? [...approveRemindWays.value] : undefined,
    attitude: attitude.value || undefined,
  });
  if (ok) approveVisible.value = false;
}

async function onFlowClick(id: string) {
  if (id === 'Approve' || id === 'VoteSubmit') {
    openApproveDialog();
    return;
  }
  if (id === 'SignForward' || id === 'AddAssignee') {
    signForwardType.value = id === 'AddAssignee' ? 'AddAssignee' : 'SignForwardParallel';
    signUserIds.value = [];
    signVisible.value = true;
    return;
  }
  if (id === 'Transfer' || id === 'Delegate' || id === 'Consult') {
    transferUserId.value = '';
    transferVisible.value = true;
    return;
  }
  if (id === 'Reject' || id === 'SendBack') {
    approveComment.value = props.comment || '';
    if (!approveComment.value.trim()) {
      ElMessage.warning('请先在下方填写办理意见，或在通过弹窗中办理');
    }
    await runVerb(id, { comment: approveComment.value || props.comment || undefined });
    return;
  }
  await runVerb(id);
}

async function onMoreCommand(id: string) {
  await onFlowClick(id);
}

async function onCustom(id: string) {
  if (id === 'Refresh') {
    emit('refresh');
    return;
  }
  if (id === 'Back') {
    emit('back');
    return;
  }
  if (id === 'Print') {
    window.print();
    return;
  }
  ElMessage.info(`自定义按钮「${btnLabel(id)}」：demo 未接业务动作`);
}

async function onConfirmSign() {
  if (!signUserIds.value.length) {
    ElMessage.warning('请选择加签人');
    return;
  }
  const performers = signUserIds.value.map((uid) => {
    const u = props.users.find((x) => x.userId === uid);
    return { userId: uid, userName: u?.userName || uid };
  });
  const isAdd = signForwardType.value === 'AddAssignee';
  const ok = await runVerb(isAdd ? 'AddAssignee' : 'SignForward', {
    signForwardType: isAdd ? undefined : signForwardType.value,
    performers,
  });
  if (ok) signVisible.value = false;
}

async function onConfirmTransfer() {
  if (!transferUserId.value) {
    ElMessage.warning('请选择办理人');
    return;
  }
  const u = props.users.find((x) => x.userId === transferUserId.value);
  const ok = await runVerb('Transfer', {
    performers: [{ userId: transferUserId.value, userName: u?.userName || transferUserId.value }],
  });
  if (ok) transferVisible.value = false;
}
</script>

<template>
  <div class="demo-opbar">
    <div class="demo-opbar__btns">
      <template v-for="id in outerFlowButtons" :key="id">
        <el-button
          :type="btnType(id) || undefined"
          :plain="btnPlain(id)"
          :link="isTextBtn(id)"
          :loading="loading"
          :style="{ order: btnOrder(id) }"
          @click="onFlowClick(id)"
        >
          {{ btnLabel(id) }}
        </el-button>
      </template>

      <el-button
        v-for="b in outerCustomButtons"
        :key="b.id"
        :type="btnType(b.id) || undefined"
        :plain="btnPlain(b.id)"
        :link="isTextBtn(b.id)"
        :style="{ order: btnOrder(b.id) }"
        @click="onCustom(b.id)"
      >
        {{ b.displayName || b.id }}
      </el-button>

      <el-dropdown
        v-if="moreMenuItems.length"
        trigger="click"
        :style="{ order: moreMenuOrder }"
        @command="onMoreCommand"
      >
        <el-button :loading="loading">
          更多 <span class="demo-opbar__caret">▾</span>
        </el-button>
        <template #dropdown>
          <el-dropdown-menu>
            <el-dropdown-item v-for="it in moreMenuItems" :key="it.id" :command="it.id">
              {{ it.label }}
            </el-dropdown-item>
          </el-dropdown-menu>
        </template>
      </el-dropdown>
    </div>

    <!-- 通过 / 票签：二级办理弹窗（对齐宿主） -->
    <el-dialog
      v-model="approveVisible"
      :title="btnLabel(btnOn('VoteSubmit') && showAttitudePicker ? 'VoteSubmit' : 'Approve')"
      width="640px"
      align-center
      destroy-on-close
      :close-on-click-modal="false"
    >
      <el-form label-position="top" @submit.prevent>
        <el-form-item
          v-if="showAttitudePicker"
          :label="approveAttitudeRequire ? '批示态度（必选）' : '批示态度'"
          :required="approveAttitudeRequire"
        >
          <el-radio-group v-model="attitude">
            <el-radio v-for="a in ATTITUDE_OPTIONS" :key="a.code" :value="a.code">
              {{ a.label }}
            </el-radio>
          </el-radio-group>
        </el-form-item>

        <el-form-item :label="approveCommentRequire ? '办理意见（必填）' : '办理意见'">
          <el-input
            v-model="approveComment"
            type="textarea"
            :rows="3"
            :placeholder="approveCommentRequire ? '请输入办理意见' : '请输入办理意见（可选）'"
          />
          <div class="demo-opbar__phrases">
            <el-button
              v-for="p in ['同意', '拟同意', '请阅', '请悉']"
              :key="p"
              size="small"
              link
              type="primary"
              @click="approveComment = approveComment ? `${approveComment}${p}` : p"
            >
              {{ p }}
            </el-button>
          </div>
        </el-form-item>

        <div v-if="needsNextHopPick" class="demo-opbar__succ">
          <div class="demo-opbar__succ-lab">
            <span class="req">*</span>后继活动
          </div>
          <div
            v-for="n in nextNodes"
            :key="n.activityId"
            class="demo-opbar__succ-block"
          >
            <el-checkbox
              :model-value="selectedActivityId === n.activityId"
              @change="(v: string | number | boolean) => setNextNode(n.activityId, !!v)"
            >
              {{ n.activityName || n.activityId }}
              <el-tag v-if="!n.needsPerformer" size="small" type="info" effect="plain">无需选人</el-tag>
            </el-checkbox>
            <div
              v-if="selectedActivityId === n.activityId && n.needsPerformer"
              class="demo-opbar__succ-pick"
            >
              <el-select
                v-model="selectedPerformerIds"
                multiple
                filterable
                placeholder="选择下一办理人"
                style="width: 100%"
              >
                <el-option
                  v-for="u in users"
                  :key="u.userId"
                  :label="`${u.userName} (${u.userId})`"
                  :value="u.userId"
                />
              </el-select>
            </div>
          </div>
          <el-empty v-if="!nextNodes.length" description="暂无后继节点（将按引擎默认占位提交）" :image-size="48" />
        </div>

        <div class="demo-opbar__meta">
          <el-form-item label="办理缓急">
            <el-select v-model="approveHurry" style="width: 100%" placeholder="无">
              <el-option
                v-for="o in HURRY_OPTIONS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="提醒方式">
            <el-select
              v-model="approveRemindWays"
              multiple
              clearable
              style="width: 100%"
              placeholder="可选"
            >
              <el-option
                v-for="o in REMIND_WAY_OPTIONS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="提醒内容">
            <el-input
              v-model="approveTips"
              maxlength="500"
              show-word-limit
              clearable
              placeholder="下一办理人打开待办时可见"
            />
          </el-form-item>
        </div>
      </el-form>
      <template #footer>
        <el-button @click="approveVisible = false">取消</el-button>
        <el-button type="success" :loading="loading" @click="onConfirmApprove">
          {{ btnLabel(btnOn('VoteSubmit') && showAttitudePicker ? 'VoteSubmit' : 'Approve') }}
        </el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="signVisible" title="加签" width="480px" destroy-on-close>
      <el-form label-width="88px">
        <el-form-item label="加签类型">
          <el-radio-group v-model="signForwardType">
            <el-radio value="SignForwardParallel">并加签</el-radio>
            <el-radio value="SignForwardBefore">前加签</el-radio>
            <el-radio value="SignForwardBehind">后加签</el-radio>
            <el-radio v-if="btnOn('AddAssignee')" value="AddAssignee">普通加人</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item :label="signForwardType === 'AddAssignee' ? '办理人' : '加签人'" required>
          <el-select v-model="signUserIds" multiple filterable placeholder="选择人员" style="width: 100%">
            <el-option
              v-for="u in users"
              :key="u.userId"
              :label="`${u.userName} (${u.userId})`"
              :value="u.userId"
              :disabled="u.userId === currentUser.userId"
            />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="signVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onConfirmSign">
          {{ signForwardType === 'AddAssignee' ? '确认加人' : '确认加签' }}
        </el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="transferVisible" title="转办" width="420px" destroy-on-close>
      <el-form label-width="88px">
        <el-form-item label="办理人" required>
          <el-select v-model="transferUserId" filterable placeholder="选择人员" style="width: 100%">
            <el-option
              v-for="u in users"
              :key="u.userId"
              :label="`${u.userName} (${u.userId})`"
              :value="u.userId"
              :disabled="u.userId === currentUser.userId"
            />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="transferVisible = false">取消</el-button>
        <el-button type="primary" :loading="loading" @click="onConfirmTransfer">确认转办</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<style scoped>
.demo-opbar__btns {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  align-items: center;
}
.demo-opbar__caret {
  margin-left: 0.15rem;
  font-size: 0.75rem;
}
.demo-opbar__phrases {
  margin-top: 0.35rem;
  display: flex;
  flex-wrap: wrap;
  gap: 0.25rem;
}
.demo-opbar__succ {
  margin: 0.5rem 0 1rem;
  padding: 0.75rem;
  background: #f8fafc;
  border-radius: 8px;
}
.demo-opbar__succ-lab {
  font-size: 0.9rem;
  color: #374151;
  margin-bottom: 0.5rem;
}
.demo-opbar__succ-lab .req {
  color: #ef4444;
  margin-right: 0.2rem;
}
.demo-opbar__succ-block {
  margin-bottom: 0.5rem;
}
.demo-opbar__succ-pick {
  margin: 0.4rem 0 0 1.5rem;
}
.demo-opbar__meta {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.5rem 1rem;
}
.demo-opbar__meta .el-form-item:last-child {
  grid-column: 1 / -1;
}
@media (max-width: 640px) {
  .demo-opbar__meta {
    grid-template-columns: 1fr;
  }
}
</style>
