<template>
  <el-dialog
    :model-value="modelValue"
    title="提交审批"
    width="720px"
    destroy-on-close
    class="sf-receipt-start-dlg"
    @update:model-value="onVisible"
  >
    <SailBizStartKit
      v-if="modelValue && receiptId"
      biz-key="CrmReceipt"
      :biz-pk="receiptId"
      :org-id="orgId || ''"
      :conditions="conditions"
      mode="dialog"
      submit-label="确认发起"
      @started="onStarted"
    />
  </el-dialog>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { ElMessage } from 'element-plus';
import { afterReceiptStartBind } from '@sail/api/crm';
import { sailFail } from '@sail/api/bizDoc';
import { unpackSailResult } from '@sail/utils/sailResult';
import SailBizStartKit from '@sail/components/start/SailBizStartKit.vue';
import type { StartBindCandidate } from '@sail/api/startBind';

defineOptions({ name: 'CrmReceiptStartDialog' });

const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    receiptId: string;
    orgId?: string;
    amount?: number | string;
  }>(),
  {
    orgId: '',
    amount: 0
  }
);

const emit = defineEmits<{
  'update:modelValue': [v: boolean];
  done: [payload: { processInstanceId: string; bind: StartBindCandidate }];
}>();

const conditions = computed(() => ({
  amount: String(Number(props.amount) || 0)
}));

function onVisible(v: boolean) {
  emit('update:modelValue', v);
}

async function onStarted(payload: { processInstanceId: string; bind: StartBindCandidate }) {
  try {
    if (payload.processInstanceId && props.receiptId) {
      const data = await afterReceiptStartBind({
        receiptId: props.receiptId,
        processInstanceId: payload.processInstanceId,
        processId: payload.bind.ProcessId,
        processCode: payload.bind.ProcessKey,
        version: payload.bind.Version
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
