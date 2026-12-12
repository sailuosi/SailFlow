<template>
  <section class="panel">
    <h2>ERP 概览</h2>
    <p>W3：统一 <code>demo_erp_bill</code> + 12 个 FormCode；共用一条审批 BPMN。</p>
    <ul>
      <li><RouterLink to="/erp/masters">主数据</RouterLink>（供应商 / 客户 / 仓 / 物料 / 账户）</li>
      <li>采购：<RouterLink to="/erp/po">订单</RouterLink> · <RouterLink to="/erp/pin">入库</RouterLink> · <RouterLink to="/erp/prt">退货</RouterLink></li>
      <li>销售：<RouterLink to="/erp/so">订单</RouterLink> · <RouterLink to="/erp/sout">出库</RouterLink> · <RouterLink to="/erp/srt">退货</RouterLink></li>
      <li>库存：<RouterLink to="/erp/xin">其它入</RouterLink> · <RouterLink to="/erp/xout">其它出</RouterLink> · <RouterLink to="/erp/xmove">调拨</RouterLink> · <RouterLink to="/erp/xcheck">盘点</RouterLink></li>
      <li>财务：<RouterLink to="/erp/pay">付款</RouterLink> · <RouterLink to="/erp/collect">收款</RouterLink></li>
    </ul>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; }
a { color: #2563eb; }
code { font-size: 0.9em; background: #f1f5f9; padding: 0.1rem 0.35rem; border-radius: 4px; }
</style>
