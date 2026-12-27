<template>
  <el-form label-position="top" class="sf-batch-fields" @submit.prevent>
    <el-form-item v-if="showAttitude" :label="attitudeRequired ? '批示态度（必选）' : '批示态度'" :required="attitudeRequired">
      <el-radio-group :model-value="draft.attitude" @update:model-value="patch({ attitude: String($event || '') })">
        <el-radio v-for="a in attitudes" :key="a.code" :value="a.code" :label="a.code">{{ a.label }}</el-radio>
      </el-radio-group>
    </el-form-item>

    <el-form-item v-if="showNodes && verbId !== 'Approve' && verbId !== 'VoteSubmit'" :label="nodeLabel" required>
      <el-select
        v-if="verbId === 'Jump'"
        :model-value="draft.activityId"
        filterable
        clearable
        placeholder="选择人工任务节点"
        style="width: 100%"
        @update:model-value="onNode(String($event || ''))"
      >
        <el-option
          v-for="n in nodes"
          :key="nodeIdOf(n)"
          :label="nodeNameOf(n)"
          :value="nodeIdOf(n)"
        />
      </el-select>
      <el-radio-group v-else :model-value="draft.activityId" @update:model-value="onNode(String($event || ''))">
        <el-radio v-for="n in nodes" :key="nodeIdOf(n)" :value="nodeIdOf(n)" :label="nodeIdOf(n)">
          {{ nodeNameOf(n) }}
        </el-radio>
      </el-radio-group>
    </el-form-item>

    <el-form-item v-if="verbId === 'SignForward'" label="加签类型">
      <el-radio-group
        :model-value="draft.signForwardType"
        @update:model-value="onSignType(String($event || ''))"
      >
        <el-radio value="SignForwardParallel" label="SignForwardParallel">并加签</el-radio>
        <el-radio value="SignForwardBefore" label="SignForwardBefore">前加签</el-radio>
        <el-radio value="SignForwardBehind" label="SignForwardBehind">后加签</el-radio>
        <el-radio value="AddAssignee" label="AddAssignee">普通加人</el-radio>
      </el-radio-group>
    </el-form-item>

    <div v-if="showApproveHop" class="sf-batch-fields__hop">
      <div class="sf-batch-fields__hop-lab"><span>*</span>后继活动：</div>
      <div
        v-for="n in nodes"
        :key="nodeIdOf(n)"
        class="sf-batch-fields__hop-block"
      >
        <el-checkbox
          :model-value="draft.activityId === nodeIdOf(n)"
          @change="(v: string | number | boolean) => setNextNode(nodeIdOf(n), !!v)"
        >
          {{ nodeNameOf(n) }}
        </el-checkbox>
        <template v-if="draft.activityId === nodeIdOf(n) && nodeNeedsPerformer(n)">
          <SailPreselectApproveHint
            v-if="!groupMode"
            :process-id="scopeContext.processId"
            :version="scopeContext.version"
            :process-instance-id="scopeContext.processInstanceId"
            :activity-id="draft.activityId"
            @update:skip-manual-pick="skipManualPick = $event"
          />
          <div v-if="showHostPick && !skipManualPick" class="sf-batch-fields__pick">
            <div v-if="hasRoleSlots" class="sf-batch-fields__role">主办</div>
            <SailScopePicker
              :model-value="draft.performers || []"
              variant="box"
              :required="hostRequired"
              :scope-type="hostScope.scopeType"
              :scope-params="hostScope.scopeParams"
              :seed-users="hostScope.seedUsers"
              :context="scopeContext"
              :target-activity-id="draft.activityId"
              @update:model-value="list => patch({ performers: list })"
            />
            <SailSelectedPerformersPanel
              v-if="(draft.performers || []).length"
              :model-value="draft.performers || []"
              :enable-groups="true"
              @update:model-value="list => patch({ performers: list })"
            />
          </div>
          <div v-if="assistSlot" class="sf-batch-fields__pick">
            <div class="sf-batch-fields__role">协办</div>
            <SailScopePicker
              :model-value="draft.assistPerformers || []"
              variant="box"
              :required="assistSlot.required"
              :scope-type="assistScope.scopeType"
              :scope-params="assistScope.scopeParams"
              :seed-users="assistScope.seedUsers"
              :context="scopeContext"
              :target-activity-id="draft.activityId"
              @update:model-value="list => patch({ assistPerformers: list })"
            />
          </div>
          <div v-if="informSlot" class="sf-batch-fields__pick">
            <div class="sf-batch-fields__role">知会</div>
            <SailScopePicker
              :model-value="draft.informPerformers || []"
              variant="box"
              :required="informSlot.required"
              :scope-type="informScope.scopeType"
              :scope-params="informScope.scopeParams"
              :seed-users="informScope.seedUsers"
              :context="scopeContext"
              :target-activity-id="draft.activityId"
              @update:model-value="list => patch({ informPerformers: list })"
            />
          </div>
        </template>
      </div>
    </div>

    <template v-else-if="showHopPick">
      <template v-if="hasRoleSlots">
        <el-form-item v-if="hostSlot" label="主办" :required="hostSlot.required">
          <SailScopePicker
            :model-value="draft.performers || []"
            variant="box"
            multiple
            :required="hostSlot.required"
            :scope-type="hostScope.scopeType"
            :scope-params="hostScope.scopeParams"
            :seed-users="hostScope.seedUsers"
            :context="scopeContext"
            :target-activity-id="draft.activityId"
            @update:model-value="list => patch({ performers: list })"
          />
          <SailSelectedPerformersPanel
            v-if="(draft.performers || []).length"
            :model-value="draft.performers || []"
            @update:model-value="list => patch({ performers: list })"
          />
        </el-form-item>
        <el-form-item v-if="assistSlot" label="协办" :required="assistSlot.required">
          <SailScopePicker
            :model-value="draft.assistPerformers || []"
            variant="box"
            multiple
            :required="assistSlot.required"
            :scope-type="assistScope.scopeType"
            :scope-params="assistScope.scopeParams"
            :seed-users="assistScope.seedUsers"
            :context="scopeContext"
            :target-activity-id="draft.activityId"
            @update:model-value="list => patch({ assistPerformers: list })"
          />
        </el-form-item>
        <el-form-item v-if="informSlot" label="知会" :required="informSlot.required">
          <SailScopePicker
            :model-value="draft.informPerformers || []"
            variant="box"
            multiple
            :required="informSlot.required"
            :scope-type="informScope.scopeType"
            :scope-params="informScope.scopeParams"
            :seed-users="informScope.seedUsers"
            :context="scopeContext"
            :target-activity-id="draft.activityId"
            @update:model-value="list => patch({ informPerformers: list })"
          />
        </el-form-item>
      </template>
      <el-form-item v-else-if="hopPickerVisible" :label="pickLabel" :required="verbId === 'Jump'">
        <SailScopePicker
          :model-value="draft.performers || []"
          variant="box"
          multiple
          :scope-type="hopScope.scopeType"
          :scope-params="hopScope.scopeParams"
          :seed-users="hopScope.seedUsers"
          :context="scopeContext"
          :target-activity-id="draft.activityId"
          :placeholder="verbId === 'SendBack' ? '选择退回接收人（空=默认首人）' : '搜索办理人'"
          @update:model-value="list => patch({ performers: list })"
        />
        <SailSelectedPerformersPanel
          v-if="(draft.performers || []).length"
          :model-value="draft.performers || []"
          @update:model-value="list => patch({ performers: list })"
        />
      </el-form-item>
    </template>

    <template v-else-if="showVerbPick">
      <el-form-item v-if="verbNeedsManualPick" :label="pickLabel" :required="verbId !== 'Urge'">
        <SailScopePicker
          :model-value="draft.performers || []"
          variant="box"
          :multiple="verbId !== 'Delegate'"
          :multiple-limit="pickLimit"
          :placeholder="pickPlaceholder"
          :exclude-ids="excludeIds"
          :scope-type="verbScope.scopeType"
          :scope-params="verbScope.scopeParams"
          :seed-users="verbScope.seedUsers"
          :context="scopeContext"
          @update:model-value="list => patch({ performers: list })"
        />
        <SailSelectedPerformersPanel
          v-if="(draft.performers || []).length"
          :model-value="draft.performers || []"
          @update:model-value="list => patch({ performers: list })"
        />
        <div v-if="pickHint" class="sf-batch-fields__hint">{{ pickHint }}</div>
      </el-form-item>
      <el-alert
        v-else-if="showFixedHint"
        type="info"
        :closable="false"
        show-icon
        :title="fixedHint"
      />
    </template>

    <el-form-item v-if="showComment" :label="commentLabel">
      <SailMentionTextarea
        v-if="isApproveVerb"
        :model-value="draft.comment || ''"
        :rows="3"
        :placeholder="commentRequired ? '请输入办理意见' : '请输入办理意见（可选）'"
        @update:model-value="v => patch({ comment: String(v || '') })"
      />
      <el-input
        v-else
        :model-value="draft.comment"
        type="textarea"
        :rows="2"
        :placeholder="commentRequired ? '请输入意见' : '可选；可点常用语填入'"
        @update:model-value="patch({ comment: String($event || '') })"
      />
      <SailPhrasePicker
        v-if="phraseKind"
        :kind="phraseKind || 'approve'"
        :tone="phraseTone"
        @pick="v => patch({ comment: appendPhrase(draft.comment || '', v) })"
      >
        <template v-if="isApproveVerb" #leading>
          <SailMentionAtPicker @pick="onMention" />
        </template>
      </SailPhrasePicker>
    </el-form-item>
  </el-form>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { pickField } from '@sail/utils/sailResult';
import { resolveNextNodeScope } from '@sail/utils/nextNodeScope';
import {
  findRolePickSlot,
  readRolePickSlots,
  resolveSlotScope
} from '@sail/utils/rolePickSlots';
import type { SailPerformer } from '@sail/types/performer';
import type { SailBatchSnapshot } from '@sail/components/handle/loadSailBatchSnapshot';
import type { SailVerbDecision } from '@sail/components/handle/sailHandleVerbSubmit';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import SailSelectedPerformersPanel from '@sail/components/handle/SailSelectedPerformersPanel.vue';
import SailPhrasePicker from '@sail/components/handle/SailPhrasePicker.vue';
import SailMentionAtPicker from '@sail/components/handle/SailMentionAtPicker.vue';
import SailMentionTextarea from '@sail/components/handle/SailMentionTextarea.vue';
import SailPreselectApproveHint from '@sail/components/designer/preselect/SailPreselectApproveHint.vue';
import {
  attitudeOptionsOf,
  buttonNeedsPick,
  buttonScopeOf,
  buttonSelectLimit,
  nodeIdOf,
  nodeNameOf,
  nodeNeedsPerformer,
  nodeUsersOf,
  pickerScopeUnconstrained,
  SAIL_CONFIRM_VERBS,
  showAttitudePickerOf
} from '@sail/components/handle/sailHandleVerbRules';

defineOptions({ name: 'SailBatchVerbFields' });

const props = withDefaults(
  defineProps<{
    verbId: string;
    draft: SailVerbDecision;
    snap: SailBatchSnapshot;
    users: Array<{ UserId: string; UserName: string }>;
    nodes: Record<string, unknown>[];
    commentRequired: boolean;
    attitudeRequired: boolean;
    needsPick: boolean;
    groupMode?: boolean;
    groupBlocked?: boolean;
  }>(),
  { groupMode: false, groupBlocked: false }
);

const emit = defineEmits<{ change: [SailVerbDecision] }>();

const { userId } = useSailCurrentUser();
const skipManualPick = ref(false);

const isApproveVerb = computed(() => props.verbId === 'Approve' || props.verbId === 'VoteSubmit');
const attitudes = computed(() => attitudeOptionsOf(props.snap.opinionPolicy));
const showAttitude = computed(() => isApproveVerb.value && showAttitudePickerOf(props.snap.opinionPolicy));
const showNodes = computed(
  () =>
    (isApproveVerb.value && props.snap.isLastTask !== false) ||
    props.verbId === 'SendBack' ||
    props.verbId === 'Jump'
);
const nodeLabel = computed(() => {
  if (props.verbId === 'SendBack') return '退回节点';
  if (props.verbId === 'Jump') return '目标节点';
  return '下一节点';
});
const showApproveHop = computed(() => isApproveVerb.value && props.snap.isLastTask !== false && props.nodes.length > 0);
const showComment = computed(
  () => !(SAIL_CONFIRM_VERBS as readonly string[]).includes(props.verbId) && props.verbId !== 'Urge'
);
const commentLabel = computed(() => {
  if (isApproveVerb.value) return props.commentRequired ? '办理意见（必填）' : '办理意见';
  if (props.verbId === 'Reject') return props.commentRequired ? '驳回意见（必填）' : '驳回意见';
  if (props.verbId === 'Acknowledge') return '阅办意见';
  if (props.verbId === 'Consult') return '说明';
  if (props.verbId === 'Copyto') return '原因';
  return props.commentRequired ? '意见（必填）' : '意见';
});
const phraseKind = computed((): 'approve' | 'reject' | '' => {
  if (isApproveVerb.value) return 'approve';
  if (props.verbId === 'Reject' || props.verbId === 'SendBack') return 'reject';
  return '';
});
const phraseTone = computed(() => (phraseKind.value === 'reject' ? 'danger' : 'primary'));
const pickLabel = computed(() => {
  if (props.verbId === 'Transfer') return '转办给';
  if (props.verbId === 'Delegate') return '受托人';
  if (props.verbId === 'Consult') return '征询对象';
  if (props.verbId === 'Copyto') return '抄送人';
  if (props.verbId === 'RemoveAssignee') return '减签人员';
  if (props.verbId === 'Urge') return '催办对象';
  if (props.verbId === 'ChangeAssignee') return '办理人全集';
  if (props.verbId === 'AddAssist') return '追加协办';
  if (props.verbId === 'AddInform') return '追加知会';
  if (props.verbId === 'AddAssignee') return '追加办理人';
  if (props.verbId === 'SignForward')
    return props.draft.signForwardType === 'AddAssignee' ? '办理人' : '加签人';
  if (props.verbId === 'SendBack') return '接收人';
  return '办理人';
});
const pickPlaceholder = computed(() => {
  if (props.verbId === 'Transfer') return '搜索接收人（本人待办将结束）';
  if (props.verbId === 'Delegate') return '搜索代办人（仅一人）';
  if (props.verbId === 'Consult') return '搜索需要反馈的人（非审批）';
  if (props.verbId === 'ChangeAssignee') return '搜索并编辑当前节点办理人';
  if (props.verbId === 'RemoveAssignee') return '选择要移除的未办结办理人';
  if (props.verbId === 'Urge') return '空=催本节点全部打开待办';
  if (props.verbId === 'AddAssist') return '搜索要追加的协办人';
  if (props.verbId === 'AddInform') return '搜索要追加的知会人';
  if (props.verbId === 'AddAssignee') return '搜索要追加的办理人';
  return '姓名/编号/层级，空格多条件';
});
const pickHint = computed(() => {
  if (props.verbId === 'Transfer') return '办完不还回原办理人；需要办完还回请用「委派」';
  if (props.verbId === 'Delegate') return '办完自动还回原办理人；不还回请用「转办」';
  if (props.verbId === 'ChangeAssignee') return '提交后按全集差量关旧/建新，不推进下一节点';
  if (props.verbId === 'Urge') return '不改待办状态，仅发催办通知';
  return '';
});

const scopeContext = computed(() => ({
  processId: String(pickField(props.snap.task, 'ProcessId', 'processId') || ''),
  version: String(pickField(props.snap.task, 'Version', 'version') || '1'),
  processInstanceId: props.snap.processInstanceId,
  activityId: String(pickField(props.snap.task, 'ActivityId', 'activityId') || '')
}));

const selectedNode = computed(() => props.nodes.find(n => nodeIdOf(n) === props.draft.activityId) || null);
const roleSlots = computed(() => readRolePickSlots(selectedNode.value));
const hasRoleSlots = computed(() => roleSlots.value.length > 0);
const hostSlot = computed(() => findRolePickSlot(roleSlots.value, 0));
const assistSlot = computed(() => findRolePickSlot(roleSlots.value, 1));
const informSlot = computed(() => findRolePickSlot(roleSlots.value, 2));

function constrainGroup(scope: { scopeType: string; scopeParams: string; seedUsers: SailPerformer[] }) {
  if (!props.groupMode) return scope;
  if (pickerScopeUnconstrained(scope.scopeType) && !scope.seedUsers.length) return scope;
  if (!props.users.length) return scope;
  return {
    scopeType: 'FixedUsers',
    scopeParams: '',
    seedUsers: props.users.map(u => ({ UserId: u.UserId, UserName: u.UserName || u.UserId }))
  };
}

const hostScope = computed(() =>
  constrainGroup(resolveSlotScope(selectedNode.value, hostSlot.value, true))
);
const assistScope = computed(() =>
  constrainGroup(resolveSlotScope(selectedNode.value, assistSlot.value, false))
);
const informScope = computed(() =>
  constrainGroup(resolveSlotScope(selectedNode.value, informSlot.value, false))
);
const hopScope = computed(() => {
  const resolved = resolveNextNodeScope(selectedNode.value);
  if (props.verbId === 'SendBack' && !resolved.scopeType) {
    return constrainGroup({
      scopeType: 'FixedUsers',
      scopeParams: '',
      seedUsers: nodeUsersOf(selectedNode.value).map(u => ({ UserId: u.UserId, UserName: u.UserName }))
    });
  }
  return constrainGroup(resolved);
});

const showHostPick = computed(() => {
  if (hasRoleSlots.value) return !!hostSlot.value;
  return true;
});
const hostRequired = computed(() => {
  if (skipManualPick.value) return false;
  if (hasRoleSlots.value) return !!hostSlot.value && hostSlot.value.minSelect >= 1;
  return props.needsPick;
});
const showHopPick = computed(
  () => (props.verbId === 'SendBack' || props.verbId === 'Jump') && !!props.draft.activityId
);
const hopPickerVisible = computed(() => {
  if (props.groupBlocked) return false;
  if (props.verbId === 'Jump') return true;
  return nodeUsersOf(selectedNode.value).length > 0 || hopScope.value.seedUsers.length > 0 || !!hopScope.value.scopeType;
});

const verbIdForPick = computed(() =>
  props.verbId === 'SignForward' && props.draft.signForwardType === 'AddAssignee' ? 'AddAssignee' : props.verbId
);
const verbNeedsManualPick = computed(() => {
  if (props.groupBlocked) return false;
  if (['RemoveAssignee', 'Urge', 'Copyto'].includes(props.verbId)) return true;
  if (
    [
      'Transfer',
      'Delegate',
      'Consult',
      'AddAssignee',
      'AddAssist',
      'AddInform',
      'ChangeAssignee',
      'SignForward'
    ].includes(props.verbId)
  )
    return buttonNeedsPick(props.snap.buttonsSetting, props.snap.assigneeRole, verbIdForPick.value);
  return false;
});
const showVerbPick = computed(() =>
  [
    'Transfer',
    'Delegate',
    'Consult',
    'AddAssignee',
    'AddAssist',
    'AddInform',
    'ChangeAssignee',
    'SignForward',
    'RemoveAssignee',
    'Urge',
    'Copyto'
  ].includes(props.verbId)
);
const showFixedHint = computed(
  () =>
    !verbNeedsManualPick.value &&
    ['Transfer', 'Delegate', 'Consult', 'AddAssignee', 'AddAssist', 'AddInform', 'ChangeAssignee', 'SignForward'].includes(
      props.verbId
    )
);
const fixedHint = computed(() => {
  if (props.verbId === 'Transfer') return '按按钮 Fixed 范围自动确定接收人，无需手选';
  if (props.verbId === 'Delegate') return '按按钮 Fixed 范围自动确定受托人，无需手选';
  if (props.verbId === 'Consult') return '按按钮 Fixed 范围自动确定征询对象，无需手选';
  if (props.verbId === 'ChangeAssignee') return '按按钮 Fixed 范围自动确定办理人全集，无需手选';
  if (props.verbId === 'AddAssignee' || props.verbId === 'AddAssist' || props.verbId === 'AddInform')
    return '按按钮 Fixed 范围自动追加，无需手选';
  return '按按钮 Fixed 范围自动确定人员，无需手选';
});
const pickLimit = computed(() => {
  if (props.verbId === 'Delegate') return 1;
  return buttonSelectLimit(props.snap.buttonsSetting, props.snap.assigneeRole, verbIdForPick.value).max;
});
const excludeIds = computed(() => {
  if (['Transfer', 'Delegate', 'Consult'].includes(props.verbId) && userId.value) return [userId.value];
  if (verbIdForPick.value === 'AddAssignee') {
    return props.snap.currentAssignees
      .map(u => String(u.UserId || u.userId || ''))
      .filter(Boolean);
  }
  return [] as string[];
});
const verbScope = computed(() => {
  if (props.verbId === 'RemoveAssignee') {
    return constrainGroup({
      scopeType: 'FixedUsers',
      scopeParams: '',
      seedUsers: props.snap.removableAssignees
        .map(u => ({
          UserId: String(u.UserId || u.userId || ''),
          UserName: String(u.UserName || u.userName || u.UserId || u.userId || '')
        }))
        .filter(u => u.UserId)
    });
  }
  if (props.verbId === 'Urge') {
    return constrainGroup({
      scopeType: 'FixedUsers',
      scopeParams: '',
      seedUsers: props.snap.currentAssignees
        .map(u => ({
          UserId: String(u.UserId || u.userId || ''),
          UserName: String(u.UserName || u.userName || u.UserId || u.userId || '')
        }))
        .filter(u => u.UserId)
    });
  }
  if (props.verbId === 'ChangeAssignee') {
    const scope = buttonScopeOf(props.snap.buttonsSetting, props.snap.assigneeRole, 'ChangeAssignee');
    return constrainGroup({
      scopeType: scope.scopeType,
      scopeParams: scope.params,
      seedUsers: props.snap.currentAssignees
        .map(u => ({
          UserId: String(u.UserId || u.userId || ''),
          UserName: String(u.UserName || u.userName || u.UserId || u.userId || '')
        }))
        .filter(u => u.UserId)
    });
  }
  const scope = buttonScopeOf(props.snap.buttonsSetting, props.snap.assigneeRole, verbIdForPick.value);
  return constrainGroup({ scopeType: scope.scopeType, scopeParams: scope.params, seedUsers: [] });
});

watch(
  () => props.draft.activityId,
  () => {
    skipManualPick.value = false;
  }
);

function patch(part: Partial<SailVerbDecision>) {
  emit('change', {
    ...props.draft,
    ...part,
    verbId: props.verbId,
    performers: part.performers ? [...part.performers] : [...(props.draft.performers || [])],
    assistPerformers: part.assistPerformers
      ? [...part.assistPerformers]
      : [...(props.draft.assistPerformers || [])],
    informPerformers: part.informPerformers
      ? [...part.informPerformers]
      : [...(props.draft.informPerformers || [])]
  });
}
function onNode(id: string) {
  patch({ activityId: id, performers: [], assistPerformers: [], informPerformers: [] });
}
function setNextNode(id: string, checked: boolean) {
  if (checked) {
    onNode(id);
    return;
  }
  if (props.nodes.length <= 1) {
    onNode(id);
    return;
  }
  if (props.draft.activityId === id) onNode('');
}
function onSignType(v: string) {
  patch({ signForwardType: v, performers: [] });
}
function appendPhrase(current: string, phrase: string) {
  const p = String(phrase ?? '');
  if (!p) return current;
  if (!current) return p;
  return `${current}${current.endsWith('\n') ? '' : ' '}${p}`;
}
function onMention(p: SailPerformer) {
  const name = p.UserName || p.UserId;
  if (!name) return;
  patch({ comment: appendPhrase(props.draft.comment || '', `@${name}`) });
}
</script>

<style scoped>
.sf-batch-fields__hop {
  margin-bottom: 12px;
}
.sf-batch-fields__hop-lab {
  margin-bottom: 6px;
  font-size: 13px;
}
.sf-batch-fields__hop-lab span {
  color: #b4234a;
  margin-right: 2px;
}
.sf-batch-fields__hop-block {
  border: 1px solid #e6e9f2;
  border-radius: 8px;
  padding: 8px 10px;
  margin-bottom: 8px;
}
.sf-batch-fields__pick {
  margin-top: 8px;
}
.sf-batch-fields__role {
  margin-bottom: 4px;
  font-size: 12px;
  color: #4d5b70;
}
.sf-batch-fields__hint {
  margin-top: 6px;
  color: #7b8798;
  font-size: 12px;
}
</style>
