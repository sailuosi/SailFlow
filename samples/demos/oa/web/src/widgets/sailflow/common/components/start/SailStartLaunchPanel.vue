<template>
  <div class="sf-start-launch">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-start-launch__alert" />
    <el-form label-width="100px" @submit.prevent>
      <template v-if="nextNodes.length">
        <el-form-item label="后继活动" required>
          <div class="sf-start-launch__succ">
            <div v-for="n in nextNodes" :key="nodeId(n)" class="sf-start-launch__block">
              <el-checkbox
                :model-value="nextActivityId === nodeId(n)"
                @change="(v: string | number | boolean) => setNextNode(nodeId(n), !!v)"
              >
                <span
                  class="sf-start-launch__name"
                  :class="{ 'is-on': nextActivityId === nodeId(n) }"
                >
                  {{ nodeName(n) }}
                </span>
              </el-checkbox>
              <div
                v-if="nextActivityId === nodeId(n) && showHostPick"
                class="sf-start-launch__pick"
              >
                <div v-if="hasRolePickSlots" class="sf-start-launch__role">主办</div>
                <SailScopePicker
                  v-model="nextPerformers"
                  variant="box"
                  :required="needsManualPick"
                  :scope-type="hostPickScope.scopeType"
                  :scope-params="hostPickScope.scopeParams"
                  :seed-users="hostPickScope.seedUsers"
                  :context="startScopeContext"
                  :target-activity-id="nextActivityId"
                />
              </div>
              <div
                v-if="nextActivityId === nodeId(n) && assistPickSlot"
                class="sf-start-launch__pick"
              >
                <div class="sf-start-launch__role">协办</div>
                <SailScopePicker
                  v-model="assistPerformers"
                  variant="box"
                  :required="assistPickSlot.required"
                  :scope-type="assistPickScope.scopeType"
                  :scope-params="assistPickScope.scopeParams"
                  :seed-users="assistPickScope.seedUsers"
                  :context="startScopeContext"
                  :target-activity-id="nextActivityId"
                />
              </div>
              <div
                v-if="nextActivityId === nodeId(n) && informPickSlot"
                class="sf-start-launch__pick"
              >
                <div class="sf-start-launch__role">知会</div>
                <SailScopePicker
                  v-model="informPerformers"
                  variant="box"
                  :required="informPickSlot.required"
                  :scope-type="informPickScope.scopeType"
                  :scope-params="informPickScope.scopeParams"
                  :seed-users="informPickScope.seedUsers"
                  :context="startScopeContext"
                  :target-activity-id="nextActivityId"
                />
              </div>
            </div>
          </div>
        </el-form-item>
        <el-form-item v-if="nextPerformers.length" label="组别/身份">
          <div class="sf-start-launch__row">
            <el-input v-model="nextGroupId" clearable placeholder="GroupId" />
            <el-select v-model="nextGroupRole" clearable placeholder="GroupRole" style="width: 160px">
              <el-option v-for="r in groupRoleOptions" :key="r" :label="r" :value="r" />
            </el-select>
          </div>
        </el-form-item>
        <el-form-item v-if="nextPerformers.length" label="单位 Unit*">
          <div class="sf-start-launch__row">
            <el-input v-model="nextUnitId" clearable placeholder="UnitId" />
            <el-input v-model="nextUnitCode" clearable placeholder="UnitCode" />
            <el-input v-model="nextUnitName" clearable placeholder="UnitName" />
          </div>
        </el-form-item>
      </template>

      <el-form-item v-if="showStartUnit" label="发起单位">
        <div class="sf-start-launch__row">
          <el-input v-model="startUnitIdModel" clearable placeholder="StartUnitId" />
          <el-input v-model="startUnitCodeModel" clearable placeholder="StartUnitCode" />
          <el-input v-model="startUnitNameModel" clearable placeholder="StartUnitName" />
        </div>
      </el-form-item>

      <SailPreselectPanel
        v-if="processId"
        ref="preselectRef"
        :process-id="processId"
        :version="version || '1'"
      />

      <el-form-item label="办理缓急">
        <el-select v-model="startHurry" style="width: 160px" placeholder="无">
          <el-option v-for="o in HURRY_OPTIONS" :key="o.value" :label="o.label" :value="o.value" />
        </el-select>
      </el-form-item>
      <el-form-item label="提醒方式">
        <el-select v-model="startRemindWays" multiple clearable style="width: 100%" placeholder="可选">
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
          v-model="startTips"
          maxlength="500"
          show-word-limit
          clearable
          placeholder="下一办理人打开待办时可见"
        />
      </el-form-item>
      <el-form-item v-if="!hideSubmit">
        <el-button type="primary" :loading="submitting" :disabled="!processId" @click="onSubmit">
          {{ submitLabel }}
        </el-button>
      </el-form-item>
    </el-form>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { getNextActivityRoleUserTree } from '@sail/api/runtime';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import {
  HURRY_OPTIONS,
  REMIND_WAY_KEY,
  REMIND_WAY_OPTIONS,
  mergeRowPara
} from '@sail/utils/rowPara';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import SailPreselectPanel from '@sail/components/designer/preselect/SailPreselectPanel.vue';
import {
  applyGroupUnitToPerformers,
  type SailPerformer
} from '@sail/types/performer';
import {
  collectRolePerformers,
  findRolePickSlot,
  readRolePickSlots,
  resolveSlotScope,
  validateRolePickBag
} from '@sail/utils/rolePickSlots';

defineOptions({ name: 'SailStartLaunchPanel' });

const props = withDefaults(
  defineProps<{
    processId: string;
    version?: string;
    /** 加载下一节点时附带的 Conditions */
    conditions?: Record<string, string>;
    startUnitId?: string;
    startUnitCode?: string;
    startUnitName?: string;
    showStartUnit?: boolean;
    hideSubmit?: boolean;
    submitLabel?: string;
    /** 为 false 时不自动拉下一节点（由父级触发 reload） */
    autoLoad?: boolean;
  }>(),
  {
    version: '1',
    conditions: () => ({}),
    startUnitId: '',
    startUnitCode: '',
    startUnitName: '',
    showStartUnit: true,
    hideSubmit: false,
    submitLabel: '提交发起',
    autoLoad: true
  }
);

const emit = defineEmits<{
  submit: [payload: Record<string, unknown>];
  'update:startUnitId': [v: string];
  'update:startUnitCode': [v: string];
  'update:startUnitName': [v: string];
}>();

const { userId, userName } = useSailCurrentUser();
const err = ref('');
const submitting = ref(false);
const preselectRef = ref<InstanceType<typeof SailPreselectPanel> | null>(null);
const nextNodes = ref<Record<string, unknown>[]>([]);
const nextActivityId = ref('');
const nextPerformers = ref<SailPerformer[]>([]);
const assistPerformers = ref<SailPerformer[]>([]);
const informPerformers = ref<SailPerformer[]>([]);
const nextGroupId = ref('');
const nextGroupRole = ref('');
const nextUnitId = ref('');
const nextUnitCode = ref('');
const nextUnitName = ref('');
const startHurry = ref(0);
const startTips = ref('');
const startRemindWays = ref<string[]>([]);
const groupRoleOptions = ['Organizer', 'Leader', 'DeputyLeader', 'Member'] as const;

const startUnitIdModel = computed({
  get: () => props.startUnitId || '',
  set: (v: string) => emit('update:startUnitId', v)
});
const startUnitCodeModel = computed({
  get: () => props.startUnitCode || '',
  set: (v: string) => emit('update:startUnitCode', v)
});
const startUnitNameModel = computed({
  get: () => props.startUnitName || '',
  set: (v: string) => emit('update:startUnitName', v)
});

const selectedNextNode = computed(() =>
  nextNodes.value.find((n) => nodeId(n) === nextActivityId.value)
);
const selectedRolePickSlots = computed(() =>
  readRolePickSlots(selectedNextNode.value as Record<string, unknown> | undefined)
);
const hasRolePickSlots = computed(() => selectedRolePickSlots.value.length > 0);
const hostPickSlot = computed(() => findRolePickSlot(selectedRolePickSlots.value, 0));
const assistPickSlot = computed(() => findRolePickSlot(selectedRolePickSlots.value, 1));
const informPickSlot = computed(() => findRolePickSlot(selectedRolePickSlots.value, 2));
const hostPickScope = computed(() =>
  resolveSlotScope(
    selectedNextNode.value as Record<string, unknown> | undefined,
    hostPickSlot.value,
    true
  )
);
const assistPickScope = computed(() =>
  resolveSlotScope(
    selectedNextNode.value as Record<string, unknown> | undefined,
    assistPickSlot.value,
    false
  )
);
const informPickScope = computed(() =>
  resolveSlotScope(
    selectedNextNode.value as Record<string, unknown> | undefined,
    informPickSlot.value,
    false
  )
);
const showHostPick = computed(() => {
  if (hasRolePickSlots.value) return !!hostPickSlot.value;
  return true;
});
const startScopeContext = computed(() => ({
  processId: props.processId,
  version: props.version || '1',
  activityId: nextActivityId.value
}));
const roleTreeUsers = computed(() => {
  const n = selectedNextNode.value;
  if (!n) return [] as Record<string, unknown>[];
  const users = (pickField<unknown[]>(n, 'Users', 'users') || []) as Record<string, unknown>[];
  return Array.isArray(users) ? users.filter((u) => !!userKey(u)) : [];
});
const selectedCandidateMode = computed(() =>
  String(pickField(selectedNextNode.value || {}, 'CandidateMode', 'candidateMode') || '')
);
const needsManualPick = computed(() => {
  if (!nextActivityId.value) return false;
  if (hasRolePickSlots.value) return !!hostPickSlot.value && hostPickSlot.value.minSelect >= 1;
  const m = selectedCandidateMode.value.toLowerCase();
  if (m === 'anyselect' || m === 'search') return true;
  if (!m) return roleTreeUsers.value.length === 0;
  return false;
});

watch(nextActivityId, () => {
  nextPerformers.value = [];
  assistPerformers.value = [];
  informPerformers.value = [];
  nextGroupId.value = '';
  nextGroupRole.value = '';
  nextUnitId.value = '';
  nextUnitCode.value = '';
  nextUnitName.value = '';
});

watch(
  () => [props.processId, props.version] as const,
  async ([pid]) => {
    if (!props.autoLoad) return;
    if (!pid) {
      nextNodes.value = [];
      nextActivityId.value = '';
      return;
    }
    await loadNextNodes();
  },
  { immediate: true }
);

function setNextNode(id: string, checked: boolean) {
  if (checked) {
    nextActivityId.value = id;
    return;
  }
  if (nextNodes.value.length <= 1) {
    nextActivityId.value = id;
    return;
  }
  if (nextActivityId.value === id) nextActivityId.value = '';
}

function nodeId(n: Record<string, unknown>) {
  return String(pickField(n, 'ActivityId', 'activityId') || '');
}
function nodeName(n: Record<string, unknown>) {
  return String(pickField(n, 'ActivityName', 'activityName') || nodeId(n));
}
function userKey(u: Record<string, unknown>) {
  return String(
    pickField(u, 'Account', 'account', 'UserCode', 'userCode', 'UserId', 'userId', 'Id', 'id') || ''
  );
}

async function loadNextNodes() {
  nextNodes.value = [];
  nextActivityId.value = '';
  nextPerformers.value = [];
  assistPerformers.value = [];
  informPerformers.value = [];
  nextGroupId.value = '';
  nextGroupRole.value = '';
  err.value = '';
  const pid = String(props.processId || '').trim();
  if (!pid) return;
  try {
    const data = await getNextActivityRoleUserTree({
      UserId: userId.value,
      UserName: userName.value,
      ProcessId: pid,
      Version: props.version || '1',
      Conditions: props.conditions || {}
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      err.value = r.message || '加载下一节点失败';
      return;
    }
    const list = Array.isArray(r.entity) ? r.entity : [];
    const tasks = list.filter((n) => Number(pickField(n, 'ActivityType', 'activityType')) === 4);
    nextNodes.value = tasks.length ? tasks : list;
    if (nextNodes.value.length) nextActivityId.value = nodeId(nextNodes.value[0]);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  }
}

function validate(): string | null {
  if (!props.processId) return '未指定流程';
  if (!nextNodes.value.length) return '未能加载下一节点，请刷新后重试';
  if (needsManualPick.value && !nextPerformers.value.length) return '请选择下一办理人';
  const slotErr = validateRolePickBag(
    selectedRolePickSlots.value,
    nextPerformers.value,
    assistPerformers.value,
    informPerformers.value,
    needsManualPick.value
  );
  if (slotErr) return slotErr;
  const preselectErr = preselectRef.value?.validate?.() ?? null;
  if (preselectErr) return preselectErr;
  return null;
}

function collectLaunchFields(): Record<string, unknown> {
  const payload: Record<string, unknown> = {
    Hurry: Number(startHurry.value) || 0,
    StartUnitId: (props.startUnitId || '').trim() || undefined,
    StartUnitCode: (props.startUnitCode || '').trim() || undefined,
    StartUnitName: (props.startUnitName || '').trim() || undefined
  };
  const tips = startTips.value.trim().slice(0, 500);
  if (tips) payload.Tips = tips;
  if (startRemindWays.value.length) {
    payload.RowPara = mergeRowPara(null, {
      [REMIND_WAY_KEY]: startRemindWays.value.join(',')
    });
  }
  if (nextActivityId.value) {
    const patchedHost = applyGroupUnitToPerformers(nextPerformers.value, {
      groupId: nextGroupId.value,
      groupRole: nextGroupRole.value,
      unitId: nextUnitId.value,
      unitCode: nextUnitCode.value,
      unitName: nextUnitName.value
    });
    const mixed = collectRolePerformers(
      selectedRolePickSlots.value,
      patchedHost,
      assistPerformers.value,
      informPerformers.value
    );
    payload.NextActivityPerformers = {
      [nextActivityId.value]: mixed.map((p) => ({
        UserId: p.UserId,
        UserName: p.UserName || p.UserId,
        Weight: p.Weight != null && p.Weight > 0 ? p.Weight : 1,
        AssigneeRole: p.AssigneeRole ?? 0,
        ...(p.GroupId ? { GroupId: p.GroupId } : {}),
        ...(p.GroupRole ? { GroupRole: p.GroupRole } : {}),
        ...(p.UnitId ? { UnitId: p.UnitId } : {}),
        ...(p.UnitCode ? { UnitCode: p.UnitCode } : {}),
        ...(p.UnitName ? { UnitName: p.UnitName } : {})
      }))
    };
    payload.NextPerformerType = 0;
  }
  return payload;
}

async function persistPreselect(processInstanceId: string) {
  if (!processInstanceId || !preselectRef.value?.persist) return;
  await preselectRef.value.persist(processInstanceId);
}

async function onSubmit() {
  const msg = validate();
  if (msg) {
    ElMessage.warning(msg);
    return;
  }
  submitting.value = true;
  try {
    emit('submit', collectLaunchFields());
  } finally {
    submitting.value = false;
  }
}

defineExpose({
  validate,
  collectLaunchFields,
  loadNextNodes,
  persistPreselect,
  reload: loadNextNodes
});
</script>

<style scoped>
.sf-start-launch__alert {
  margin-bottom: 12px;
}
.sf-start-launch__row {
  display: flex;
  gap: 8px;
  width: 100%;
}
.sf-start-launch__succ {
  width: 100%;
}
.sf-start-launch__block + .sf-start-launch__block {
  margin-top: 8px;
}
.sf-start-launch__name.is-on {
  color: var(--el-color-primary);
  font-weight: 500;
}
.sf-start-launch__pick {
  margin: 6px 0 0 22px;
}
.sf-start-launch__role {
  margin-bottom: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
