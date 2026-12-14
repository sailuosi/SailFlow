<template>
  <VC_Handle :bill-id="billId" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC/HandleVC/VC_Sa_ErpBillHandle.vue';

defineProps({
  billId: { type: String, default: null },
  mode: { type: String, default: '' }
});
</script>
