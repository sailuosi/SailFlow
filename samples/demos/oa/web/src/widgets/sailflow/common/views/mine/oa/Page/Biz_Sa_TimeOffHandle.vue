<template>
  <VC_Handle :biz-pk="resolvedId" :editable="editable" :mode="mode" />
</template>

<script setup>
import { computed } from 'vue';
import VC_Handle from '../VC/HandleVC/VC_Sa_TimeOffHandle.vue';

const props = defineProps({
  bizPk: { type: String, default: null },
  timeOffId: { type: String, default: null },
  editable: { type: Boolean, default: false },
  mode: { type: String, default: '' }
});

const resolvedId = computed(() => String(props.bizPk || props.timeOffId || '').trim() || null);
</script>
