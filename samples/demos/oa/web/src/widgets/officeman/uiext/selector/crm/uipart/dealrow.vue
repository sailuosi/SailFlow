<template>
  <div class="crm-sel-row">
    <div class="crm-sel-title">{{ title }}</div>
    <div class="crm-sel-sub" v-if="sub">{{ sub }}</div>
  </div>
</template>
<script setup>
import { computed } from 'vue'
const props = defineProps({ row: { type: Object, default: () => ({}) } })
const title = computed(() => props.row?.DealName || props.row?.DealNo || '—')
const sub = computed(() => {
  const bits = []
  if (props.row?.DealNo) bits.push(props.row.DealNo)
  if (props.row?.AccountName) bits.push(props.row.AccountName)
  return bits.join(' · ')
})
</script>
<style scoped>
.crm-sel-row { padding: 2px 0; line-height: 1.35; }
.crm-sel-title { font-size: 13px; color: #303133; }
.crm-sel-sub { font-size: 12px; color: #909399; margin-top: 2px; }
</style>
