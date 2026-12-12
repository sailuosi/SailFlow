<template>
<formcard title="CRM 统计" flex stretch>
  <div style="display:grid;grid-template-columns:repeat(4,1fr);gap:16px;padding:16px" v-loading="loading">
    <div v-for="c in cards" :key="c.k" style="padding:16px;border:1px solid #e5e7eb;border-radius:8px">
      <div style="color:#6b7280;font-size:13px">{{ c.l }}</div>
      <div style="font-size:28px;margin-top:8px">{{ stats[c.k] ?? '-' }}</div>
    </div>
  </div>
  <p style="padding:0 16px;color:#6b7280">链路：线索→客户→商机→合同审批→回款（须合同已通过）。办理走待办。</p>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import request from '@/utils/requestAPI6.js'
const loading=ref(false); const stats=ref({})
const cards=[
  {k:'leads',l:'线索'},{k:'accounts',l:'客户'},{k:'pool',l:'公海'},{k:'opps',l:'商机'},
  {k:'dealDraft',l:'合同草稿'},{k:'dealRunning',l:'合同审批中'},{k:'dealApproved',l:'合同已通过'},{k:'receipts',l:'回款'}
]
onMounted(()=>{
  loading.value=true
  request({ url:'/api/CrmHome/stats', method:'post', data:{} }).then(res=>{ stats.value=res||{}; loading.value=false }).catch(()=>loading.value=false)
})
</script>
