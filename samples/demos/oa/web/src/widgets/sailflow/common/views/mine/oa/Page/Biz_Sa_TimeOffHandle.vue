<template>
  <VC_Handle :time-off-id="timeOffId" :editable="editable" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC/HandleVC/VC_Sa_TimeOffHandle.vue';

defineProps({
  timeOffId: { type: String, default: null },
  editable: { type: Boolean, default: false },
  mode: { type: String, default: '' }
});
</script>
