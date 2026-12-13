<template>
<formcard title="ERP 首页" flex stretch>
  <div style="display:grid;grid-template-columns:repeat(4,1fr);gap:16px;padding:16px" v-loading="loading">
    <div v-for="c in cards" :key="c.k" style="padding:16px;border:1px solid #e5e7eb;border-radius:8px">
      <div style="color:#6b7280;font-size:13px">{{ c.l }}</div>
      <div style="font-size:28px;margin-top:8px">{{ fmt(stats[c.k]) }}</div>
    </div>
  </div>
  <p style="padding:0 16px 16px;color:#6b7280">主路径：采购订单审批 → 入库过账(库存+) → 付款回写；销售订单 → 出库过账 → 收款。办理走待办 FormBiz，禁止业务页一键审核。</p>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import request from '@/utils/requestAPI6.js'
const loading = ref(false)
const stats = ref({})
const cards = [
  { k: 'products', l: '产品' }, { k: 'vendors', l: '供应商' }, { k: 'customers', l: '客户' }, { k: 'warehouses', l: '仓库' },
  { k: 'poDraft', l: '采购草稿' }, { k: 'poRunning', l: '采购审批中' }, { k: 'poApproved', l: '采购已通过' }, { k: 'poAmount', l: '已审采购额' },
  { k: 'soDraft', l: '销售草稿' }, { k: 'soRunning', l: '销售审批中' }, { k: 'soApproved', l: '销售已通过' }, { k: 'soAmount', l: '已审销售额' },
  { k: 'pinApproved', l: '入库已通过' }, { k: 'soutApproved', l: '出库已通过' }, { k: 'payApproved', l: '付款已通过' }, { k: 'collectApproved', l: '收款已通过' },
  { k: 'payAmount', l: '已审付款额' }, { k: 'collectAmount', l: '已审收款额' }, { k: 'stockSkus', l: '库存SKU' }, { k: 'stockQty', l: '库存总量' },
]
function fmt(v) {
  if (v == null || v === '') return '-'
  if (typeof v === 'number' && !Number.isInteger(v)) return Number(v).toFixed(2)
  return v
}
onMounted(() => {
  loading.value = true
  request({ url: '/api/ErpHome/stats', method: 'post', data: {} })
    .then(res => { stats.value = res || {}; loading.value = false })
    .catch(() => { loading.value = false })
})
</script>
