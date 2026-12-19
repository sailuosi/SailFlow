<template>
  <VC_Handle :biz-pk="bizPk" :mode="mode" />
</template>

<script setup>
import VC_Handle from '../VC_Sa_PermRequestHandle.vue';

defineProps({
  bizPk: { type: String, default: null },
  mode: { type: String, default: '' }
});
</script>
