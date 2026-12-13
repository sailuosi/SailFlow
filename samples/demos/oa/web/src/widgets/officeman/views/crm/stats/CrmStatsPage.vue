<template>
<formcard title="CRM 统计" flex stretch>
  <div style="display:grid;grid-template-columns:repeat(4,1fr);gap:16px;padding:16px" v-loading="loading">
    <div v-for="c in cards" :key="c.k" style="padding:16px;border:1px solid #e5e7eb;border-radius:8px">
      <div style="color:#6b7280;font-size:13px">{{ c.l }}</div>
      <div style="font-size:28px;margin-top:8px">{{ display(c.k) }}</div>
    </div>
  </div>
  <div style="padding:16px" v-if="(stats.funnel||[]).length">
    <div style="font-weight:600;margin-bottom:8px">商机漏斗</div>
    <div v-for="f in stats.funnel" :key="f.stage" style="display:flex;gap:12px;padding:4px 0">
      <span style="min-width:120px">{{ f.stage }}</span>
      <span>{{ f.count }}</span>
    </div>
  </div>
  <p style="padding:0 16px;color:#6b7280">链路：线索→客户→商机产品→合同审批→回款计划/审批→公海领取。办理走待办。</p>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import request from '@/utils/requestAPI6.js'
const loading=ref(false); const stats=ref({})
const cards=[
  {k:'leads',l:'线索'},{k:'accounts',l:'客户'},{k:'pool',l:'公海'},{k:'opps',l:'商机'},
  {k:'oppWin',l:'赢单'},{k:'oppLose',l:'输单'},
  {k:'dealDraft',l:'合同草稿'},{k:'dealRunning',l:'合同审批中'},{k:'dealApproved',l:'合同已通过'},
  {k:'dealAmount',l:'合同金额'},{k:'receipts',l:'回款笔数'},{k:'receiptAmount',l:'回款金额'},
  {k:'remindDeals',l:'合同到期提醒'},{k:'poolRemind',l:'公海入池提醒'}
]
function display(k){
  const v=stats.value?.[k]
  if(v==null) return '-'
  if(typeof v==='number' && (k.endsWith('Amount'))) return v.toLocaleString()
  return v
}
onMounted(()=>{
  loading.value=true
  request({ url:'/api/CrmHome/stats', method:'post', data:{} }).then(res=>{ stats.value=res||{}; loading.value=false }).catch(()=>loading.value=false)
})
</script>
