<template>
  <VC_Handle :biz-pk="bizPk" :editable="editable" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC/HandleVC/VC_Sa_TimeOffHandle.vue';

defineProps({
  bizPk: { type: String, default: null },
  editable: { type: Boolean, default: false },
  mode: { type: String, default: '' }
});
</script>
