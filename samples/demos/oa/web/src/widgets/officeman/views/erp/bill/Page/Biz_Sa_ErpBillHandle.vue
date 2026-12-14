<template>
  <VC_Handle :biz-pk="bizPk" :biz-channel="bizChannel" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC/HandleVC/VC_Sa_ErpBillHandle.vue';

defineProps({
  bizPk: { type: String, default: null },
  bizChannel: { type: String, default: '' },
  mode: { type: String, default: '' }
});
</script>
