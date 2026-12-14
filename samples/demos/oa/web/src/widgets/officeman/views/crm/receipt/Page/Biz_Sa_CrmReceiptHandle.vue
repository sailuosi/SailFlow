<template>
  <VC_Handle :receipt-id="receiptId" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC/HandleVC/VC_Sa_CrmReceiptHandle.vue';

defineProps({
  receiptId: { type: String, default: null },
  mode: { type: String, default: '' }
});
</script>
