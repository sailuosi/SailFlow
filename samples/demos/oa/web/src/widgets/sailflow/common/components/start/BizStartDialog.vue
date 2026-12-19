<template>
  <el-dialog
    :model-value="modelValue"
    title="提交审批"
    width="720px"
    destroy-on-close
    class="sf-biz-start-dlg"
    @update:model-value="onVisible"
  >
    <SailBizStartKit
      v-if="modelValue && bizPk"
      :biz-key="bizKey"
      :biz-pk="bizPk"
      :org-id="orgId || ''"
      :conditions="conditions"
      mode="dialog"
      submit-label="确认发起"
      @started="onStarted"
    />
  </el-dialog>
</template>

<script setup lang="ts">
import { ElMessage } from 'element-plus';
import { sailFail } from '@sail/api/bizDoc';
import { unpackSailResult } from '@sail/utils/sailResult';
import SailBizStartKit from '@sail/components/start/SailBizStartKit.vue';
import type { StartBindCandidate } from '@sail/api/startBind';

defineOptions({ name: 'BizStartDialog' });

const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    bizKey: string;
    bizPk: string;
    orgId?: string;
    conditions?: Record<string, string>;
    afterStart?: (payload: {
      bizPk: string;
      processInstanceId: string;
      bind: StartBindCandidate;
    }) => Promise<unknown>;
  }>(),
  {
    orgId: '',
    conditions: () => ({})
  }
);

const emit = defineEmits<{
  'update:modelValue': [v: boolean];
  done: [payload: { processInstanceId: string; bind: StartBindCandidate }];
}>();

function onVisible(v: boolean) {
  emit('update:modelValue', v);
}

async function onStarted(payload: { processInstanceId: string; bind: StartBindCandidate }) {
  try {
    if (payload.processInstanceId && props.bizPk && props.afterStart) {
      const data = await props.afterStart({
        bizPk: props.bizPk,
        processInstanceId: payload.processInstanceId,
        bind: payload.bind
      });
      if (sailFail(data)) {
        ElMessage.warning(unpackSailResult(data).message || '流程已发起，单据状态回写失败');
      }
    }
  } catch (e: unknown) {
    ElMessage.warning(e instanceof Error ? e.message : '流程已发起，单据状态回写失败');
  }
  emit('update:modelValue', false);
  emit('done', payload);
}
</script>
