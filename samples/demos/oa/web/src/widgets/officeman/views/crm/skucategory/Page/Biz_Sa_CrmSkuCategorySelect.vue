<template>
  <div class="crm-skucategory-select" v-loading="loading">
    <div class="crm-skucategory-select__bar">
      <el-input v-model="keyword" clearable placeholder="搜索分类名" style="max-width:280px" />
      <el-button type="primary" :disabled="!picked" @click="confirm">选中</el-button>
      <el-button @click="emit('close')">关闭</el-button>
    </div>
    <div class="crm-skucategory-select__tree">
      <skucategorytree
        :data="mlist"
        :current-key="picked?.Sa_CrmSkuCategoryOID"
        :filter-text="keyword"
        @node-click="onPick"
        @node-dblclick="onDbl"
      />
    </div>
  </div>
</template>
<script setup>
import { onMounted, ref, watch } from 'vue'
import skucategorytree from '../VC/uipart/skucategorytree.vue'
import { buildCategoryTree, nid } from '../crmSkuCategoryTree.js'
import { loadCrmSkuCategorySelector, normalizeCrmSkuCategoryRow } from '@/widgets/officeman/uiext/selector/crm/api/crmSelectorApi.js'
const props = defineProps({ param: { type: Object, default: null } })
const emit = defineEmits(['select', 'close'])
const loading = ref(false)
const mlist = ref([])
const keyword = ref('')
const picked = ref(null)
function getlist() {
  loading.value = true
  loadCrmSkuCategorySelector({
    keyword: '',
    top: 500,
    excludeOid: props.param?.excludeOid || undefined
  }).then(list => {
    mlist.value = buildCategoryTree((list || []).map(r => ({ ...normalizeCrmSkuCategoryRow(r) })))
    loading.value = false
  }).catch(() => { loading.value = false })
}
function onPick(row) { picked.value = row || null }
function onDbl(row) { if (row) { emit('select', row); emit('close') } }
function confirm() { if (picked.value) { emit('select', picked.value); emit('close') } }
watch(() => nid(props.param?.excludeOid), () => {
  picked.value = null
  keyword.value = ''
  getlist()
})
onMounted(() => getlist())
</script>
<style scoped>
.crm-skucategory-select__bar { display: flex; gap: 8px; align-items: center; margin-bottom: 10px; flex-wrap: wrap; }
.crm-skucategory-select__tree { height: 360px; overflow: auto; border: 1px solid #ebeef5; border-radius: 6px; padding: 8px; box-sizing: border-box; }
</style>
