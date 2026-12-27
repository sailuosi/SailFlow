<template>
  <div class="sf-batch-inspect">
    <div class="sf-batch-inspect__head">
      <div>
        <b>{{ title }}</b>
        <div class="sf-batch-inspect__meta">
          <span>发起人 {{ starter }}</span>
          <span>当前节点 {{ nodeName }}</span>
          <span>{{ scopeText }}</span>
        </div>
      </div>
      <el-button @click="$emit('open-single')">打开单笔弹窗</el-button>
    </div>
    <el-tabs :model-value="tab" class="sf-batch-inspect__tabs" @tab-change="onTab">
      <el-tab-pane label="审批详情" name="form">
        <div class="sf-batch-inspect__pane">
          <component
            :is="bizFormComponent"
            v-if="bizFormComponent"
            v-bind="bizFormProps"
          />
          <SailFormRender
            v-else-if="snap.formConf || snap.formFieldsJson"
            :model-value="snap.formValues"
            :conf="snap.formConf"
            :fields-json="snap.formFieldsJson"
            :permissions="snap.fieldPermissions"
            :field-modes="snap.fieldModes"
            :title="snap.formTitle || '业务表单'"
            disabled
          />
          <el-empty v-else description="未绑定业务表单或动态表单" :image-size="64" />
        </div>
      </el-tab-pane>
      <el-tab-pane label="流程图" name="diagram" lazy>
        <div class="sf-batch-inspect__pane">
          <SailProcessDiagramViewer
            :xml="snap.processXml"
            :activity-instances="snap.activityInstances"
            :current-activity-id="currentActivityId"
            :activity-opinions="snap.activityOpinions"
          />
        </div>
      </el-tab-pane>
      <el-tab-pane label="流程记录" name="record">
        <div class="sf-batch-inspect__pane">
          <SailProcessRecordPanel
            :activity-instances="snap.activityInstances"
            :activity-opinions="snap.activityOpinions"
            :tracks="snap.tracks"
            :opinion-wall="snap.opinionWall"
          />
        </div>
      </el-tab-pane>
      <el-tab-pane label="关联流程" name="related">
        <div class="sf-batch-inspect__pane">
          <SailProcessRelationPanel :process-instance-id="snap.processInstanceId" readonly />
        </div>
      </el-tab-pane>
      <el-tab-pane label="流程说明" name="instruction" lazy>
        <div class="sf-batch-inspect__pane">
          <div v-if="snap.instructionHtml" class="sf-batch-inspect__instruction" v-html="snap.instructionHtml" />
          <el-empty v-else description="暂无流程说明" :image-size="64" />
        </div>
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch, type Component } from 'vue';
import SailFormRender from '@sail/components/handle/SailFormRender.vue';
import SailProcessDiagramViewer from '@sail/components/handle/SailProcessDiagramViewer.vue';
import SailProcessRecordPanel from '@sail/components/handle/SailProcessRecordPanel.vue';
import SailProcessRelationPanel from '@sail/components/handle/SailProcessRelationPanel.vue';
import type { SailBatchSnapshot } from '@sail/components/handle/loadSailBatchSnapshot';
import { lookupBizFormRegistry } from '@sail/form-bind/bizFormRegistry';
import { buildBizFormPanelProps } from '@sail/form-bind/buildBizFormPanelProps';
import { resolveSailFormView } from '@sail/form-bind/resolveSailFormView';
import { pickField } from '@sail/utils/sailResult';

defineOptions({ name: 'SailBatchInspectPane' });

const props = defineProps<{
  snap: SailBatchSnapshot;
  tab: string;
  included: boolean;
}>();

const emit = defineEmits<{
  'update:tab': [string];
  'open-single': [];
}>();

const bizFormComponent = ref<Component | null>(null);

const title = computed(
  () =>
    String(pickField(props.snap.processInstance || {}, 'Title', 'title') || '') ||
    String(pickField(props.snap.task, 'Title', 'title') || '') ||
    '未命名'
);
const starter = computed(
  () =>
    String(pickField(props.snap.processInstance || {}, 'CreatedUserName', 'createdUserName') || '') ||
    String(pickField(props.snap.task, 'CreatedUserName', 'createdUserName') || '') ||
    '-'
);
const nodeName = computed(
  () => String(pickField(props.snap.task, 'ActivityName', 'activityName') || '-')
);
const scopeText = computed(() => (props.included ? '已纳入批量提交' : '未纳入提交'));
const currentActivityId = computed(() =>
  String(pickField(props.snap.task, 'ActivityId', 'activityId') || '')
);

const bizChannel = computed(() =>
  String(
    pickField(props.snap.task, 'BizChannel', 'bizChannel') ||
      pickField(props.snap.processInstance || {}, 'BizChannel', 'bizChannel') ||
      ''
  )
);

const bizFormProps = computed(() => {
  const bind = props.snap.resolvedFormBind;
  const reg = lookupBizFormRegistry(bizChannel.value);
  const formBind = bind?.view
    ? bind
    : reg
      ? { viewType: reg.viewType, view: reg.view }
      : null;
  if (!formBind) return {};
  return buildBizFormPanelProps({
    bizPk: String(pickField(props.snap.task, 'BizPK', 'bizPK') || ''),
    bizChannel: bizChannel.value,
    processInstance: props.snap.processInstance,
    task: props.snap.task,
    formBind,
    nodePolicy: props.snap.nodePolicy,
    fieldModes: props.snap.fieldModes,
    fieldPermissions: props.snap.fieldPermissions,
    buttonsSetting: props.snap.buttonsSetting,
    opinionWall: props.snap.opinionWall,
    opinionPolicy: props.snap.opinionPolicy,
    currentAssignees: props.snap.currentAssignees,
    removableAssignees: props.snap.removableAssignees,
    nextNodes: props.snap.nextNodes,
    previousNodes: props.snap.previousNodes,
    activityInstances: props.snap.activityInstances,
    canHandle: false,
    isOwner: false
  });
});

async function resolveBizForm() {
  bizFormComponent.value = null;
  const bind = props.snap.resolvedFormBind;
  const reg = lookupBizFormRegistry(bizChannel.value);
  const view =
    bind?.view && String(bind.viewType || '').toLowerCase() === 'component'
      ? bind.view
      : reg?.viewType === 'component'
        ? reg.view
        : '';
  if (!view) return;
  bizFormComponent.value = (await resolveSailFormView(view)) || null;
}

watch(
  () => [props.snap.taskId, props.snap.resolvedFormBind, bizChannel.value],
  () => {
    void resolveBizForm();
  },
  { immediate: true }
);

function onTab(name: string | number) {
  emit('update:tab', String(name));
}
</script>

<style scoped>
.sf-batch-inspect {
  min-width: 0;
  display: flex;
  flex-direction: column;
  height: 100%;
}
.sf-batch-inspect__head {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  align-items: flex-start;
  margin-bottom: 8px;
}
.sf-batch-inspect__meta {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 4px;
  color: #7b8798;
  font-size: 12px;
}
.sf-batch-inspect__pane {
  min-height: 240px;
  max-height: 52vh;
  overflow: auto;
}
.sf-batch-inspect__instruction {
  line-height: 1.6;
  color: #1b2433;
}
</style>
