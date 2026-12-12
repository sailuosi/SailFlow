<template>
<formcard title="ERP 首页" flex stretch>
  <div style="display:grid;grid-template-columns:repeat(4,1fr);gap:16px;padding:16px" v-loading="loading">
    <div v-for="c in cards" :key="c.k" style="padding:16px;border:1px solid #e5e7eb;border-radius:8px">
      <div style="color:#6b7280;font-size:13px">{{ c.l }}</div>
      <div style="font-size:28px;margin-top:8px">{{ stats[c.k] ?? '-' }}</div>
    </div>
  </div>
  <p style="padding:0 16px;color:#6b7280">订单→入库过账→付款。链路：采购订单审批 → 入库过账(库存+) → 付款回写；销售对称。办理走待办，禁止业务页一键审核。</p>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import request from '@/utils/requestAPI6.js'
const loading=ref(false); const stats=ref({})
const cards=[
  {k:'products',l:'产品'},{k:'vendors',l:'供应商'},{k:'customers',l:'客户'},{k:'warehouses',l:'仓库'},
  {k:'poDraft',l:'采购草稿'},{k:'poRunning',l:'采购审批中'},{k:'poApproved',l:'采购已通过'},{k:'stockSkus',l:'库存SKU'}
]
onMounted(()=>{
  loading.value=true
  request({ url:'/api/ErpHome/stats', method:'post', data:{} }).then(res=>{ stats.value=res||{}; loading.value=false }).catch(()=> loading.value=false)
})
</script>
