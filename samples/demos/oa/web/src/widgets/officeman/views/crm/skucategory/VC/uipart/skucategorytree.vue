<template>
  <el-tree
    ref="treeRef"
    class="sku-category-tree"
    :data="data"
    node-key="Sa_CrmSkuCategoryOID"
    highlight-current
    default-expand-all
    :expand-on-click-node="false"
    :props="{ label: 'CategoryName', children: 'children' }"
    :filter-node-method="filterNode"
    :current-node-key="currentKey || undefined"
    empty-text="暂无分类"
    @node-click="onNodeClick"
  >
    <template #default="{ data }">
      <span class="sku-category-tree__label" @dblclick.stop="emit('node-dblclick', data)">{{ data.CategoryName }}</span>
    </template>
  </el-tree>
</template>
<script setup>
import { nextTick, ref, watch } from 'vue'
const props = defineProps({
  data: { type: Array, default: () => [] },
  currentKey: { type: [String, Object], default: null },
  filterText: { type: String, default: '' },
})
const emit = defineEmits(['node-click', 'node-dblclick'])
const treeRef = ref(null)
function filterNode(value, data, node) {
  if (!value) return true
  const hit = String(data?.CategoryName || '').includes(value)
  if (hit) return true
  let p = node?.parent
  while (p && p.level > 0) {
    if (String(p.data?.CategoryName || '').includes(value)) return true
    p = p.parent
  }
  return false
}
function onNodeClick(data, node, el, ev) {
  emit('node-click', data)
}
function applyCurrent() {
  nextTick(() => {
    if (!treeRef.value) return
    treeRef.value.setCurrentKey(props.currentKey || null)
    treeRef.value.filter(props.filterText || '')
  })
}
watch(() => props.filterText, (val) => {
  treeRef.value?.filter(val || '')
})
watch(() => [props.data, props.currentKey], applyCurrent, { immediate: true })
defineExpose({
  setCurrentKey: (key) => treeRef.value?.setCurrentKey(key || null),
  filter: (val) => treeRef.value?.filter(val || ''),
})
</script>
<style scoped>
.sku-category-tree { background: transparent; }
.sku-category-tree :deep(.el-tree-node__content) { height: 32px; }
</style>
