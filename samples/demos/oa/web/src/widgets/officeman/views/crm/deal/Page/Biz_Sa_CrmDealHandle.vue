<template>
  <VC_Handle :biz-pk="bizPk" :mode="mode" />
</template>

<script setup>
/**
 * 合同审批 · 办理槽位页（FormBind viewType=component）。
 * 与列表 Biz_Sa_CrmDealList 同目录，供办理壳 / 菜单同形路径解析。
 */
import VC_Handle from '../VC/HandleVC/VC_Sa_CrmDealHandle.vue';

defineProps({
  bizPk: { type: String, default: null },
  mode: { type: String, default: '' }
});
</script>
