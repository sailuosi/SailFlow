<script setup lang="ts">
import { computed, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  bucketByPriority,
  buttonDisplayName,
  buttonFlexOrder,
  buttonMatchesPlat,
  buttonMatchesRole,
  isButtonEnabled,
  isCustomButton,
  mergeButtonsSetting,
  resolveButtonElType,
  resolveButtonPriority,
  SAIL_BUTTON_OUTER_PRIORITY_MAX,
  type SailButtonSetting,
} from '@sail/bpmn/buttonsCatalog';
import { execCommand, type DemoButtonSetting, type DemoUser } from '../api/demo';

const props = defineProps<{
  taskId: string;
  activityId?: string;
  canHandle: boolean;
  assigneeRole?: number;
  buttonsSetting?: DemoButtonSetting[] | null;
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

/** 办理态可见的流程动词（不含只读门闩） */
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

async function promptComment(title: string, required = false) {
  try {
    const { value } = await ElMessageBox.prompt(required ? '办理意见（必填）' : '办理意见（可选）', title, {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      inputValue: props.comment || '',
      inputPlaceholder: '请输入意见',
      inputValidator: required ? (v) => (!!String(v || '').trim() ? true : '请填写意见') : undefined,
    });
    emit('update:comment', value || '');
    return value || '';
  } catch {
    return null;
  }
}

async function runVerb(verb: string, extra?: Record<string, unknown>) {
  loading.value = true;
  try {
    const res = await execCommand({
      taskId: props.taskId,
      verb,
      userId: props.currentUser.userId,
      userName: props.currentUser.userName,
      comment: props.comment || undefined,
      activityId: props.activityId,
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

async function onFlowClick(id: string) {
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
  if (id === 'Approve' || id === 'VoteSubmit') {
    const c = await promptComment(btnLabel(id), false);
    if (c === null) return;
    await runVerb(id === 'VoteSubmit' ? 'VoteSubmit' : 'Approve');
    return;
  }
  if (id === 'Reject' || id === 'SendBack') {
    const c = await promptComment(btnLabel(id), true);
    if (c === null) return;
    await runVerb(id);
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
</style>
