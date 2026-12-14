<template>
  <VC_Handle :leave-id="leaveId" :editable="editable" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC/HandleVC/VC_Sail_LeaveHandle.vue';

defineProps({
  leaveId: { type: String, default: null },
  editable: { type: Boolean, default: false },
  mode: { type: String, default: '' }
});
</script>
