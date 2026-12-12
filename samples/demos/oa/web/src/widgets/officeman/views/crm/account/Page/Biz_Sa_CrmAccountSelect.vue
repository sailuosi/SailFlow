<template>
  <div class="crm-account-select" v-loading="loading">
    <div class="crm-account-select__bar">
      <el-input v-model="keyword" clearable placeholder="搜索客户名称/行业/负责人" @keyup.enter="getlist" style="max-width:280px" />
      <el-button type="primary" @click="getlist">查询</el-button>
      <el-button type="primary" :disabled="!picked" @click="confirm">选中</el-button>
      <el-button @click="emit('close')">关闭</el-button>
    </div>
    <el-table :data="mlist" height="360" highlight-current-row border size="small" @current-change="onCurrent" @row-dblclick="onDbl">
      <el-table-column prop="AccountName" label="名称" min-width="160" />
      <el-table-column prop="Industry" label="行业" width="120" />
      <el-table-column prop="OwnerName" label="负责人" width="120" />
      <el-table-column prop="InPool" label="公海" width="70" />
    </el-table>
  </div>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import { queryBizSaCrmAccountlist } from './Biz_Sa_CrmAccountListapi.js'
import { normalizeCrmAccountRow } from '@/widgets/officeman/uiext/selector/crm/api/crmSelectorApi.js'
defineProps({ param: { type: Object, default: null } })
const emit = defineEmits(['select', 'close'])
const loading = ref(false)
const mlist = ref([])
const keyword = ref('')
const picked = ref(null)
function getlist() {
  loading.value = true
  queryBizSaCrmAccountlist({ pageSize: 30, pageNum: 1, page: 1, keyword: keyword.value || undefined })
    .then(res => {
      const raw = res.Records || res.Items || res.records || []
      mlist.value = raw.map(normalizeCrmAccountRow)
      loading.value = false
    })
    .catch(() => { loading.value = false })
}
function onCurrent(row) { picked.value = row || null }
function onDbl(row) { if (row) { emit('select', row); emit('close') } }
function confirm() { if (picked.value) { emit('select', picked.value); emit('close') } }
onMounted(() => getlist())
</script>
<style scoped>
.crm-account-select__bar { display: flex; gap: 8px; align-items: center; margin-bottom: 10px; flex-wrap: wrap; }
</style>
