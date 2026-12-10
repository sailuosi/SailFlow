<template>
  <el-dialog v-model="visible" title="选择办理人" width="420px" append-to-body destroy-on-close>
    <el-select v-model="selected" filterable placeholder="选择用户" style="width: 100%">
      <el-option
        v-for="u in users"
        :key="u.userId"
        :label="`${u.userName} (${u.userId})`"
        :value="u.userId"
      />
    </el-select>
    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" :disabled="!selected" @click="confirm">确定</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue';
import { designerEvents, type PerformerDraft } from '@sail/bpmn/ui/designerEvents';

const visible = ref(false);
const selected = ref('');
const users = [
  { userId: 'demo-alice', userName: 'Alice' },
  { userId: 'demo-bob', userName: 'Bob' },
  { userId: 'demo-carol', userName: 'Carol' },
];

let onConfirm: ((draft: PerformerDraft) => void) | null = null;

function open(payload: { onConfirm: (draft: PerformerDraft) => void }) {
  onConfirm = payload.onConfirm;
  selected.value = '';
  visible.value = true;
}

function confirm() {
  const u = users.find(x => x.userId === selected.value);
  if (!u || !onConfirm) return;
  onConfirm({
    name: u.userName,
    outerId: u.userId,
    outerCode: u.userId,
    outerType: 'User',
  });
  visible.value = false;
}

onMounted(() => {
  designerEvents.on('performer:open', open);
  designerEvents.on('notification:open', open);
});
onBeforeUnmount(() => {
  designerEvents.off('performer:open', open);
  designerEvents.off('notification:open', open);
});
</script>
